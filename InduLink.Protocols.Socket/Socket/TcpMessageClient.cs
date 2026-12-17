#nullable enable
using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace InduLink.Protocols.Socket;

/// <summary>事件式 TCP 客户端，适用于扫码枪等主动上报设备。每个连接只有一个接收循环。</summary>
public sealed class TcpMessageClient : TcpMessageEndpoint
{
    private readonly string _host;
    private readonly int _port;
    private volatile TcpMessageSession? _session;
    private volatile bool _reconnecting;

    /// <summary>配置目标主机和端口。默认 UTF-8、CRLF 分帧，不自动重连。</summary>
    public TcpMessageClient(string host, int port, TcpMessageOptions? options = null) : base(options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);
        if (port < 1 || port > 65535)
            throw new ArgumentOutOfRangeException(nameof(port));
        _host = host.Trim();
        _port = port;
    }

    /// <summary>当前会话，未连接时为空。需要回复旧消息时请使用该消息自己的 Session。</summary>
    public TcpMessageSession? Session => _session;

    /// <summary>当前会话已建立且尚未结束。</summary>
    public bool IsConnected => _session?.IsConnected == true;

    /// <summary>是否正在等待或尝试断线重连。</summary>
    public bool IsReconnecting => _reconnecting;

    /// <summary>等待首次连接。初次失败直接抛出异常，成功后令牌不再控制后台任务。</summary>
    public Task ConnectAsync(CancellationToken token = default)
    {
        if (_reconnecting)
            throw new InvalidOperationException("正在自动重连，请勿重复连接。");
        return StartCoreAsync(token);
    }

    /// <summary>停止接收和重连，等待清理。取消令牌只取消等待。</summary>
    public Task DisconnectAsync(CancellationToken token = default) => StopCoreAsync(token);

    /// <summary>发送一条二进制正文，未连接时直接失败。</summary>
    public Task SendAsync(byte[] data, CancellationToken token = default) =>
        GetSession().SendAsync(data, token);

    /// <summary>按配置的编码发送一条文本正文。</summary>
    public Task SendTextAsync(string text, CancellationToken token = default) =>
        GetSession().SendTextAsync(text, token);

    /// <summary>将十六进制文本转成字节后发送，允许空格分隔。</summary>
    public Task SendHexAsync(string hex, CancellationToken token = default) =>
        GetSession().SendHexAsync(hex, token);

    private TcpMessageSession GetSession()
    {
        return _session ?? throw new InvalidOperationException("TCP 客户端尚未连接。");
    }

    private protected override async Task RunAsync(
        TaskCompletionSource ready, CancellationToken startup, CancellationToken stop)
    {
        try
        {
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    using var socket = new TcpClient();
                    var first = ready.Task.IsCompleted ? CancellationToken.None : startup;
                    await OpenSocketAsync(socket, first, stop).ConfigureAwait(false);
                    stop.ThrowIfCancellationRequested();
                    var session = new TcpMessageSession(socket, this, stop);
                    _session = session;
                    _reconnecting = false;
                    ready.TrySetResult();
                    try
                    {
                        await session.RunAsync().ConfigureAwait(false);
                    }
                    finally
                    {
                        _session = null;
                        _reconnecting = Options.AutoReconnect && !stop.IsCancellationRequested;
                        NotifyDisconnected(session);
                    }
                }
                catch (Exception error) when (ready.Task.IsCompleted && !stop.IsCancellationRequested)
                {
                    NotifyError(null, error);
                }

                if (!Options.AutoReconnect || stop.IsCancellationRequested)
                    return;
                await Task.Delay(Options.ReconnectDelay, stop).ConfigureAwait(false);
            }
        }
        finally
        {
            _reconnecting = false;
        }
    }

    private async Task OpenSocketAsync(TcpClient socket, CancellationToken startup, CancellationToken stop)
    {
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(startup, stop);
        budget.CancelAfter(Options.ConnectTimeout);
        try
        {
            await socket.ConnectAsync(_host, _port, budget.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException error) when (!startup.IsCancellationRequested && !stop.IsCancellationRequested)
        {
            throw new TimeoutException($"连接 {_host}:{_port} 超时。", error);
        }
    }
}
