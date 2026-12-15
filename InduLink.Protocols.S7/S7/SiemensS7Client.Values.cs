using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Exceptions;
using PlcArea = S7.Net.DataType;
using PlcVarType = S7.Net.VarType;

namespace InduLink.Protocols.S7
{
    public sealed partial class SiemensS7Client
    {
        protected override async Task<DataValue> ReadCoreAsync(
            ReadRequest request, CancellationToken cancellationToken)
        {
            var address = _parser.ParseTyped(request.Address);
            S7BatchValueDecoder.ValidateAddress(request, address);
            var value = await ExecuteWithReconnectAsync(
                token => ReadValueAsync(address, request, token), cancellationToken)
                .ConfigureAwait(false);

            if (value == null)
                throw new InduLinkDataConversionException(
                    $"S7 read returned no decoded value. Address={address.Normalized}, " +
                    $"DataType={request.DataType}, Length={request.Length}.");

            return new DataValue(request.Address, request.DataType, value, null,
                QualityStatus.Good, DateTimeOffset.UtcNow, null);
        }

        protected override Task WriteCoreAsync(
            WriteRequest request, CancellationToken cancellationToken)
        {
            var address = _parser.ParseTyped(request.Address);
            return ExecuteWithReconnectAsync(async token =>
            {
                await WriteValueAsync(address, request, token).ConfigureAwait(false);
                return true;
            }, cancellationToken, _options.AutoReconnectWrites, true);
        }

        private async Task<object> ReadValueAsync(
            S7Address address, ReadRequest request, CancellationToken token)
        {
            var type = request.DataType;
            if (type is DataType.String or DataType.S7String or DataType.ByteArray)
            {
                // 原生 STRING 的容量不含两个头字节，普通 ASCII 串直接按长度读取。
                var length = type == DataType.S7String
                    ? S7StringCodec.GetByteLength(request.Length)
                    : request.Length;
                if (length == 0)
                    throw new InduLinkDataConversionException(
                        "S7 string or byte-array read length must be greater than zero.");

                var bytes = await _plc.ReadBytesAsync(ToPlcArea(address.Area),
                    address.DbNumber, address.ByteOffset, length, token).ConfigureAwait(false);
                if (type == DataType.S7String) return S7StringCodec.Decode(bytes, request.Length);
                if (type == DataType.String) return Encoding.ASCII.GetString(bytes).TrimEnd('\0');
                return bytes;
            }

            var count = type == DataType.Char ? 1 : Math.Max(1, (int)request.Length);
            var raw = await ReadTypedValueAsync(address, ToVarType(type), count, token)
                .ConfigureAwait(false);
            if (type == DataType.Char) return (char)Convert.ToByte(raw);
            return raw;
        }

        private Task<object> ReadTypedValueAsync(
            S7Address address, PlcVarType varType, int count, CancellationToken token)
        {
            return _plc.ReadAsync(ToPlcArea(address.Area), address.DbNumber, address.ByteOffset,
                varType, count, address.BitOffset >= 0 ? (byte)address.BitOffset : (byte)0, token);
        }

        private async Task WriteValueAsync(
            S7Address address, WriteRequest request, CancellationToken token)
        {
            if (request.DataType == DataType.Bool)
            {
                if (address.BitOffset < 0)
                    throw new InduLinkAddressParseException(
                        "S7 bool write requires a bit address: " + address.Normalized);

                var bit = S7WriteValueEncoder.EncodeBoolean(request.Value);
                await _plc.WriteBitAsync(ToPlcArea(address.Area), address.DbNumber,
                    address.ByteOffset, address.BitOffset, bit, token).ConfigureAwait(false);
                return;
            }

            // 字符串和字节数组按字节偏移写入，不能交给驱动按普通数值推断。
            if (request.DataType is DataType.String or DataType.S7String or DataType.ByteArray)
            {
                var bytes = EncodeWriteBytes(address, request);
                await _plc.WriteBytesAsync(ToPlcArea(address.Area), address.DbNumber,
                    address.ByteOffset, bytes, token).ConfigureAwait(false);
                return;
            }

            object value = request.Value;
            if (request.DataType == DataType.Char)
            {
                var text = Convert.ToString(value);
                value = text.Length == 0 ? (byte)0 : (byte)text[0];
            }
            await _plc.WriteAsync(address.Normalized, value, token).ConfigureAwait(false);
        }

        internal static byte[] EncodeWriteBytes(S7Address address, WriteRequest request)
        {
            switch (request.DataType)
            {
                case DataType.String:
                    return S7WriteValueEncoder.EncodeString(request.Value, request.Length);
                case DataType.ByteArray:
                    return S7WriteValueEncoder.EncodeByteArray(request.Value, request.Length);
                case DataType.S7String:
                    if (address.Area != S7Area.Db || address.BitOffset > 0)
                        throw new InduLinkAddressParseException(
                            "S7 STRING[n] writes must start at a byte-aligned DB address: " +
                            address.Normalized);
                    return S7WriteValueEncoder.EncodeS7String(request.Value, request.Length);
                default:
                    throw new InduLinkDataConversionException("Expected S7 string or byte array.");
            }
        }

        private static PlcArea ToPlcArea(S7Area area)
        {
            switch (area)
            {
                case S7Area.Db: return PlcArea.DataBlock;
                case S7Area.Memory: return PlcArea.Memory;
                case S7Area.Input: return PlcArea.Input;
                case S7Area.Output: return PlcArea.Output;
                default: throw new InduLinkAddressParseException("Unsupported S7 area.");
            }
        }

        private static PlcVarType ToVarType(Abstractions.DataType dataType)
        {
            switch (dataType)
            {
                case Abstractions.DataType.Bool: return PlcVarType.Bit;
                case Abstractions.DataType.Int16: return PlcVarType.Int;
                case Abstractions.DataType.UInt16: return PlcVarType.Word;
                case Abstractions.DataType.Int32: return PlcVarType.DInt;
                case Abstractions.DataType.UInt32: return PlcVarType.DWord;
                case Abstractions.DataType.Float: return PlcVarType.Real;
                case Abstractions.DataType.Double: return PlcVarType.LReal;
                case Abstractions.DataType.Byte:
                case Abstractions.DataType.Char: return PlcVarType.Byte;
                default: throw new InduLinkDataConversionException("S7 does not support data type " + dataType + ".");
            }
        }
    }
}
