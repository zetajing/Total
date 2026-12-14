using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using TwinCAT.Ads;
using TwinCAT.Ads.SumCommand;
using TwinCAT.TypeSystem;

namespace InduLink.Protocols.Ads
{
    public sealed partial class AdsClient
    {
        protected override Task<DataValue> ReadCoreAsync(ReadRequest request, CancellationToken cancellationToken)
        {
            return ReadValueAsync(request, cancellationToken);
        }

        protected override async Task<BatchReadResult> ReadManyCoreAsync(
            IReadOnlyCollection<ReadRequest> requests,
            CancellationToken cancellationToken)
        {
            var ordered = requests.ToList();
            if (!_options.EnableSumCommands || ordered.Count == 1)
            {
                var values = new List<DataValue>(ordered.Count);
                foreach (var request in ordered)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try { values.Add(await ReadValueAsync(request, cancellationToken).ConfigureAwait(false)); }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex) { values.Add(BadValue(request, ex.Message)); }
                }
                return new BatchReadResult(values);
            }

            var client = GetConnectedClient();
            var batchValues = new List<DataValue>(ordered.Count);
            foreach (var chunk in CreateChunks(ordered, static item =>
                AdsTypeCodec.EstimateSize(item.DataType, item.Length)))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var builder = SumInstancePathAnyTypeRead.Create(client);
                foreach (var request in chunk)
                {
                    var type = AdsTypeCodec.GetClrType(request.DataType);
                    var args = AdsTypeCodec.GetArguments(request.DataType, request.Length);
                    var encoding = AdsTypeCodec.GetEncoding(request.DataType);
                    var specifier = args == null
                        ? new AnyTypeSpecifier(type)
                        : encoding == null
                            ? new AnyTypeSpecifier(type, args)
                            : new AnyTypeSpecifier(type, args, encoding);
                    builder.AddEntry(_parser.ParseTyped(request.Address).Normalized, specifier);
                }

                var result = await builder
                    .WithFallbackMode(SumFallbackMode.Discrete)
                    .Build()
                    .ReadAsync(cancellationToken)
                    .ConfigureAwait(false);
                var results = result == null ? null : result.ValueResults;
                for (var i = 0; i < chunk.Count; i++)
                {
                    var request = chunk[i];
                    if (results == null || i >= results.Length || results[i] == null || !results[i].Succeeded)
                    {
                        var code = results != null && i < results.Length && results[i] != null
                            ? (AdsErrorCode)results[i].ErrorCode
                            : (result == null ? AdsErrorCode.InternalError : result.OverallError);
                        batchValues.Add(BadValue(request, FormatAdsError(code)));
                    }
                    else
                    {
                        var item = results[i];
                        batchValues.Add(new DataValue(
                            request.Address,
                            request.DataType,
                            AdsTypeCodec.ConvertForRead(request.DataType, item.Value),
                            null,
                            QualityStatus.Good,
                            item.TimeStamp == default(DateTimeOffset) ? DateTimeOffset.UtcNow : item.TimeStamp,
                            null));
                    }
                }
            }

            return new BatchReadResult(batchValues);
        }

        protected override Task WriteCoreAsync(WriteRequest request, CancellationToken cancellationToken)
        {
            return WriteValueAsync(request, cancellationToken);
        }

        protected override async Task WriteManyCoreAsync(
            IReadOnlyCollection<WriteRequest> requests,
            CancellationToken cancellationToken)
        {
            var ordered = requests.ToList();
            if (!_options.EnableSumCommands || ordered.Count == 1)
            {
                foreach (var request in ordered)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await WriteValueAsync(request, cancellationToken).ConfigureAwait(false);
                }
                return;
            }

            var client = GetConnectedClient();
            foreach (var chunk in CreateChunks(ordered, static item =>
                AdsTypeCodec.EstimateSize(item.DataType, item.Length)))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var builder = SumWriteBySymbolPath.Create(client);
                var values = new object[chunk.Count];
                for (var i = 0; i < chunk.Count; i++)
                {
                    builder.AddEntry(_parser.ParseTyped(chunk[i].Address).Normalized);
                    values[i] = AdsTypeCodec.ConvertForWrite(chunk[i].DataType, chunk[i].Value);
                }

                var result = await builder.Build().WriteAsync(values, cancellationToken).ConfigureAwait(false);
                if (result != null && result.OverallSucceeded) continue;

                var errors = new List<AdsBatchWriteError>();
                var subErrors = result == null ? null : result.SubErrors;
                for (var i = 0; i < chunk.Count; i++)
                {
                    var code = subErrors != null && i < subErrors.Length
                        ? subErrors[i]
                        : (result == null ? AdsErrorCode.InternalError : result.OverallError);
                    if (code != AdsErrorCode.NoError)
                        errors.Add(new AdsBatchWriteError(chunk[i].Address, code, FormatAdsError(code)));
                }

                if (errors.Count == 0)
                {
                    var code = result == null ? AdsErrorCode.InternalError : result.OverallError;
                    errors.AddRange(chunk.Select(item => new AdsBatchWriteError(item.Address, code, FormatAdsError(code))));
                }
                throw new AdsBatchWriteException(errors);
            }
        }

        private IEnumerable<IReadOnlyList<TRequest>> CreateChunks<TRequest>(
            IReadOnlyList<TRequest> requests, Func<TRequest, int> estimate_size)
        {
            // 读写共享条数和字节上限。单个超限项维持独立发送，避免产生空分组。
            var chunk = new List<TRequest>();
            long estimated_bytes = 0;
            foreach (var request in requests)
            {
                var size = estimate_size(request);
                bool is_full = chunk.Count >= _options.MaxBatchItems ||
                    estimated_bytes + size > _options.MaxBatchPayloadBytes;
                if (chunk.Count > 0 && is_full)
                {
                    yield return chunk;
                    chunk = new List<TRequest>();
                    estimated_bytes = 0;
                }
                chunk.Add(request);
                estimated_bytes += size;
            }
            if (chunk.Count > 0) yield return chunk;
        }

        private static DataValue BadValue(ReadRequest request, string message)
        {
            return new DataValue(
                request.Address,
                request.DataType,
                null,
                null,
                QualityStatus.Bad,
                DateTimeOffset.UtcNow,
                message);
        }
    }
}
