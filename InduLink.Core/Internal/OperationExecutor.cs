using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Exceptions;

namespace InduLink.Runtime;

internal static class OperationExecutor
{
    public static TimeSpan GetBatchTimeout(IEnumerable<TimeSpan?> timeouts, TimeSpan fallback)
    {
        var budget = fallback;
        foreach (var timeout in timeouts)
        {
            if (timeout > budget) budget = timeout.Value;
        }
        return budget;
    }

    public static async ValueTask<TimeSpan> AcquireAsync(
        SemaphoreSlim gate, Stopwatch elapsed, TimeSpan budget, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var remaining = budget - elapsed.Elapsed;
        if (remaining <= TimeSpan.Zero || !await gate.WaitAsync(remaining, token).ConfigureAwait(false))
            return TimeSpan.Zero;

        // 线程池繁忙时可能已经拿到锁，但恢复执行时命令已过期。
        remaining = budget - elapsed.Elapsed;
        if (remaining > TimeSpan.Zero && !token.IsCancellationRequested) return remaining;

        gate.Release();
        token.ThrowIfCancellationRequested();
        return TimeSpan.Zero;
    }
}
