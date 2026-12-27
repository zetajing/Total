using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Exceptions;
using TwinCAT.TypeSystem;
using BeckhoffAdsClient = TwinCAT.Ads.AdsClient;

namespace InduLink.Protocols.Ads
{
    public sealed partial class AdsClient
    {
        /// <summary>使用 ADS 的 ReadAny 读取结构体、数组或其它任意 CLR 类型。</summary>
        public async Task<T> ReadAnyAsync<T>(
            string variableName,
            int[] args = null,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            var address = _parser.ParseTyped(variableName);
            var copiedArgs = CopyArguments(args);
            return await ExecuteExclusiveAsync(async token =>
            {
                var client = GetConnectedClient();
                var handle = await GetVariableHandleAsync(client, address.Normalized, token).ConfigureAwait(false);
                var access = await ResolveAnyAccessOptionsAsync(client, address.Normalized, typeof(T), copiedArgs, token).ConfigureAwait(false);
                var effectiveArgs = access.Arguments;
                if (typeof(T) == typeof(string) && access.Encoding != null)
                {
                    var stringResult = await client.ReadAnyStringAsync(handle, effectiveArgs[0], access.Encoding, token).ConfigureAwait(false);
                    EnsureSucceeded(stringResult, "ADS ReadAny string '" + address.Normalized + "'");
                    return (T)stringResult.Value;
                }
                if (AdsTypeCodec.SupportsGenericRead(typeof(T)))
                {
                    var typedResult = effectiveArgs == null
                        ? await client.ReadAnyAsync<T>(handle, token).ConfigureAwait(false)
                        : await client.ReadAnyAsync<T>(handle, effectiveArgs, token).ConfigureAwait(false);
                    EnsureSucceeded(typedResult, "ADS ReadAny '" + address.Normalized + "'");
                    return typedResult.Value;
                }

                var result = effectiveArgs == null
                    ? await client.ReadAnyAsync(handle, typeof(T), token).ConfigureAwait(false)
                    : await client.ReadAnyAsync(handle, typeof(T), effectiveArgs, token).ConfigureAwait(false);
                EnsureSucceeded(result, "ADS ReadAny '" + address.Normalized + "'");
                if (result.Value == null) throw new InduLinkProtocolException("ADS ReadAny returned no value.");
                return (T)result.Value;
            }, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>读取一维 PLC 数组；例如 ARRAY[0..4] OF DINT 使用 length=5。</summary>
        public Task<T[]> ReadArrayAsync<T>(
            string variableName,
            int length,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            if (length <= 0) throw new ArgumentOutOfRangeException(nameof(length), "Array length must be greater than zero.");
            return ReadAnyAsync<T[]>(variableName, new[] { length }, cancellationToken);
        }

        /// <summary>查询 PLC 符号并读取完整的一维数组；无需手工填写元素数量。</summary>
        public async Task<T[]> ReadArrayAsync<T>(
            string variableName,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            var address = _parser.ParseTyped(variableName);
            return await ExecuteExclusiveAsync(async token =>
            {
                var client = GetConnectedClient();
                var length = await ResolveArrayLengthAsync(client, address.Normalized, typeof(T), null, token).ConfigureAwait(false);
                var handle = await GetVariableHandleAsync(client, address.Normalized, token).ConfigureAwait(false);
                var result = await client.ReadAnyAsync(handle, typeof(T[]), new[] { length }, token).ConfigureAwait(false);
                EnsureSucceeded(result, "ADS read array '" + address.Normalized + "'");
                if (result.Value == null) throw new InduLinkProtocolException("ADS array read returned no value.");
                return (T[])result.Value;
            }, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>使用 ADS 的 WriteAny 写入结构体、数组或其它任意 CLR 类型。</summary>
        public Task WriteAnyAsync(
            string variableName,
            object value,
            int[] args = null,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            var address = _parser.ParseTyped(variableName);
            var copiedArgs = CopyArguments(args);
            return ExecuteExclusiveWriteAsync(async token =>
            {
                var client = GetConnectedClient();
                var handle = await GetVariableHandleAsync(client, address.Normalized, token).ConfigureAwait(false);
                var access = await ResolveAnyAccessOptionsAsync(client, address.Normalized, value.GetType(), copiedArgs, token).ConfigureAwait(false);
                var effectiveArgs = access.Arguments;
                if (value is string text && access.Encoding != null)
                {
                    var stringResult = await client.WriteAnyStringAsync(handle, text, effectiveArgs[0], access.Encoding, token).ConfigureAwait(false);
                    EnsureSucceeded(stringResult, "ADS WriteAny string '" + address.Normalized + "'");
                    return;
                }
                var result = effectiveArgs == null
                    ? await client.WriteAnyAsync(handle, value, token).ConfigureAwait(false)
                    : await client.WriteAnyAsync(handle, value, effectiveArgs, token).ConfigureAwait(false);
                EnsureSucceeded(result, "ADS WriteAny '" + address.Normalized + "'");
            }, cancellationToken);
        }

        /// <summary>写入完整的一维 PLC 数组；发送前检查符号类型、元素数量及结构体总大小。</summary>
        public Task WriteArrayAsync<T>(
            string variableName,
            IReadOnlyList<T> values,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            if (values.Count <= 0) throw new ArgumentOutOfRangeException(nameof(values), "Array length must be greater than zero.");
            var address = _parser.ParseTyped(variableName);
            var copiedValues = values.ToArray();
            return ExecuteExclusiveWriteAsync(async token =>
            {
                var client = GetConnectedClient();
                var length = await ResolveArrayLengthAsync(client, address.Normalized, typeof(T), copiedValues.Length, token).ConfigureAwait(false);
                var handle = await GetVariableHandleAsync(client, address.Normalized, token).ConfigureAwait(false);
                var result = await client.WriteAnyAsync(handle, copiedValues, new[] { length }, token).ConfigureAwait(false);
                EnsureSucceeded(result, "ADS write array '" + address.Normalized + "'");
            }, cancellationToken);
        }

        private static int ToAdsMilliseconds(TimeSpan interval)
        {
            var milliseconds = interval.TotalMilliseconds;
            if (milliseconds < 1) return 1;
            return milliseconds > int.MaxValue ? int.MaxValue : (int)Math.Round(milliseconds, MidpointRounding.AwayFromZero);
        }

        private static int[] CopyArguments(int[] args)
        {
            return args == null ? null : (int[])args.Clone();
        }

        private static async Task<AnyAccessOptions> ResolveAnyAccessOptionsAsync(
            BeckhoffAdsClient client,
            string address,
            Type valueType,
            int[] args,
            CancellationToken cancellationToken)
        {
            if (valueType != typeof(string)) return new AnyAccessOptions(args, null);

            var symbolResult = await client.ReadSymbolAsync(address, cancellationToken).ConfigureAwait(false);
            EnsureSucceeded(symbolResult, "ADS read symbol '" + address + "'");
            if (symbolResult.Value == null || !(symbolResult.Value.DataType is IStringType stringType) || stringType.Length <= 0)
            {
                throw new InduLinkProtocolException("ADS symbol '" + address + "' does not expose a valid PLC string length.");
            }

            return new AnyAccessOptions(args ?? new[] { stringType.Length }, stringType.Encoding);
        }

        private static async Task<int> ResolveArrayLengthAsync(
            BeckhoffAdsClient client, string address, Type elementType, int? count, CancellationToken cancellationToken)
        {
            // 每次使用当前符号信息，避免程序下载后继续使用旧数组长度或类型。
            var result = await client.ReadSymbolAsync(address, cancellationToken).ConfigureAwait(false);
            EnsureSucceeded(result, "ADS read array symbol '" + address + "'");
            return AdsArrayTypeValidator.GetLength(address, result.Value?.DataType, elementType, count);
        }

        private sealed class AnyAccessOptions
        {
            public AnyAccessOptions(int[] arguments, Encoding encoding)
            {
                Arguments = arguments;
                Encoding = encoding;
            }

            public int[] Arguments { get; set; }
            public Encoding Encoding { get; private set; }
        }
    }
}
