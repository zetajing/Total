using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Diagnostics;

namespace InduLink.Runtime;

internal sealed class OperationExecutor
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly IInduLinkLogger _logger;
    private readonly string _device;
    private readonly ProtocolKind _kind;
    private int _waiting;

    public OperationExecutor(IInduLinkLogger logger, string device, ProtocolKind kind)
    {
        _logger = logger;
        _device = device;
        _kind = kind;
    }

    public int WaitingCount => Volatile.Read(ref _waiting);

    public Task WaitAsync(CancellationToken token = default) => _gate.WaitAsync(token);
    public Task<bool> WaitAsync(TimeSpan timeout) => _gate.WaitAsync(timeout);
    public void Release() => _gate.Release();

    public void ReleaseAfterCancellation(Task pending, string operation)
    {
        // 调用方停止等待时，底层驱动可能还占用同一条连接。
        if (pending == null)
        {
            _gate.Release();
            return;
        }
        _ = CompleteAndReleaseAsync(pending, operation);
    }

    private async Task CompleteAndReleaseAsync(Task pending, string operation)
    {
        try
        {
            await pending.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (pending.IsCanceled)
        {
            return;
        }
        catch (Exception error)
        {
            _logger.Error(
                $"Late {operation} core task failed after its caller stopped waiting " +
                $"| Device={_device} | Protocol={_kind}", error);
        }
        finally
        {
            _gate.Release();
        }
    }

    public static TimeSpan GetBatchTimeout(IEnumerable<TimeSpan?> timeouts, TimeSpan fallback)
    {
        var budget = fallback;
        foreach (var timeout in timeouts)
        {
            if (timeout > budget) budget = timeout.Value;
        }
        return budget;
    }

    public async ValueTask<TimeSpan> AcquireAsync(
        Stopwatch elapsed, TimeSpan budget, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var remaining = budget - elapsed.Elapsed;
        if (remaining <= TimeSpan.Zero) return TimeSpan.Zero;

        Interlocked.Increment(ref _waiting);
        try
        {
            if (!await _gate.WaitAsync(remaining, token).ConfigureAwait(false))
                return TimeSpan.Zero;
        }
        finally
        {
            Interlocked.Decrement(ref _waiting);
        }

        // 线程池繁忙时可能已经拿到锁，但恢复执行时命令已过期。
        remaining = budget - elapsed.Elapsed;
        if (remaining > TimeSpan.Zero && !token.IsCancellationRequested) return remaining;

        _gate.Release();
        token.ThrowIfCancellationRequested();
        return TimeSpan.Zero;
    }
}
