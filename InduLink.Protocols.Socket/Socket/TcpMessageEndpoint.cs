#nullable enable
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace InduLink.Protocols.Socket;

/// <summary>事件式 TCP 的公共生命周期。回调在后台执行，处理程序应快速返回，不能同步等待当前循环退出。</summary>
public abstract class TcpMessageEndpoint : IAsyncDisposable
{
    private readonly object _sync = new();
    private CancellationTokenSource? _stop;
    private Task _loop = Task.CompletedTask;
    private TaskCompletionSource? _ready;
    private bool _disposed;

    private protected TcpMessageEndpoint(TcpMessageOptions? options)
    {
        Options = options ?? new TcpMessageOptions();
        Options.Validate();
    }

    internal TcpMessageOptions Options { get; }

    /// <summary>建立连接时触发。服务端每个新会话触发一次。</summary>
    public event EventHandler<TcpMessageSession>? Connected;

    /// <summary>会话已结束，当前会话的剩余字节不会交给新连接。</summary>
    public event EventHandler<TcpMessageSession>? Disconnected;

    /// <summary>接收到一条完整消息或原始字节块。同一会话按接收顺序分发。</summary>
    public event EventHandler<TcpMessageEventArgs>? MessageReceived;

    /// <summary>连接、接收、心跳或用户回调故障。主动调用的发送方法通过返回任务报告异常。</summary>
    public event EventHandler<TcpMessageErrorEventArgs>? Error;

    /// <summary>生命周期任务仍在运行，包括连接和重连等待。</summary>
    public bool IsRunning
    {
        get
        {
            lock (_sync)
                return !_loop.IsCompleted && _stop?.IsCancellationRequested == false;
        }
    }

    private protected Task StartCoreAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_loop.IsCompleted)
            {
                if (_stop!.IsCancellationRequested)
                    throw new InvalidOperationException("上一次停止尚未完成。");
                return _ready!.Task.WaitAsync(token);
            }

            _stop?.Dispose();
            _stop = new CancellationTokenSource();
            var stop = _stop.Token;
            var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _ready = ready;
            // 即使本机连接立即成功，也不在窗体线程或生命周期锁内分发事件。
            _loop = Task.Run(() => RunGuardedAsync(ready, token, stop));
            return WaitForStartupAsync(ready.Task, _loop);
        }
    }

    private static async Task WaitForStartupAsync(Task ready, Task loop)
    {
        try
        {
            await ready.ConfigureAwait(false);
        }
        catch
        {
            // 初次失败返回后，调用方可以立即修正配置或重试。
            await loop.ConfigureAwait(false);
            throw;
        }
    }

    private async Task RunGuardedAsync(TaskCompletionSource ready, CancellationToken startup, CancellationToken stop)
    {
        try
        {
            await RunAsync(ready, startup, stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested ||
            (startup.IsCancellationRequested && !ready.Task.IsCompleted))
        {
            // 由 finally 在资源回收后通知启动方。
        }
        catch (Exception error)
        {
            if (!ready.TrySetException(error))
                NotifyError(null, error);
        }
        finally
        {
            ready.TrySetCanceled(stop.IsCancellationRequested ? stop : startup);
        }
    }

    private protected abstract Task RunAsync(TaskCompletionSource ready, CancellationToken startup, CancellationToken stop);

    private protected Task StopCoreAsync(CancellationToken token)
    {
        lock (_sync)
        {
            _stop?.Cancel();
            return _loop.WaitAsync(token);
        }
    }

    /// <summary>请求停止并等待所有会话退出，释放后不能再启动。</summary>
    public async ValueTask DisposeAsync()
    {
        lock (_sync)
            _disposed = true;
        await StopCoreAsync(CancellationToken.None).ConfigureAwait(false);
        lock (_sync)
        {
            _stop?.Dispose();
            _stop = null;
        }
    }

    internal void NotifyConnected(TcpMessageSession session) => Publish(Connected, session, session);
    internal void NotifyDisconnected(TcpMessageSession session) => Publish(Disconnected, session, session);
    internal void NotifyMessage(TcpMessageSession session, byte[] data) =>
        Publish(MessageReceived, new TcpMessageEventArgs(session, data), session);

    private void Publish<T>(EventHandler<T>? handlers, T args, TcpMessageSession session) where T : EventArgs
    {
        if (handlers == null)
            return;

        foreach (EventHandler<T> handler in handlers.GetInvocationList())
        {
            try
            {
                handler(this, args);
            }
            catch (Exception error)
            {
                NotifyError(session, error);
            }
        }
    }

    internal void NotifyError(TcpMessageSession? session, Exception error)
    {
        var handlers = Error;
        if (handlers == null)
        {
            Trace.TraceError(error.ToString());
            return;
        }

        var args = new TcpMessageErrorEventArgs(session, error);
        foreach (EventHandler<TcpMessageErrorEventArgs> handler in handlers.GetInvocationList())
        {
            try
            {
                handler(this, args);
            }
            catch (Exception callback_error)
            {
                Trace.TraceError(callback_error.ToString());
            }
        }
    }
}
