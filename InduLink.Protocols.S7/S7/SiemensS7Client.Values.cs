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
        protected override Task<DataValue> ReadCoreAsync(ReadRequest request, CancellationToken cancellationToken)
        {
            var address = _parser.ParseTyped(request.Address);
            S7BatchValueDecoder.ValidateAddress(request, address);
            return ExecuteWithReconnectAsync(async token =>
            {
                var value = await ReadValueAsync(address, request, token).ConfigureAwait(false);
                if (value == null)
                {
                    throw new InduLinkDataConversionException(
                        string.Format(
                            "S7 read returned no decoded value. Address={0}, DataType={1}, Length={2}.",
                            address.Normalized,
                            request.DataType,
                            request.Length));
                }

                return new DataValue(request.Address, request.DataType, value, null,
                    QualityStatus.Good, DateTimeOffset.UtcNow, null);
            }, cancellationToken);
        }

        protected override Task WriteCoreAsync(WriteRequest request, CancellationToken cancellationToken)
        {
            var address = _parser.ParseTyped(request.Address);
            return ExecuteWithReconnectAsync(async token =>
            {
                await WriteValueAsync(address, request, token).ConfigureAwait(false);
                return true;
            }, cancellationToken, _options.AutoReconnectWrites, true);
        }

        private async Task<object> ReadValueAsync(S7Address address, ReadRequest request, CancellationToken token)
        {
            var count = Math.Max(1, (int)request.Length);

            switch (request.DataType)
            {
                case Abstractions.DataType.S7String:
                    S7StringCodec.ValidateReservedLength(request.Length);
                    var nativeStringBytes = await _plc.ReadBytesAsync(
                        ToPlcArea(address.Area), address.DbNumber, address.ByteOffset,
                        S7StringCodec.GetByteLength(request.Length), token).ConfigureAwait(false);
                    return S7StringCodec.Decode(nativeStringBytes, request.Length);
                case Abstractions.DataType.String:
                    if (request.Length == 0)
                        throw new InduLinkDataConversionException("S7 string read length must be greater than zero.");

                    var stringBytes = await _plc.ReadBytesAsync(ToPlcArea(address.Area), address.DbNumber,
                        address.ByteOffset, request.Length, token).ConfigureAwait(false);
                    return Encoding.ASCII.GetString(stringBytes).TrimEnd('\0');
                case Abstractions.DataType.ByteArray:
                    if (request.Length == 0)
                        throw new InduLinkDataConversionException("S7 byte-array read length must be greater than zero.");

                    return await _plc.ReadBytesAsync(ToPlcArea(address.Area), address.DbNumber,
                        address.ByteOffset, request.Length, token).ConfigureAwait(false);
                case Abstractions.DataType.Char:
                    return Convert.ToChar(Convert.ToByte(await ReadTypedValueAsync(address, PlcVarType.Byte, 1, token).ConfigureAwait(false)));
                case Abstractions.DataType.Byte:
                    return await ReadTypedValueAsync(address, PlcVarType.Byte, count, token).ConfigureAwait(false);
                default:
                    return await ReadTypedValueAsync(address, ToVarType(request.DataType), count, token).ConfigureAwait(false);
            }
        }

        private Task<object> ReadTypedValueAsync(S7Address address, PlcVarType varType, int count, CancellationToken token)
        {
            return _plc.ReadAsync(ToPlcArea(address.Area), address.DbNumber, address.ByteOffset,
                varType, count, address.BitOffset >= 0 ? (byte)address.BitOffset : (byte)0, token);
        }

        private async Task WriteValueAsync(S7Address address, WriteRequest request, CancellationToken token)
        {
            switch (request.DataType)
            {
                case Abstractions.DataType.Bool:
                    if (address.BitOffset < 0)
                        throw new InduLinkAddressParseException("S7 bool write requires a bit address: " + address.Normalized);
                    await _plc.WriteBitAsync(ToPlcArea(address.Area), address.DbNumber, address.ByteOffset,
                        address.BitOffset, Convert.ToBoolean(request.Value), token).ConfigureAwait(false);
                    return;
                case Abstractions.DataType.String:
                    await _plc.WriteBytesAsync(ToPlcArea(address.Area), address.DbNumber, address.ByteOffset,
                        S7WriteValueEncoder.EncodeString(request.Value, request.Length), token).ConfigureAwait(false);
                    return;
                case Abstractions.DataType.S7String:
                    if (address.Area != S7Area.Db || (address.IsBitAddress && address.BitOffset != 0))
                        throw new InduLinkAddressParseException(
                            "S7 STRING[n] writes must start at a byte-aligned DB address: " + address.Normalized);
                    await _plc.WriteBytesAsync(ToPlcArea(address.Area), address.DbNumber, address.ByteOffset,
                        S7WriteValueEncoder.EncodeS7String(request.Value, request.Length), token).ConfigureAwait(false);
                    return;
                case Abstractions.DataType.ByteArray:
                    await _plc.WriteBytesAsync(ToPlcArea(address.Area), address.DbNumber, address.ByteOffset,
                        S7WriteValueEncoder.EncodeByteArray(request.Value, request.Length), token).ConfigureAwait(false);
                    return;
                case Abstractions.DataType.Char:
                    var text = (request.Value ?? string.Empty).ToString();
                    await _plc.WriteAsync(address.Normalized, (byte)(text.Length == 0 ? '\0' : text[0]), token).ConfigureAwait(false);
                    return;
                default:
                    await _plc.WriteAsync(address.Normalized, request.Value, token).ConfigureAwait(false);
                    return;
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
