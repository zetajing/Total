using System;
using System.IO.Ports;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Diagnostics;
using InduLink.Exceptions;
using InduLink.Runtime.Polling;
using NModbus;

namespace InduLink.Protocols.Modbus
{
    /// <summary>
    /// Modbus RTU 串口协议客户端，继承自 <see cref="ModbusClientBase"/>，提供通过 RS-232/RS-485 串口进行 Modbus RTU 通信的功能。
    /// </summary>
    public sealed class ModbusRtuClient : ModbusClientBase
    {
        private readonly ModbusRtuClientOptions _options;
        private SerialPort _serialPort;
        private IModbusMaster _master;

        /// <summary>使用常用参数快速创建 Modbus RTU 客户端；高级串口配置仍可使用 Options 构造函数。</summary>
        public static ModbusRtuClient Create(
            string portName,
            byte slaveId = 1,
            int baudRate = 9600,
            string deviceId = null,
            IInduLinkLogger logger = null)
        {
            var serialPort = portName?.Trim();
            return new ModbusRtuClient(
                new ModbusRtuClientOptions
                {
                    DeviceId = ResolveDeviceId(deviceId, $"modbus-rtu:{serialPort}:{slaveId}"),
                    PortName = serialPort,
                    BaudRate = baudRate,
                    SlaveId = slaveId,
                },
                logger);
        }

        /// <summary>实际写入或从串口组装完成的标准 Modbus RTU 帧。</summary>
        public event EventHandler<ModbusRtuFrameEventArgs> FrameTraced;

        /// <summary>
        /// 像 Modbus 调试助手一样发送完整 RTU 请求并返回完整响应。请求必须包含 CRC。
        /// 支持标准功能码 01、02、03、04、05、06、0F、10 及异常响应。
        /// </summary>
        public Task<byte[]> TransceiveRawAsync(byte[] requestFrame, CancellationToken cancellationToken)
        {
            if (requestFrame == null) throw new ArgumentNullException(nameof(requestFrame));
            var request = (byte[])requestFrame.Clone();
            if (request.Length < 4) throw new ArgumentException("Modbus RTU 请求长度不能少于 4 字节。", nameof(requestFrame));
            if (!ModbusRtuFrameCodec.HasValidCrc(request)) throw new ArgumentException("Modbus RTU 请求 CRC 错误。", nameof(requestFrame));

            if (request[1] is >= READ_COILS and <= READ_INPUT_REGISTERS)
                return ExecuteExclusiveAsync(
                    token => Task.Run(() => TransceiveRaw(request, token), token),
                    cancellationToken);

            // 非标准功能码可能改变设备状态，失去确认时按写入结果未知处理。
            return SendRawWriteAsync(request, cancellationToken);
        }

        private async Task<byte[]> SendRawWriteAsync(byte[] request, CancellationToken token)
        {
            byte[] response = null;
            await ExecuteExclusiveWriteAsync(async inner =>
            {
                response = await Task.Run(() => TransceiveRaw(request, inner), inner)
                    .ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return response;
        }

        private byte[] TransceiveRaw(byte[] request, CancellationToken cancellationToken)
        {
            EnsureConnected();
            cancellationToken.ThrowIfCancellationRequested();
            var stopwatch = Stopwatch.StartNew();
            var serial = $"{_options.BaudRate}-{_options.DataBits}-" +
                $"{_options.Parity}-{_options.StopBits}";
            Logger.Info($"Modbus RTU RAW begin | Port={_options.PortName} | Serial={serial} | " +
                $"Timeout={_options.ReadTimeout}ms | Slave={request[0]} | " +
                $"Function=0x{request[1]:X2} | Bytes={request.Length}");
            _serialPort.DiscardInBuffer();
            Logger.Trace("Modbus RTU RAW input buffer cleared.");
            cancellationToken.ThrowIfCancellationRequested();
            _serialPort.Write(request, 0, request.Length);
            OnFrameTraced(new ModbusRtuFrameEventArgs(ModbusRtuFrameDirection.Transmit, request, true));
            Logger.Info("Modbus RTU TX (raw) | " + BitConverter.ToString(request).Replace('-', ' '));

            // 站号 0 是广播：从站按规范不返回响应。
            if (request[0] == 0)
            {
                Logger.Info("Modbus RTU RAW broadcast completed | " +
                    $"Elapsed={stopwatch.ElapsedMilliseconds}ms | ResponseExpected=false");
                return Array.Empty<byte>();
            }

            var response = ReadRawResponse(request, stopwatch, cancellationToken);
            ValidateRawResponse(response, stopwatch.ElapsedMilliseconds);
            return response;
        }

        private const byte READ_COILS = 0x01;
        private const byte READ_INPUT_REGISTERS = 0x04;
        private const byte WRITE_COIL = 0x05;
        private const byte WRITE_REGISTER = 0x06;
        private const byte WRITE_COILS = 0x0F;
        private const byte WRITE_REGISTERS = 0x10;
        private const byte EXCEPTION_FLAG = 0x80;
        private const int HEADER_BYTES = 2;
        private const int CRC_BYTES = 2;
        private const int WRITE_ECHO_BYTES = 4;

        private byte[] ReadRawResponse(byte[] request, Stopwatch elapsed, CancellationToken token)
        {
            var received = new List<byte>();
            try
            {
                var header = ReadExact(HEADER_BYTES, token, received);
                if (Logger.IsTraceEnabled)
                    Logger.Trace($"Modbus RTU RAW response header | Slave={header[0]} | " +
                        $"Function=0x{header[1]:X2} | " +
                        $"FirstBytesElapsed={elapsed.ElapsedMilliseconds}ms");

                int remaining = ReadResponseLength(header[1],
                    () => ReadExact(1, token, received)[0]);
                ReadExact(remaining, token, received);
                return received.ToArray();
            }
            catch (TimeoutException error)
            {
                RecordResponseTimeout();
                if (received.Count > 0)
                {
                    var partial = received.ToArray();
                    OnFrameTraced(new ModbusRtuFrameEventArgs(
                        ModbusRtuFrameDirection.Receive, partial, false));
                    Logger.Warn("Modbus RTU RX (partial timeout) | " +
                        BitConverter.ToString(partial).Replace('-', ' '));
                }

                var timeout = _options.ReadTimeout;
                Logger.Warn($"Modbus RTU RAW timeout | Port={_options.PortName} | " +
                    $"Slave={request[0]} | Function=0x{request[1]:X2} | Timeout={timeout}ms | " +
                    $"ReceivedBytes={received.Count} | Elapsed={elapsed.ElapsedMilliseconds}ms");
                throw new InduLinkTimeoutException(
                    $"等待 Modbus RTU 响应超时（{timeout} ms，已接收 {received.Count} 字节）。" +
                    "请检查从站地址、波特率、校验位、停止位、A/B 接线及 485 收发方向。", error);
            }
        }

        internal static int ReadResponseLength(byte function, Func<byte> read_byte_count)
        {
            // 异常帧只有一字节异常码，不能按常规响应继续等数据。
            if ((function & EXCEPTION_FLAG) != 0) return 1 + CRC_BYTES;

            switch (function)
            {
                // 只有读响应在功能码后带字节数，提前读取会吞掉写响应的首字节。
                case >= READ_COILS and <= READ_INPUT_REGISTERS:
                    return read_byte_count() + CRC_BYTES;
                case WRITE_COIL or WRITE_REGISTER or WRITE_COILS or WRITE_REGISTERS:
                    return WRITE_ECHO_BYTES + CRC_BYTES;
                default:
                    throw new InvalidDataException($"原始调试暂不支持响应功能码 0x{function:X2}。");
            }
        }

        private void ValidateRawResponse(byte[] response, long elapsed_ms)
        {
            bool is_valid = ModbusRtuFrameCodec.HasValidCrc(response);
            OnFrameTraced(new ModbusRtuFrameEventArgs(
                ModbusRtuFrameDirection.Receive, response, is_valid));
            Logger.Info("Modbus RTU RX (raw) | " + BitConverter.ToString(response).Replace('-', ' '));
            if (!is_valid)
            {
                RecordFrameError();
                Logger.Warn($"Modbus RTU RAW CRC failed | Bytes={response.Length} | " +
                    $"Elapsed={elapsed_ms}ms");
                throw new InvalidDataException("Modbus RTU 响应 CRC 校验失败。");
            }
            if ((response[1] & EXCEPTION_FLAG) != 0)
                Logger.Warn($"Modbus RTU RAW exception response | Function=0x{response[1]:X2} | " +
                    $"ExceptionCode=0x{response[2]:X2}");
            Logger.Info($"Modbus RTU RAW completed | Bytes={response.Length} | " +
                $"CRC=OK | Elapsed={elapsed_ms}ms");
        }

        private byte[] ReadExact(int count, CancellationToken cancellationToken, List<byte> received)
        {
            var result = new byte[count];
            var offset = 0;
            while (offset < count)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var read = _serialPort.Read(result, offset, count - offset);
                if (read <= 0) throw new EndOfStreamException("串口在完整 RTU 响应到达前已结束。");
                for (var index = 0; index < read; index++) received.Add(result[offset + index]);
                offset += read;
            }
            return result;
        }

        /// <summary>
        /// 初始化 <see cref="ModbusRtuClient"/> 类的新实例。
        /// </summary>
        /// <param name="options">Modbus RTU 客户端配置选项，包含设备 ID、串口名、波特率等设置。</param>
        /// <param name="logger">可选的工业日志记录器实例。如果为 null，则使用 <see cref="NullInduLinkLogger"/>。</param>
        /// <param name="pollingScheduler">可选的轮询调度器实例。如果为 null，则创建默认的 <see cref="PollingScheduler"/>。</param>
        /// <param name="addressParser">可选的 Modbus 地址解析器。如果为 null，则使用配置文件的默认解析器。</param>
        /// <exception cref="ArgumentNullException">当 <paramref name="options"/> 为 null 时引发。</exception>
        public ModbusRtuClient(ModbusRtuClientOptions options, IInduLinkLogger logger = null, IPollingScheduler pollingScheduler = null, ModbusAddressParser addressParser = null)
            : base(GetDeviceId(options), ProtocolKind.ModbusRtu, options.SlaveId, options.DeviceProfile, addressParser, pollingScheduler, logger, options.OperationTimeoutMilliseconds)
        {
            ValidateOptions(options);
            _options = options;
        }

        private static string GetDeviceId(ModbusRtuClientOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            return options.DeviceId;
        }

        private static string ResolveDeviceId(string deviceId, string fallback)
        {
            return string.IsNullOrWhiteSpace(deviceId) ? fallback : deviceId.Trim();
        }

        private static void ValidateOptions(ModbusRtuClientOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrWhiteSpace(options.DeviceId))
                throw new ArgumentException("Modbus RTU device ID is required.", nameof(options));
            if (string.IsNullOrWhiteSpace(options.PortName))
                throw new ArgumentException("Modbus RTU serial port name is required.", nameof(options));
            if (options.BaudRate <= 0)
                throw new ArgumentOutOfRangeException(nameof(options), "Modbus RTU baud rate must be greater than zero.");
            if (options.DataBits != 8)
                throw new ArgumentOutOfRangeException(nameof(options), "Modbus RTU requires 8 data bits.");
            if (options.StopBits == StopBits.None)
                throw new ArgumentOutOfRangeException(nameof(options), "Modbus RTU stop bits cannot be None.");
            if (options.SlaveId == 0 || options.SlaveId > 247)
                throw new ArgumentOutOfRangeException(nameof(options), "Modbus RTU slave ID must be between 1 and 247.");
            if (options.ReadTimeout <= 0)
                throw new ArgumentOutOfRangeException(nameof(options), "Modbus RTU read timeout must be greater than zero.");
            if (options.WriteTimeout <= 0)
                throw new ArgumentOutOfRangeException(nameof(options), "Modbus RTU write timeout must be greater than zero.");
            if (options.OperationTimeoutMilliseconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(options), "Modbus RTU operation timeout must be greater than zero.");
            if (options.Retries < 0)
                throw new ArgumentOutOfRangeException(nameof(options), "Modbus RTU retries cannot be negative.");
            if (options.WaitToRetryMilliseconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(options), "Modbus RTU retry wait must be greater than zero.");
        }

        /// <summary>
        /// 获取当前活跃的 NModbus 主站实例。
        /// </summary>
        protected override IModbusMaster Master => _master;

        /// <summary>
        /// 获取一个值，指示当前串口是否处于打开状态。
        /// </summary>
        public override bool IsConnected => _master != null && _serialPort != null && _serialPort.IsOpen;

        /// <summary>
        /// 通过串口建立与 Modbus RTU 设备的连接。
        /// </summary>
        protected override Task ConnectCoreAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DisconnectInternal();
            try
            {
                _serialPort = new SerialPort(
                    _options.PortName,
                    _options.BaudRate,
                    _options.Parity,
                    _options.DataBits,
                    _options.StopBits);

                // SerialPort 默认使用无限读取超时。设备掉线时这会永久占用公共操作锁，
                // 因此必须在打开串口前设置有限超时，让失败能够返回给调用方。
                _serialPort.ReadTimeout = _options.ReadTimeout;
                _serialPort.WriteTimeout = _options.WriteTimeout;

                _serialPort.Open();
                Logger.Info(string.Format(
                    "Modbus RTU serial opened | Port={0} | Baud={1} | DataBits={2} | Parity={3} | StopBits={4} | ReadTimeout={5}ms | WriteTimeout={6}ms | Slave={7} | Retries={8}",
                    _options.PortName, _options.BaudRate, _options.DataBits, _options.Parity, _options.StopBits,
                    _options.ReadTimeout, _options.WriteTimeout, _options.SlaveId, _options.Retries));
                cancellationToken.ThrowIfCancellationRequested();
                var tracingResource = new ModbusRtuTracingStreamResource(_serialPort, Logger, OnFrameTraced);
                var factory = new ModbusFactory();
                _master = factory.CreateMaster(factory.CreateRtuTransport(tracingResource));
                _master.Transport.Retries = _options.Retries;
                _master.Transport.WaitToRetryMilliseconds = _options.WaitToRetryMilliseconds;
            }
            catch (Exception ex) when (!(ex is InduLinkConnectionException))
            {
                RecordSerialPortOpenFailure();
                DisconnectInternal();
                throw new InduLinkConnectionException(
                    string.Format("Failed to open serial port {0}.", _options.PortName), ex);
            }

            return Task.CompletedTask;
        }

        private void OnFrameTraced(ModbusRtuFrameEventArgs args)
        {
            FrameTraced?.Invoke(this, args);
        }

        /// <summary>
        /// 断开与 Modbus RTU 设备的连接（关闭串口）。
        /// </summary>
        protected override Task DisconnectCoreAsync(CancellationToken cancellationToken)
        {
            DisconnectInternal();
            return Task.CompletedTask;
        }

        /// <summary>
        /// 释放客户端占用的资源。
        /// </summary>
        protected override void DisposeCore()
        {
            DisconnectInternal();
        }

        /// <summary>
        /// 断开串口连接并释放 Modbus 主站和串口资源。
        /// </summary>
        private void DisconnectInternal()
        {
            var wasOpen = _serialPort != null && _serialPort.IsOpen;
            if (_master != null)
            {
                _master.Dispose();
                _master = null;
            }
            if (_serialPort != null)
            {
                if (_serialPort.IsOpen)
                {
                    _serialPort.Close();
                }
                _serialPort.Dispose();
                _serialPort = null;
            }
            if (wasOpen) Logger.Info("Modbus RTU serial closed | Port=" + _options.PortName);
        }

        protected override void OnOperationTimeout() { DisconnectInternal(); }
    }
}
