using System;
using System.Collections.Generic;
using System.Linq;
using InduLink.Abstractions;

namespace InduLink.Protocols.Modbus
{
    public abstract partial class ModbusClientBase
    {
        /// <summary>
        /// Plans a Modbus read batch using the same area grouping and contiguous-range merge rules used by execution.
        /// </summary>
        public BatchSplitPlan PlanRead(IReadOnlyCollection<ReadRequest> requests, BatchReadOptions options, ProtocolCapabilities capabilities)
        {
            if (requests == null) throw new ArgumentNullException(nameof(requests));
            if (requests.Count == 0)
                return new BatchSplitPlan(Kind, BatchOperationKind.Read, new BatchRequestGroup[0], 0);

            var parsedItems = BuildReadItems(requests);
            var groups = BuildReadPlanGroups(GroupReads(parsedItems));
            return new BatchSplitPlan(Kind, BatchOperationKind.Read, groups, requests.Count);
        }

        /// <summary>
        /// Plans Modbus writes conservatively: each logical write remains one physical write group.
        /// Future work can safely optimize adjacent holding-register writes through this contract.
        /// </summary>
        public BatchSplitPlan PlanWrite(IReadOnlyCollection<WriteRequest> requests, BatchWriteOptions options, ProtocolCapabilities capabilities)
        {
            if (requests == null) throw new ArgumentNullException(nameof(requests));
            if (requests.Count == 0)
                return new BatchSplitPlan(Kind, BatchOperationKind.Write, new BatchRequestGroup[0], 0);

            var groups = new List<BatchRequestGroup>();
            var sequence = 0;
            foreach (var request in requests)
            {
                var address = AddressParser.ParseTyped(request.Address);
                var normalized = NormalizeWriteRequest(request, address);
                var start = (int)address.ZeroBasedAddress;
                var end = start + normalized.Length - 1;
                groups.Add(BatchRequestGroup.ForWrite(
                    sequence++,
                    address.Area.ToString(),
                    start,
                    end,
                    normalized.DataType,
                    new[] { request }));
            }

            return new BatchSplitPlan(Kind, BatchOperationKind.Write, groups, requests.Count);
        }

        private List<MergeItem> BuildReadItems(IReadOnlyCollection<ReadRequest> requests)
        {
            return requests
                .Select((r, index) =>
                {
                    var address = AddressParser.ParseTyped(r.Address);
                    return new MergeItem
                    {
                        Request = r,
                        Address = address,
                        Norm = NormalizeReadRequest(r, address),
                        OriginalIndex = index,
                    };
                })
                .ToList();
        }

        private static List<List<MergeItem>> GroupReads(IReadOnlyCollection<MergeItem> items)
        {
            // 规划和实际读取复用同一批次，避免日志描述与执行范围不一致。
            var batches = new List<List<MergeItem>>();
            foreach (var group in items.GroupBy(item => item.Address.Area))
            {
                var sorted = group.OrderBy(item => item.Address.ZeroBasedAddress).ToList();
                batches.AddRange(MergeContiguous(sorted));
            }
            return batches;
        }

        private static List<BatchRequestGroup> BuildReadPlanGroups(
            List<List<MergeItem>> batches)
        {
            var groups = new List<BatchRequestGroup>(batches.Count);
            foreach (var batch in batches)
            {
                var first = batch[0].Address;
                var end = batch.Max(item => item.Address.ZeroBasedAddress + item.Norm.Length);
                groups.Add(BatchRequestGroup.ForRead(
                    groups.Count, first.Area.ToString(), first.ZeroBasedAddress, end - 1,
                    GetCommonDataType(batch), batch.Select(item => item.Request).ToList()));
            }
            return groups;
        }

        private static DataType? GetCommonDataType(IReadOnlyCollection<MergeItem> batch)
        {
            DataType? value = null;
            foreach (var item in batch)
            {
                if (!value.HasValue)
                {
                    value = item.Norm.DataType;
                    continue;
                }

                if (value.Value != item.Norm.DataType)
                    return null;
            }
            return value;
        }

        /// <summary>用于批量读取合并操作的内部数据项。</summary>
        private sealed class MergeItem
        {
            public ReadRequest Request { get; set; }
            public ModbusAddress Address { get; set; }
            public ReadRequest Norm { get; set; }
            public int OriginalIndex { get; set; }
        }

        /// <summary>将已按地址排序的合并项列表中的连续地址范围合并为多个批次。</summary>
        private static List<List<MergeItem>> MergeContiguous(List<MergeItem> sortedItems)
        {
            var batches = new List<List<MergeItem>>();
            if (sortedItems.Count == 0)
                return batches;

            var current = new List<MergeItem> { sortedItems[0] };
            for (int i = 1; i < sortedItems.Count; i++)
            {
                var item = sortedItems[i];
                var prevEnd = current.Last().Address.ZeroBasedAddress + current.Last().Norm.Length;
                var currStart = item.Address.ZeroBasedAddress;

                if (currStart <= prevEnd + 16)
                {
                    current.Add(item);
                }
                else
                {
                    batches.Add(current);
                    current = new List<MergeItem> { item };
                }
            }
            batches.Add(current);
            return batches;
        }
    }
}
