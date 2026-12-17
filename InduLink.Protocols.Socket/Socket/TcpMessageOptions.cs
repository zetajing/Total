#nullable enable
using System;
using System.Text;
using InduLink.Transport;

namespace InduLink.Protocols.Socket;

/// <summary>事件式 TCP 的参数。时间单位为 TimeSpan，创建端点前完成配置。</summary>
public sealed class TcpMessageOptions
{
    /// <summary>文本编码，默认 UTF-8。二进制报文直接使用 Data。</summary>
    public Encoding Encoding { get; init; } = Encoding.UTF8;

    /// <summary>每个连接单独创建分帧器。默认以 CRLF 结束，最大正文 64 KiB。设为 null 时按原始字节块上报。</summary>
    public Func<ITcpMessageFramer>? CreateFramer { get; init; } =
        () => new DelimiterMessageFramer(new byte[] { 13, 10 }, 64 * 1024);

    /// <summary>客户端单次连接预算，默认 5 秒。</summary>
    public TimeSpan ConnectTimeout { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>单次发送含排队的等待预算，默认 5 秒。</summary>
    public TimeSpan SendTimeout { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>连续未收到字节的允许时间，默认不限。启用时请考虑设备的正常静默时间。</summary>
    public TimeSpan? IdleTimeout { get; init; }

    /// <summary>首次成功后断线是否自动重连，仅客户端使用。默认关闭，不重发业务消息。</summary>
    public bool AutoReconnect { get; init; }

    /// <summary>重连尝试间隔，默认 3 秒，最小 100 毫秒。</summary>
    public TimeSpan ReconnectDelay { get; init; } = TimeSpan.FromSeconds(3);

    /// <summary>可选心跳间隔，最小 100 毫秒。需同时提供对端支持的心跳正文。</summary>
    public TimeSpan? HeartbeatInterval { get; init; }

    /// <summary>不含分隔符和长度头的心跳正文。默认不发送，创建后不要修改数组。</summary>
    public byte[]? HeartbeatPayload { get; init; }

    /// <summary>服务端同时接入的会话上限，默认 100 个。</summary>
    public int MaxClients { get; init; } = 100;

    internal void Validate()
    {
        ArgumentNullException.ThrowIfNull(Encoding);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxClients);
        CheckInterval(ConnectTimeout, nameof(ConnectTimeout));
        CheckInterval(SendTimeout, nameof(SendTimeout));
        CheckInterval(ReconnectDelay, nameof(ReconnectDelay), 100);
        if (IdleTimeout.HasValue)
            CheckInterval(IdleTimeout.Value, nameof(IdleTimeout));

        if (HeartbeatInterval.HasValue != (HeartbeatPayload != null) || HeartbeatPayload?.Length == 0)
            throw new ArgumentException("心跳间隔和非空心跳正文必须同时配置。");
        if (HeartbeatInterval.HasValue)
            CheckInterval(HeartbeatInterval.Value, nameof(HeartbeatInterval), 100);
    }

    private static void CheckInterval(TimeSpan interval, string name, int minimum_ms = 1)
    {
        if (interval.TotalMilliseconds < minimum_ms || interval.TotalMilliseconds > int.MaxValue)
            throw new ArgumentOutOfRangeException(name);
    }
}

/// <summary>收到的完整帧。原始模式下只代表一次读取的字节，不能假设为一条消息。</summary>
public sealed class TcpMessageEventArgs : EventArgs
{
    internal TcpMessageEventArgs(TcpMessageSession session, byte[] data)
    {
        Session = session;
        Data = data;
    }

    /// <summary>产生本条消息的连接，可直接向此连接回复。</summary>
    public TcpMessageSession Session { get; }

    /// <summary>正文，不包含分帧头尾。多个订阅者共享该数组，请勿修改。</summary>
    public byte[] Data { get; }

    /// <summary>按配置的编码解码正文。</summary>
    public string Text => Session.Encoding.GetString(Data);

    /// <summary>不含分隔符的十六进制正文。</summary>
    public string Hex => Convert.ToHexString(Data);
}

/// <summary>连接、协议、后台任务或事件处理异常。</summary>
public sealed class TcpMessageErrorEventArgs : EventArgs
{
    internal TcpMessageErrorEventArgs(TcpMessageSession? session, Exception exception)
    {
        Session = session;
        Exception = exception;
    }

    /// <summary>相关会话，连接建立前可能为空。</summary>
    public TcpMessageSession? Session { get; }

    /// <summary>保留原始异常和堆栈。</summary>
    public Exception Exception { get; }
}
