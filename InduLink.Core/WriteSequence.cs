using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Exceptions;

namespace InduLink.Runtime;

public enum WriteStatus
{
    NotExecuted,
    Succeeded,
    Failed,
    Unknown,
    Cancelled
}

public sealed record WriteOutcome(WriteRequest Request, WriteStatus Status, Exception Error = null);

public static class WriteSequence
{
    /// <summary>逐项确认，首个异常后停止。每项独立获得设备锁，不保证整组原子性。</summary>
    public static async Task<IReadOnlyList<WriteOutcome>> WriteWithResultsAsync(
        this IInduLinkClient client, IEnumerable<WriteRequest> requests,
        CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(requests);
        var items = requests.ToArray();
        foreach (var item in items)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.Address) ||
                !string.Equals(item.DeviceId, client.DeviceId, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("批次包含无效地址或其他设备。", nameof(requests));
        }

        var results = new List<WriteOutcome>(items.Length);
        bool can_write = true;
        foreach (var item in items)
        {
            if (!can_write)
            {
                results.Add(new WriteOutcome(item, WriteStatus.NotExecuted));
                continue;
            }

            var result = await WriteOneAsync(client, item, token).ConfigureAwait(false);
            results.Add(result);
            can_write = result.Status == WriteStatus.Succeeded;
        }
        return results;
    }

    private static async Task<WriteOutcome> WriteOneAsync(
        IInduLinkClient client, WriteRequest request, CancellationToken token)
    {
        if (token.IsCancellationRequested)
            return new WriteOutcome(request, WriteStatus.Cancelled);
        try
        {
            await client.WriteAsync(request, token).ConfigureAwait(false);
            return new WriteOutcome(request, WriteStatus.Succeeded);
        }
        catch (Exception error)
        {
            // 自定义驱动可能在发出请求之后才报告取消，不能据此判定未写入。
            var status = error switch
            {
                InduLinkQueueTimeoutException => WriteStatus.NotExecuted,
                InduLinkAddressParseException => WriteStatus.Failed,
                InduLinkDataConversionException => WriteStatus.Failed,
                _ => WriteStatus.Unknown
            };
            return new WriteOutcome(request, status, error);
        }
    }
}
