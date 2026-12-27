#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace InduLink.Protocols.Socket;

/// <summary>多会话 TCP 服务端。每个会话独立收发、分帧、统计和超时。</summary>
public sealed class TcpMessageServer : TcpMessageEndpoint
{
    private readonly IPAddress _address;
    private readonly int _port;
    private readonly ConcurrentDictionary<Guid, TcpMessageSession> _sessions = new();
    private volatile IPEndPoint? _local;

    /// <summary>监听指定本地地址。端口 0 由系统分配，启动后读取 LocalEndPoint。</summary>
    public TcpMessageServer(IPAddress address, int port, TcpMessageOptions? options = null) : base(options)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (port < 0 || port > 65535)
            throw new ArgumentOutOfRangeException(nameof(port));
        _address = address;
        _port = port;
    }

    /// <summary>当前监听地址，未监听时为空。</summary>
    public IPEndPoint? LocalEndPoint => _local;

    /// <summary>当前连接数。</summary>
    public int ClientCount => _sessions.Count(pair => pair.Value.IsConnected);

    /// <summary>获取当前会话快照，按 Id 选择会话后可直接发送。</summary>
    public IReadOnlyCollection<TcpMessageSession> Sessions =>
        _sessions.Values.Where(session => session.IsConnected).ToArray();

    /// <summary>启动监听，重复启动不会创建第二个接受循环。</summary>
    public Task StartAsync(CancellationToken token = default) => StartCoreAsync(token);

    /// <summary>停止接入并等待会话结束。取消令牌只取消等待。</summary>
    public Task StopAsync(CancellationToken token = default) => StopCoreAsync(token);

    /// <summary>向指定会话发送正文，会话已断开时失败，不会转发给重连后的设备。</summary>
    public Task SendAsync(Guid session_id, byte[] data, CancellationToken token = default)
    {
        if (!_sessions.TryGetValue(session_id, out var session))
            throw new KeyNotFoundException("指定的 TCP 会话已不存在。");
        return session.SendAsync(data, token);
    }

    /// <summary>向当前会话快照广播正文。任一失败时任务失败，其他设备可能已收到，不能整批重发。</summary>
    public Task BroadcastAsync(byte[] data, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        token.ThrowIfCancellationRequested();
        var sessions = Sessions;
        if (sessions.Count == 0)
            throw new InvalidOperationException("没有可广播的客户端。");

        var tasks = new List<Task>(sessions.Count);
        foreach (var session in sessions)
            tasks.Add(SendOneAsync(session, data, token));
        return Task.WhenAll(tasks);
    }

    private async Task SendOneAsync(TcpMessageSession session, byte[] data, CancellationToken token)
    {
        try
        {
            await session.SendAsync(data, token).ConfigureAwait(false);
        }
        catch (Exception error) when (!token.IsCancellationRequested)
        {
            NotifyError(session, error);
            throw;
        }
    }

    private protected override async Task RunAsync(
        TaskCompletionSource ready, CancellationToken startup, CancellationToken stop)
    {
        startup.ThrowIfCancellationRequested();
        stop.ThrowIfCancellationRequested();
        using var listener = new TcpListener(_address, _port);
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(stop);
        listener.Start();
        _local = (IPEndPoint)listener.LocalEndpoint;
        ready.TrySetResult();
        try
        {
            while (!stop.IsCancellationRequested)
            {
                TcpClient socket;
                try
                {
                    socket = await listener.AcceptTcpClientAsync(stop).ConfigureAwait(false);
                }
                catch (SocketException error) when (error.SocketErrorCode == SocketError.ConnectionReset ||
                    error.SocketErrorCode == SocketError.ConnectionAborted)
                {
                    // 对端在接受连接前退出，不影响其他已建立的会话。
                    NotifyError(null, error);
                    await Task.Delay(100, stop).ConfigureAwait(false);
                    continue;
                }
                try
                {
                    if (_sessions.Count >= Options.MaxClients)
                        throw new InvalidOperationException("已达到 TCP 服务端连接数上限。");

                    var session = new TcpMessageSession(socket, this, lifetime.Token);
                    _sessions[session.Id] = session;
                    // 每会话一个受上限约束的任务，慢回调不能占用接受循环。
                    session.Completion = Task.Run(() => RunSessionAsync(socket, session));
                }
                catch (Exception error)
                {
                    socket.Dispose();
                    NotifyError(null, error);
                }
            }
        }
        finally
        {
            _local = null;
            listener.Stop();
            lifetime.Cancel();
            await Task.WhenAll(_sessions.Values.Select(session => session.Completion)).ConfigureAwait(false);
        }
    }

    private async Task RunSessionAsync(TcpClient socket, TcpMessageSession session)
    {
        using (socket)
        {
            try
            {
                await session.RunAsync().ConfigureAwait(false);
            }
            catch (Exception error)
            {
                NotifyError(session, error);
            }
            finally
            {
                NotifyDisconnected(session);
                _sessions.TryRemove(session.Id, out _);
            }
        }
    }
}
