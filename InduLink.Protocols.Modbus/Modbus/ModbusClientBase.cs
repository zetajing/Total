using System;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Diagnostics;
using InduLink.Exceptions;
using InduLink.Runtime;
using InduLink.Runtime.Polling;
using InduLink.Protocols.Common;
using NModbus;

namespace InduLink.Protocols.Modbus
{
    /// <summary>
    /// Modbus 协议客户端的公共基类，封装所有传输无关的 Modbus 读写逻辑。
    /// TCP 和 RTU 子类只需实现连接/断开和 <see cref="Master"/> 属性即可复用完整的协议能力。
    /// </summary>
    public abstract partial class ModbusClientBase : InduLinkClientBase, IBatchOperationPlanner, IRegisterClient, IEventSubscriptionClient
    {
        /// <summary>设备配置文件，用于处理寄存器规范化和字节序。</summary>
        protected readonly IModbusDeviceProfile DeviceProfile;

        /// <summary>获取当前客户端实际使用的厂商地址映射与寄存器字序配置。</summary>
        public IModbusDeviceProfile Profile { get { return DeviceProfile; } }

        /// <summary>Modbus 地址解析器。</summary>
        protected readonly ModbusAddressParser AddressParser;

        /// <summary>Modbus 从站 ID（站号）。</summary>
        protected readonly byte SlaveId;

        protected ModbusClientBase(
            string deviceId,
            ProtocolKind kind,
            byte slaveId,
            IModbusDeviceProfile deviceProfile,
            ModbusAddressParser addressParser,
            IPollingScheduler pollingScheduler,
            IInduLinkLogger logger,
            int operationTimeoutMilliseconds = 5000)
            : base(deviceId, kind, pollingScheduler ?? new PollingScheduler(logger), logger ?? NullInduLinkLogger.Instance, operationTimeoutMilliseconds)
        {
            SlaveId = slaveId;
            DeviceProfile = deviceProfile ?? ModbusDeviceProfiles.InovanceEasyPlc;
            AddressParser = addressParser ?? new ModbusAddressParser(DeviceProfile);
        }

        /// <summary>获取当前活跃的 NModbus 主站实例。子类在连接后赋值，断开后置 null。</summary>
        protected abstract IModbusMaster Master { get; }

        /// <summary>从 Modbus 设备读取数据的核心异步方法。</summary>
        protected override async Task<DataValue> ReadCoreAsync(ReadRequest request, CancellationToken cancellationToken)
        {
            EnsureConnected();
            var parsed = AddressParser.ParseTyped(request.Address);
            var normalized = NormalizeReadRequest(request, parsed);
            var start = parsed.ZeroBasedAddress;
            var length = normalized.Length;
            switch (parsed.Area)
            {
                case ModbusArea.Coil:
                case ModbusArea.DiscreteInput:
                    var bits = ReadBitsInChunksAsync(parsed.Area, start, length, cancellationToken);
                    return RegisterValueCodec.ToDataValue(normalized, await bits.ConfigureAwait(false));
                case ModbusArea.InputRegister:
                case ModbusArea.HoldingRegister:
                    var read = ReadRegistersInChunksAsync(
                        parsed.Area, start, length, cancellationToken);
                    var words = await read.ConfigureAwait(false);
                    var data = DeviceProfile.NormalizeRegistersForRead(normalized.DataType, words);
                    return RegisterValueCodec.ToDataValue(normalized, data);
                default:
                    throw new InduLinkProtocolException("Unsupported Modbus area.");
            }
        }

        /// <summary>向 Modbus 设备写入数据的核心异步方法。</summary>
        protected override async Task WriteCoreAsync(WriteRequest request, CancellationToken cancellationToken)
        {
            EnsureConnected();
            var parsed = AddressParser.ParseTyped(request.Address);
            var normalizedRequest = NormalizeWriteRequest(request, parsed);
            var master = Master;
            var originalRetries = master.Transport.Retries;
            master.Transport.Retries = 0;
            try
            {
                switch (parsed.Area)
                {
                    case ModbusArea.Coil:
                        var bits = RegisterValueCodec.EncodeBits(normalizedRequest);
                        if (bits.Length == 1)
                            await master.WriteSingleCoilAsync(SlaveId, parsed.ZeroBasedAddress, bits[0]).ConfigureAwait(false);
                        else
                            await master.WriteMultipleCoilsAsync(SlaveId, parsed.ZeroBasedAddress, bits).ConfigureAwait(false);
                        break;
                    case ModbusArea.DiscreteInput:
                        throw new InduLinkProtocolException("Discrete inputs are read-only.");
                    case ModbusArea.InputRegister:
                        throw new InduLinkProtocolException("Input registers are read-only.");
                    case ModbusArea.HoldingRegister:
                        var registers = DeviceProfile.NormalizeRegistersForWrite(
                            normalizedRequest.DataType,
                            RegisterValueCodec.EncodeRegisters(normalizedRequest));
                        if (registers.Length == 1)
                            await master.WriteSingleRegisterAsync(SlaveId, parsed.ZeroBasedAddress, registers[0]).ConfigureAwait(false);
                        else
                            await master.WriteMultipleRegistersAsync(SlaveId, parsed.ZeroBasedAddress, registers).ConfigureAwait(false);
                        break;
                    default:
                        throw new InduLinkProtocolException("Unsupported Modbus area.");
                }
            }
            catch (InduLinkAddressParseException)
            {
                throw;
            }
            catch (InduLinkDataConversionException)
            {
                throw;
            }
            catch (InduLinkProtocolException)
            {
                throw;
            }
            catch (SlaveException ex)
            {
                // The slave did receive and reject the request.  This is a
                // deterministic protocol failure, not an unknown write outcome.
                throw new InduLinkProtocolException("Modbus slave rejected the request.", ex);
            }
            catch (Exception ex)
            {
                throw new InduLinkWriteUncertainException(
                    "Modbus write outcome is unknown; the write was not replayed.", ex);
            }
            finally
            {
                // A lost write response is ambiguous: never let the driver replay it automatically.
                master.Transport.Retries = originalRetries;
            }
        }

        /// <summary>确保客户端已连接，否则抛出异常。</summary>
        protected void EnsureConnected()
        {
            if (!IsConnected)
            {
                throw new InduLinkConnectionException("Modbus client is not connected.");
            }
        }

        /// <summary>规范化读取请求，确保请求的长度符合 Modbus 协议和设备配置文件的要求。</summary>
        private static ReadRequest NormalizeReadRequest(ReadRequest request, ModbusAddress address)
        {
            if (address.IsBitArea)
            {
                if (request.DataType == DataType.Bool)
                {
                    return request;
                }

                return new ReadRequest(request.DeviceId, request.Address, DataType.Bool, request.Length, request.Timeout);
            }

            var normalizedLength = Math.Max(request.Length, RegisterValueCodec.GetRequiredRegisterLength(request.DataType));
            if (normalizedLength == request.Length)
            {
                return request;
            }

            return new ReadRequest(request.DeviceId, request.Address, request.DataType, normalizedLength, request.Timeout);
        }

        /// <summary>规范化写入请求，确保请求的长度和数据类型符合 Modbus 协议和设备配置文件的要求。</summary>
        private static WriteRequest NormalizeWriteRequest(WriteRequest request, ModbusAddress address)
        {
            if (address.IsBitArea)
            {
                if (request.DataType == DataType.Bool)
                {
                    return request;
                }

                return new WriteRequest(request.DeviceId, request.Address, DataType.Bool, request.Value, request.Length, request.Timeout);
            }

            var normalizedLength = Math.Max(request.Length, RegisterValueCodec.GetRequiredRegisterLength(request.DataType, request.Value));
            if (normalizedLength == request.Length)
            {
                return request;
            }

            return new WriteRequest(request.DeviceId, request.Address, request.DataType, request.Value, normalizedLength, request.Timeout);
        }
    }
}
