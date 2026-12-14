using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;

namespace InduLink.Protocols.S7
{
    public sealed partial class SiemensS7Client
    {
        public BatchSplitPlan PlanRead(IReadOnlyCollection<ReadRequest> requests, BatchReadOptions options, ProtocolCapabilities capabilities)
        {
            if (requests == null) throw new ArgumentNullException(nameof(requests));
            options = options ?? BatchReadOptions.Default;
            capabilities = capabilities ?? Capabilities;

            var planned = requests
                .Select(request =>
                {
                    var address = _parser.ParseTyped(request.Address);
                    return new PlannedS7Read(request, address, S7BatchValueDecoder.EstimateEndOffset(address, request));
                })
                .OrderBy(item => item.Address.Area)
                .ThenBy(item => item.Address.DbNumber)
                .ThenBy(item => item.Address.ByteOffset)
                .ThenBy(item => item.Address.BitOffset)
                .ToList();

            var groups = BuildReadGroups(planned, options, capabilities);
            return new BatchSplitPlan(ProtocolKind.SiemensS7, BatchOperationKind.Read, groups, requests.Count);
        }

        public BatchSplitPlan PlanWrite(IReadOnlyCollection<WriteRequest> requests, BatchWriteOptions options, ProtocolCapabilities capabilities)
        {
            if (requests == null) throw new ArgumentNullException(nameof(requests));
            var groups = new List<BatchRequestGroup>();
            var sequence = 0;
            foreach (var request in requests)
            {
                var address = _parser.ParseTyped(request.Address);
                groups.Add(BatchRequestGroup.ForWrite(
                    sequence++,
                    BuildAreaKey(address),
                    address.ByteOffset,
                    EstimateEndOffset(address, request),
                    request.DataType,
                    new[] { request }));
            }
            return new BatchSplitPlan(ProtocolKind.SiemensS7, BatchOperationKind.Write, groups, requests.Count);
        }

        protected override async Task<BatchReadResult> ReadManyCoreAsync(
            IReadOnlyCollection<ReadRequest> requests,
            CancellationToken cancellationToken)
        {
            var plan = PlanRead(requests, BatchReadOptions.Default, Capabilities);
            var values = new Dictionary<ReadRequest, DataValue>();

            foreach (var group in plan.Groups)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var firstAddress = _parser.ParseTyped(group.ReadRequests[0].Address);
                var startOffset = group.StartOffset.Value;
                var byteCount = group.EndOffset.Value - startOffset + 1;

                try
                {
                    var bytes = await ExecuteWithReconnectAsync(
                        token => _plc.ReadBytesAsync(
                            ToPlcArea(firstAddress.Area),
                            firstAddress.DbNumber,
                            startOffset,
                            byteCount,
                            token),
                        cancellationToken).ConfigureAwait(false);

                    foreach (var request in group.ReadRequests)
                        values[request] = DecodeBatchItem(request, bytes, startOffset);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    foreach (var request in group.ReadRequests)
                        values[request] = BadBatchValue(request, ex.Message);
                }
            }

            return new BatchReadResult(requests.Select(request => values[request]).ToList());
        }

        private DataValue DecodeBatchItem(ReadRequest request, byte[] bytes, int start)
        {
            // 单个点位的解码异常不应覆盖同组其他点位的有效结果。
            try
            {
                var address = _parser.ParseTyped(request.Address);
                return S7BatchValueDecoder.Decode(request, address, bytes, start);
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                return BadBatchValue(request, error.Message);
            }
        }

        private static IReadOnlyList<BatchRequestGroup> BuildReadGroups(
            IReadOnlyList<PlannedS7Read> planned,
            BatchReadOptions options,
            ProtocolCapabilities capabilities)
        {
            var groups = new List<BatchRequestGroup>();
            if (planned.Count == 0) return groups;

            var maxItems = options.MaxItemsPerBatch ?? capabilities.MaxReadItems;
            var maxSpan = options.MaxAddressSpan ?? capabilities.MaxAddressSpan;
            var current = new List<PlannedS7Read>();
            var sequence = 0;

            foreach (var item in planned)
            {
                if (current.Count == 0)
                {
                    current.Add(item);
                    continue;
                }

                if (!CanJoin(current, item, maxItems, maxSpan))
                {
                    groups.Add(CreateReadGroup(sequence++, current));
                    current = new List<PlannedS7Read>();
                }
                current.Add(item);
            }

            if (current.Count > 0)
                groups.Add(CreateReadGroup(sequence, current));
            return groups;
        }

        private static bool CanJoin(IReadOnlyList<PlannedS7Read> current, PlannedS7Read next, int maxItems, int maxSpan)
        {
            if (current.Count >= maxItems) return false;
            var first = current[0];
            if (first.Address.Area != next.Address.Area) return false;
            if (first.Address.DbNumber != next.Address.DbNumber) return false;
            var start = Math.Min(current.Min(item => item.Address.ByteOffset), next.Address.ByteOffset);
            var end = Math.Max(current.Max(item => item.EndOffset), next.EndOffset);
            return end - start + 1 <= maxSpan;
        }

        private static BatchRequestGroup CreateReadGroup(int sequence, IReadOnlyList<PlannedS7Read> current)
        {
            var start = current.Min(item => item.Address.ByteOffset);
            var end = current.Max(item => item.EndOffset);
            var dataType = current.All(item => item.Request.DataType == current[0].Request.DataType)
                ? (InduLink.Abstractions.DataType?)current[0].Request.DataType
                : null;
            return BatchRequestGroup.ForRead(
                sequence,
                BuildAreaKey(current[0].Address),
                start,
                end,
                dataType,
                current.Select(item => item.Request).ToList());
        }

        private static string BuildAreaKey(S7Address address)
        {
            return address.Area == S7Area.Db
                ? string.Format("DB{0}", address.DbNumber)
                : address.Area.ToString();
        }

        private static int EstimateEndOffset(S7Address address, WriteRequest request)
        {
            if (request.DataType == Abstractions.DataType.Bool) return address.ByteOffset;
            return address.ByteOffset + Math.Max(1, EstimateByteLength(request.DataType, request.Length)) - 1;
        }

        private static int EstimateByteLength(Abstractions.DataType dataType, ushort length)
        {
            var count = Math.Max(1, (int)length);
            switch (dataType)
            {
                case Abstractions.DataType.Bool:
                case Abstractions.DataType.Byte:
                case Abstractions.DataType.Char:
                case Abstractions.DataType.String:
                case Abstractions.DataType.ByteArray:
                    return count;
                case Abstractions.DataType.S7String:
                    return S7StringCodec.GetByteLength(length);
                case Abstractions.DataType.Int16:
                case Abstractions.DataType.UInt16:
                    return count * 2;
                case Abstractions.DataType.Int32:
                case Abstractions.DataType.UInt32:
                case Abstractions.DataType.Float:
                    return count * 4;
                case Abstractions.DataType.Double:
                    return count * 8;
                default:
                    return count;
            }
        }

        private static DataValue BadBatchValue(ReadRequest request, string message)
        {
            return new DataValue(request.Address, request.DataType, null, null,
                QualityStatus.Bad, DateTimeOffset.UtcNow, message);
        }

        private sealed class PlannedS7Read
        {
            public PlannedS7Read(ReadRequest request, S7Address address, int endOffset)
            {
                Request = request;
                Address = address;
                EndOffset = endOffset;
            }

            public ReadRequest Request { get; private set; }
            public S7Address Address { get; private set; }
            public int EndOffset { get; private set; }
        }
    }
}
