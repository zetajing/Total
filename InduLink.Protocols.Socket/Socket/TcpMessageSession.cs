#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Transport;

namespace InduLink.Protocols.Socket;

/// <summary>一次实际 TCP 连接，每次重连都会创建新实例，旧实例不会转发到新连接。</summary>
public sealed class TcpMessageSession : EventArgs
{
    private readonly TcpMessageEndpoint _owner;
    private readonly TcpMessageOptions _options;
    private readonly ITcpMessageFramer? _framer;
    private readonly NetworkStream _stream;
    private readonly SemaphoreSlim _send_gate = new(1, 1);
    private readonly object _framing_sync = new();
    private readonly CancellationTokenSource _stop;
    private readonly CancellationToken _token;
    private readonly byte[]? _heartbeat;
    private long _sent;
    private long _received;
    private long _last_received;
    private long _last_sent;

    internal TcpMessageSession(TcpClient socket, TcpMessageEndpoint owner, CancellationToken token)
    {
        _owner = owner;
        _options = owner.Options;
        _framer = _options.CreateFramer?.Invoke();
        if (_options.CreateFramer != null && _framer == null)
            throw new InvalidOperationException("分帧器工厂返回了空值。");

        if (_options.HeartbeatPayload != null)
            _heartbeat = Encode(_options.HeartbeatPayload);

        var remote = (IPEndPoint)socket.Client.RemoteEndPoint!;
        RemoteEndPoint = remote.Address.IsIPv4MappedToIPv6
            ? new IPEndPoint(remote.Address.MapToIPv4(), remote.Port)
            : remote;
        _stream = socket.GetStream();
        _stop = CancellationTokenSource.CreateLinkedTokenSource(token);
        _token = _stop.Token;
    }

    /// <summary>本次连接的唯一标识。</summary>
    public Guid Id { get; } = Guid.NewGuid();

    /// <summary>对端 IP 和端口，断开后仍可用于记录。</summary>
    public IPEndPoint RemoteEndPoint { get; }

    /// <summary>本地尚未观察到本会话结束，不代表对端设备业务正常。</summary>
    public bool IsConnected => !_token.IsCancellationRequested;

    /// <summary>本次连接成功发送的总字节数，包含分帧开销及心跳。</summary>
    public long BytesSent => Interlocked.Read(ref _sent);

    /// <summary>本次连接已读取的原始字节数，包含未拼完的帧。</summary>
    public long BytesReceived => Interlocked.Read(ref _received);

    /// <summary>最后一次收到字节的 UTC 时间，尚未接收时为空。</summary>
    public DateTimeOffset? LastReceivedUtc => ReadTimestamp(Interlocked.Read(ref _last_received));

    /// <summary>最后一次成功写入网络流的 UTC 时间，尚未发送时为空。</summary>
    public DateTimeOffset? LastSentUtc => ReadTimestamp(Interlocked.Read(ref _last_sent));

    internal Encoding Encoding => _options.Encoding;
    internal Task Completion { get; set; } = Task.CompletedTask;

    private static DateTimeOffset? ReadTimestamp(long ticks)
    {
        return ticks == 0 ? null : new DateTimeOffset(ticks, TimeSpan.Zero);
    }

    /// <summary>发送一条正文，自动分帧。写入期间失败会终止本会话，不会重发。</summary>
    public Task SendAsync(byte[] data, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        token.ThrowIfCancellationRequested();
        return WriteFrameAsync(Encode(data), token);
    }

    /// <summary>按配置的编码发送文本，分隔符由分帧器添加。</summary>
    public Task SendTextAsync(string text, CancellationToken token = default)
    {
        return SendAsync(Encoding.GetBytes(text), token);
    }

    /// <summary>发送十六进制正文，允许空格分隔字节，例如 01 03 FF。</summary>
    public Task SendHexAsync(string hex, CancellationToken token = default)
    {
        return SendAsync(Convert.FromHexString(hex.Replace(" ", "")), token);
    }

    private byte[] Encode(byte[] data)
    {
        lock (_framing_sync)
            return _framer == null ? (byte[])data.Clone() : _framer.Encode(data);
    }

    private async Task WriteFrameAsync(byte[] frame, CancellationToken token)
    {
        if (!IsConnected)
            throw new IOException("该 TCP 会话已结束。");

        using var timeout = new CancellationTokenSource(_options.SendTimeout);
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(_token, token, timeout.Token);
        bool write_started = false;
        try
        {
            await _send_gate.WaitAsync(budget.Token).ConfigureAwait(false);
            try
            {
                budget.Token.ThrowIfCancellationRequested();
                write_started = true;
                await _stream.WriteAsync(frame.AsMemory(), budget.Token).ConfigureAwait(false);
                Interlocked.Add(ref _sent, frame.Length);
                Interlocked.Exchange(ref _last_sent, DateTime.UtcNow.Ticks);
            }
            catch
            {
                // 已交给网络流的字节可能只写了一部分，不能在原连接上继续拼接下一帧。
                if (write_started)
                    _stop.Cancel();
                throw;
            }
            finally
            {
                _send_gate.Release();
            }
        }
        catch (OperationCanceledException error) when (!token.IsCancellationRequested && timeout.IsCancellationRequested)
        {
            string message = write_started ? "发送超时，执行结果未知。" : "排队超时，尚未发送。";
            throw new TimeoutException(message, error);
        }
        catch (OperationCanceledException error) when (!token.IsCancellationRequested && _token.IsCancellationRequested)
        {
            throw new IOException("TCP 会话已结束。", error);
        }
    }

    internal async Task RunAsync()
    {
        Task heartbeat = Task.CompletedTask;
        try
        {
            _token.ThrowIfCancellationRequested();
            _owner.NotifyConnected(this);
            if (_heartbeat != null && !_token.IsCancellationRequested)
                heartbeat = SendHeartbeatAsync();

            await ReceiveAsync().ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (_token.IsCancellationRequested)
        {
            // 主动停止、心跳失败或发送中断触发接收退出。
        }
        catch (Exception error)
        {
            _owner.NotifyError(this, error);
        }
        finally
        {
            _stop.Cancel();
            await heartbeat.ConfigureAwait(false);
            // 等待正在写流的操作真正退出，再由连接拥有者释放 socket。
            await _send_gate.WaitAsync().ConfigureAwait(false);
            _send_gate.Release();
            _stop.Dispose();
        }
    }

    private async Task SendHeartbeatAsync()
    {
        try
        {
            using var timer = new PeriodicTimer(_options.HeartbeatInterval!.Value);
            while (await timer.WaitForNextTickAsync(_token).ConfigureAwait(false))
                await WriteFrameAsync(_heartbeat!, _token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (_token.IsCancellationRequested)
        {
            // 会话退出时终止计时器。
        }
        catch (Exception error)
        {
            _owner.NotifyError(this, error);
            _stop.Cancel();
        }
    }

    private async Task ReceiveAsync()
    {
        var buffer = new byte[4096];
        var pending = new List<byte>();
        while (!_token.IsCancellationRequested)
        {
            int count = await ReadChunkAsync(buffer).ConfigureAwait(false);
            _token.ThrowIfCancellationRequested();
            if (count == 0)
            {
                if (pending.Count > 0)
                    throw new InvalidDataException("对端在一帧完成之前关闭了连接。");
                return;
            }

            Interlocked.Add(ref _received, count);
            Interlocked.Exchange(ref _last_received, DateTime.UtcNow.Ticks);
            if (_framer == null)
            {
                _owner.NotifyMessage(this, buffer[..count]);
                continue;
            }

            // 一个连接只有一个读取者，断线时丢弃该连接的半帧。
            pending.AddRange(new ArraySegment<byte>(buffer, 0, count));
            while (!_token.IsCancellationRequested)
            {
                int before = pending.Count;
                byte[] payload;
                lock (_framing_sync)
                {
                    if (!_framer.TryExtractFrame(pending, out payload))
                        break;
                }
                if (pending.Count >= before)
                    throw new InvalidDataException("分帧器返回成功但没有消费字节。");
                _owner.NotifyMessage(this, payload);
            }
        }
    }

    private async Task<int> ReadChunkAsync(byte[] buffer)
    {
        if (!_options.IdleTimeout.HasValue)
            return await _stream.ReadAsync(buffer.AsMemory(), _token).ConfigureAwait(false);

        using var budget = CancellationTokenSource.CreateLinkedTokenSource(_token);
        budget.CancelAfter(_options.IdleTimeout.Value);
        try
        {
            return await _stream.ReadAsync(buffer.AsMemory(), budget.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException error) when (!_token.IsCancellationRequested)
        {
            throw new TimeoutException("TCP 接收空闲时间超过配置上限。", error);
        }
    }
}
