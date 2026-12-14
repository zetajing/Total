using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Exceptions;
using TwinCAT.PlcOpen;
using BeckhoffAdsClient = TwinCAT.Ads.AdsClient;

namespace InduLink.Protocols.Ads
{
    public sealed partial class AdsClient
    {
        private async Task<DataValue> ReadValueAsync(ReadRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var address = _parser.ParseTyped(request.Address);
            var client = GetConnectedClient();
            var handle = await GetVariableHandleAsync(client, address.Normalized, cancellationToken).ConfigureAwait(false);
            var args = AdsTypeCodec.GetArguments(request.DataType, request.Length);
            switch (request.DataType)
            {
                case DataType.Bool: return await ReadTypedValueAsync<bool>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.Byte: return await ReadTypedValueAsync<byte>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.SByte: return await ReadTypedValueAsync<sbyte>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.Char: return await ReadTypedValueAsync<char>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.Int16: return await ReadTypedValueAsync<short>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.UInt16: return await ReadTypedValueAsync<ushort>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.Int32: return await ReadTypedValueAsync<int>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.UInt32: return await ReadTypedValueAsync<uint>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.Int64: return await ReadTypedValueAsync<long>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.UInt64: return await ReadTypedValueAsync<ulong>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.Float: return await ReadTypedValueAsync<float>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.Double: return await ReadTypedValueAsync<double>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.String:
                    return await ReadStringValueAsync(request, address.Normalized, client, handle, args, Encoding.Default, cancellationToken).ConfigureAwait(false);
                case DataType.WString:
                    return await ReadStringValueAsync(request, address.Normalized, client, handle, args, Encoding.Unicode, cancellationToken).ConfigureAwait(false);
                case DataType.Time: return await ReadTypedValueAsync<TimeSpan>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.Date: return await ReadTypedValueAsync<DATE>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.DateTime: return await ReadTypedValueAsync<DT>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.TimeOfDay: return await ReadTypedValueAsync<TOD>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                case DataType.LTime: return await ReadTypedValueAsync<LTIME>(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
                default:
                    return await ReadArbitraryValueAsync(request, address.Normalized, client, handle, args, cancellationToken).ConfigureAwait(false);
            }
        }

        private static async Task<DataValue> ReadStringValueAsync(
            ReadRequest request,
            string address,
            BeckhoffAdsClient client,
            uint handle,
            int[] args,
            Encoding encoding,
            CancellationToken cancellationToken)
        {
            if (args == null || args.Length != 1 || args[0] <= 0)
                throw new InduLinkDataConversionException("ADS string length must be greater than zero.");

            var result = await client.ReadAnyStringAsync(handle, args[0], encoding, cancellationToken).ConfigureAwait(false);
            EnsureSucceeded(result, "ADS read '" + address + "'");
            return new DataValue(
                request.Address,
                request.DataType,
                result.Value,
                null,
                QualityStatus.Good,
                result.TimeStamp == default(DateTimeOffset) ? DateTimeOffset.UtcNow : result.TimeStamp,
                null);
        }

        private static async Task<DataValue> ReadTypedValueAsync<T>(
            ReadRequest request,
            string address,
            BeckhoffAdsClient client,
            uint handle,
            int[] args,
            CancellationToken cancellationToken)
        {
            var result = args == null
                ? await client.ReadAnyAsync<T>(handle, cancellationToken).ConfigureAwait(false)
                : await client.ReadAnyAsync<T>(handle, args, cancellationToken).ConfigureAwait(false);
            EnsureSucceeded(result, "ADS read '" + address + "'");
            return new DataValue(
                request.Address,
                request.DataType,
                AdsTypeCodec.ConvertForRead(request.DataType, result.Value),
                null,
                QualityStatus.Good,
                result.TimeStamp == default(DateTimeOffset) ? DateTimeOffset.UtcNow : result.TimeStamp,
                null);
        }

        private static async Task<DataValue> ReadArbitraryValueAsync(
            ReadRequest request,
            string address,
            BeckhoffAdsClient client,
            uint handle,
            int[] args,
            CancellationToken cancellationToken)
        {
            var type = AdsTypeCodec.GetClrType(request.DataType);
            var result = args == null
                ? await client.ReadAnyAsync(handle, type, cancellationToken).ConfigureAwait(false)
                : await client.ReadAnyAsync(handle, type, args, cancellationToken).ConfigureAwait(false);
            EnsureSucceeded(result, "ADS read '" + address + "'");
            return new DataValue(
                request.Address,
                request.DataType,
                AdsTypeCodec.ConvertForRead(request.DataType, result.Value),
                null,
                QualityStatus.Good,
                result.TimeStamp == default(DateTimeOffset) ? DateTimeOffset.UtcNow : result.TimeStamp,
                null);
        }

        private async Task WriteValueAsync(WriteRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var address = _parser.ParseTyped(request.Address);
            var client = GetConnectedClient();
            var value = AdsTypeCodec.ConvertForWrite(request.DataType, request.Value);
            var args = AdsTypeCodec.GetArguments(request.DataType, request.Length);
            var handle = await GetVariableHandleAsync(client, address.Normalized, cancellationToken).ConfigureAwait(false);
            if (request.DataType == DataType.String || request.DataType == DataType.WString)
            {
                if (args == null || args.Length != 1 || args[0] <= 0)
                    throw new InduLinkDataConversionException("ADS string length must be greater than zero.");

                var stringResult = await client.WriteAnyStringAsync(
                    handle,
                    (string)value,
                    args[0],
                    request.DataType == DataType.WString ? Encoding.Unicode : Encoding.Default,
                    cancellationToken).ConfigureAwait(false);
                EnsureSucceeded(stringResult, "ADS write '" + address.Normalized + "'");
                return;
            }
            var result = args == null
                ? await client.WriteAnyAsync(handle, value, cancellationToken).ConfigureAwait(false)
                : await client.WriteAnyAsync(handle, value, args, cancellationToken).ConfigureAwait(false);
            EnsureSucceeded(result, "ADS write '" + address.Normalized + "'");
        }
    }
}
