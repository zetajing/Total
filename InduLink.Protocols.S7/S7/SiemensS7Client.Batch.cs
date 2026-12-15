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

            var planned = new List<PlannedS7Read>(requests.Count);
            foreach (var request in requests)
            {
                var address = _parser.ParseTyped(request.Address);
                var end = S7BatchValueDecoder.EstimateEndOffset(address, request);
                planned.Add(new PlannedS7Read(request, address, end));
            }

            // 同一区域按地址稳定排序，分组时首项就是起始字节。
            var ordered = planned.OrderBy(item => (
                item.Address.Area, item.Address.DbNumber,
                item.Address.ByteOffset, item.Address.BitOffset));

            var groups = BuildReadGroups(ordered, options, capabilities);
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
            IEnumerable<PlannedS7Read> ordered,
            BatchReadOptions options,
            ProtocolCapabilities capabilities)
        {
            var groups = new List<BatchRequestGroup>();
            var max_items = options.MaxItemsPerBatch ?? capabilities.MaxReadItems;
            var max_span = options.MaxAddressSpan ?? capabilities.MaxAddressSpan;
            var current = new List<PlannedS7Read>();
            var last_byte = -1;

            foreach (var item in ordered)
            {
                if (current.Count == 0)
                {
                    current.Add(item);
                    last_byte = item.EndOffset;
                    continue;
                }

                var first = current[0].Address;
                bool is_same_area = first.Area == item.Address.Area &&
                    first.DbNumber == item.Address.DbNumber;

                // 内嵌短变量的结束地址可能更小，保留整组最远的字节。
                var next_end = Math.Max(last_byte, item.EndOffset);
                long span = (long)next_end - first.ByteOffset + 1;
                if (!is_same_area || current.Count >= max_items || span > max_span)
                {
                    groups.Add(CreateReadGroup(groups.Count, current, last_byte));
                    current.Clear();
                    next_end = item.EndOffset;
                }
                current.Add(item);
                last_byte = next_end;
            }

            if (current.Count > 0)
                groups.Add(CreateReadGroup(groups.Count, current, last_byte));
            return groups;
        }

        private static BatchRequestGroup CreateReadGroup(
            int sequence, IReadOnlyList<PlannedS7Read> current, int last_byte)
        {
            var first = current[0];
            DataType? common_type = first.Request.DataType;
            var requests = new List<ReadRequest>(current.Count);
            foreach (var item in current)
            {
                if (item.Request.DataType != first.Request.DataType)
                    common_type = null;
                requests.Add(item.Request);
            }

            return BatchRequestGroup.ForRead(
                sequence, BuildAreaKey(first.Address), first.Address.ByteOffset,
                last_byte, common_type, requests);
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
            var byte_count = EstimateByteLength(request.DataType, request.Length);
            return S7BatchValueDecoder.GetLastByte(address, byte_count);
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
