using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Runtime.Diagnostics;
using InduLink.Exceptions;
using InduLink.Protocols.Common;

namespace InduLink.Protocols.Modbus
{
    public abstract partial class ModbusClientBase
    {
        private const string READ_SOURCE = "Modbus.ReadMany";

        protected override async Task<BatchReadResult> ReadManyCoreAsync(
            IReadOnlyCollection<ReadRequest> requests, CancellationToken cancellationToken)
        {
            EnsureConnected();
            var values = new DataValue[requests.Count];
            var elapsed = Stopwatch.StartNew();
            var items = BuildReadItems(requests);
            var plan = new BatchSplitPlan(
                Kind, BatchOperationKind.Read, BuildReadPlanGroups(items), requests.Count);
            Logger.Info(BatchPlanDiagnostics.FormatSummary(READ_SOURCE, DeviceId, plan));
            if (Logger.IsTraceEnabled)
            {
                foreach (var part in plan.Groups)
                    Logger.Trace(BatchPlanDiagnostics.FormatGroup(READ_SOURCE, DeviceId, plan, part));
            }

            foreach (var group in items.GroupBy(item => item.Address.Area))
            {
                var sorted = group.OrderBy(item => item.Address.ZeroBasedAddress).ToList();
                foreach (var batch in MergeContiguous(sorted))
                {
                    var read = ReadAndFillBatchAsync(group.Key, batch, values, cancellationToken);
                    await read.ConfigureAwait(false);
                }
            }

            Logger.Info(BatchPlanDiagnostics.FormatSummary(
                READ_SOURCE, DeviceId, plan, elapsed.ElapsedMilliseconds));
            return new BatchReadResult(values);
        }

        private async Task ReadAndFillBatchAsync(
            ModbusArea area, List<MergeItem> batch, DataValue[] values, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var elapsed = Stopwatch.StartNew();
            var start = batch[0].Address.ZeroBasedAddress;
            var end = batch.Max(item => (int)item.Address.ZeroBasedAddress + item.Norm.Length);
            var length = end - start;
            // 按协议区合并后，仍须按调用方原来的索引回填，包括重复点位。
            if (area == ModbusArea.Coil || area == ModbusArea.DiscreteInput)
            {
                var bits = await ReadBitsInChunksAsync(area, start, length, token)
                    .ConfigureAwait(false);
                foreach (var item in batch)
                {
                    var slice = SliceItem(bits, start, item);
                    values[item.OriginalIndex] = RegisterValueCodec.ToDataValue(item.Norm, slice);
                }
            }
            else if (area == ModbusArea.InputRegister || area == ModbusArea.HoldingRegister)
            {
                var words = await ReadRegistersInChunksAsync(area, start, length, token)
                    .ConfigureAwait(false);
                foreach (var item in batch)
                {
                    var slice = SliceItem(words, start, item);
                    var data = DeviceProfile.NormalizeRegistersForRead(item.Norm.DataType, slice);
                    values[item.OriginalIndex] = RegisterValueCodec.ToDataValue(item.Norm, data);
                }
            }
            else throw new InduLinkProtocolException("Unsupported Modbus area.");

            Logger.Info(BatchPlanDiagnostics.FormatExecutedGroup(
                READ_SOURCE, DeviceId, Kind, BatchOperationKind.Read, batch.Count,
                area.ToString(), start, length, elapsed.ElapsedMilliseconds,
                batch.Select(item => item.Request.Address).ToArray()));
        }

        private static TValue[] SliceItem<TValue>(TValue[] data, int start, MergeItem item)
        {
            var offset = item.Address.ZeroBasedAddress - start;
            var slice = new TValue[item.Norm.Length];
            Array.Copy(data, offset, slice, 0, slice.Length);
            return slice;
        }
    }
}
