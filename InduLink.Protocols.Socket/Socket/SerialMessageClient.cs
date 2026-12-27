#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Ports;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Transport;

[assembly: InternalsVisibleTo("InduLink.Tests")]

namespace InduLink.Protocols.Socket;

/// <summary>串口消息，Data 不含分隔符。原始模式下可能只有半帧。</summary>
public sealed class SerialMessageEventArgs : EventArgs
{
    internal SerialMessageEventArgs(byte[] data, Encoding encoding)
    {
        Data = data;
        _encoding = encoding;
    }

    private readonly Encoding _encoding;
    /// <summary>原始负载。</summary>
    public byte[] Data { get; }
    /// <summary>按配置解码的文本。</summary>
    public string Text => _encoding.GetString(Data);
    /// <summary>不带空格的十六进制字符串。</summary>
    public string Hex => Convert.ToHexString(Data);
}

/// <summary>常规串口持续收发。每次打开使用新的接收缓冲区，故障后不补发指令。</summary>
public sealed class SerialMessageClient : IAsyncDisposable
{
    private readonly object _sync = new();
    private readonly SemaphoreSlim _write = new(1, 1);
    private readonly Func<Stream> _open;
    private CancellationTokenSource? _stop;
    private Task _worker = Task.CompletedTask;
    private TaskCompletionSource? _started;
    private volatile Stream? _stream;
    private bool _disposed;
    private long _received;
    private long _sent;

    /// <summary>创建串口，默认 9600、8N1。实际打开在 OpenAsync 中完成。</summary>
    public SerialMessageClient(string port_name, int baud_rate = 9600, int data_bits = 8,
        Parity parity = Parity.None, StopBits stop_bits = StopBits.One)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(port_name);
        _open = () => new PortStream(port_name, baud_rate, data_bits, parity, stop_bits);
    }

    internal SerialMessageClient(Func<Stream> open) => _open = open;

    /// <summary>文本编码，默认 UTF-8。</summary>
    public Encoding Encoding { get; init; } = Encoding.UTF8;
    /// <summary>双向分帧，默认 CRLF。设为 null 使用原始流。</summary>
    public ITcpMessageFramer? Framer { get; init; } = new DelimiterMessageFramer(new byte[] { 13, 10 }, 65536);
    /// <summary>仅原始模式可用，累计字节到空闲达到指定毫秒后作为一帧，0 表示读到即上报。</summary>
    public int IdleFrameMilliseconds { get; init; }
    /// <summary>成功打开后发生读故障时是否尝试重新打开，默认关闭。</summary>
    public bool AutoReconnect { get; init; }
    /// <summary>重开间隔，默认 3 秒。</summary>
    public TimeSpan ReconnectDelay { get; init; } = TimeSpan.FromSeconds(3);
    /// <summary>当前是否有可用流。</summary>
    public bool IsOpen => _stream != null;
    /// <summary>累计接收字节，含帧开销。</summary>
    public long BytesReceived => Interlocked.Read(ref _received);
    /// <summary>累计成功写出的字节，含帧开销。</summary>
    public long BytesSent => Interlocked.Read(ref _sent);
    /// <summary>后台消息回调，禁止同步等待关闭。</summary>
    public event EventHandler<SerialMessageEventArgs>? MessageReceived;
    /// <summary>读故障、重开失败或回调异常。</summary>
    public event EventHandler<Exception>? Error;
    /// <summary>打开或关闭后通知当前状态。</summary>
    public event EventHandler<bool>? ConnectionChanged;

    /// <summary>打开并启动接收。首次打开失败向调用方抛出，token 仅控制启动。</summary>
    public Task OpenAsync(CancellationToken token = default)
    {
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            token.ThrowIfCancellationRequested();
            if (!_worker.IsCompleted)
            {
                if (_stop!.IsCancellationRequested) throw new InvalidOperationException("串口正在停止");
                return _started!.Task;
            }
            if (IdleFrameMilliseconds < 0 || (Framer != null && IdleFrameMilliseconds > 0))
                throw new ArgumentException("空闲分帧需要原始流和正毫秒数");
            if (ReconnectDelay < TimeSpan.FromMilliseconds(100) || ReconnectDelay > TimeSpan.FromDays(1))
                throw new ArgumentOutOfRangeException(nameof(ReconnectDelay));
            ArgumentNullException.ThrowIfNull(Encoding);
            _stop?.Dispose();
            _stop = new CancellationTokenSource();
            _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _worker = Task.Run(() => RunAsync(_started, token, _stop.Token));
            return _started.Task;
        }
    }

    private async Task RunAsync(TaskCompletionSource started, CancellationToken startup, CancellationToken stop)
    {
        try
        {
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    using var stream = _open();
                    if (!started.Task.IsCompleted) startup.ThrowIfCancellationRequested();
                    stop.ThrowIfCancellationRequested();
                    _stream = stream;
                    started.TrySetResult();
                    Notify(ConnectionChanged, true);
                    try
                    {
                        Receive(stream, stop);
                    }
                    finally
                    {
                        _stream = null;
                        await _write.WaitAsync().ConfigureAwait(false);
                        _write.Release();
                        Notify(ConnectionChanged, false);
                    }
                }
                catch (OperationCanceledException) when (stop.IsCancellationRequested || !started.Task.IsCompleted)
                {
                    break;
                }
                catch (Exception error)
                {
                    if (started.TrySetException(error)) return;
                    Notify(Error, error);
                    if (!AutoReconnect) break;
                    await Task.Delay(ReconnectDelay, stop).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // 重开等待被主动关闭打断。
        }
        finally
        {
            started.TrySetCanceled();
        }
    }

    private void Receive(Stream stream, CancellationToken token)
    {
        var buffer = new List<byte>();
        var chunk = new byte[4096];
        var idle = Stopwatch.StartNew();
        while (!token.IsCancellationRequested)
        {
            int count;
            try
            {
                count = stream.Read(chunk, 0, chunk.Length);
            }
            catch (TimeoutException)
            {
                if (buffer.Count > 0 && IdleFrameMilliseconds > 0 && idle.ElapsedMilliseconds >= IdleFrameMilliseconds)
                {
                    Notify(MessageReceived, new SerialMessageEventArgs(buffer.ToArray(), Encoding));
                    buffer.Clear();
                }
                continue;
            }
            if (count == 0) throw new EndOfStreamException("串口数据流已结束");
            Interlocked.Add(ref _received, count);
            idle.Restart();
            if (Framer == null && IdleFrameMilliseconds == 0)
            {
                Notify(MessageReceived, new SerialMessageEventArgs(chunk[..count], Encoding));
                continue;
            }
            buffer.AddRange(new ArraySegment<byte>(chunk, 0, count));
            if (Framer == null && buffer.Count > 65536) throw new InvalidDataException("空闲帧超过 64 KiB");
            while (!token.IsCancellationRequested && Framer != null && Framer.TryExtractFrame(buffer, out var frame))
                Notify(MessageReceived, new SerialMessageEventArgs(frame, Encoding));
        }
    }

    private void Notify<T>(EventHandler<T>? handlers, T args)
    {
        if (handlers == null) return;
        foreach (EventHandler<T> callback in handlers.GetInvocationList())
        {
            try { callback(this, args); }
            catch (Exception error)
            {
                if (args is Exception) Trace.TraceError(error.ToString());
                else Notify(Error, error);
            }
        }
    }

    /// <summary>使用指定编码发送文本，自动封帧。</summary>
    public Task SendTextAsync(string text, CancellationToken token = default) =>
        SendAsync(Encoding.GetBytes(text), token);

    /// <summary>发送偶数位无空格十六进制负载。</summary>
    public Task SendHexAsync(string hex, CancellationToken token = default) =>
        SendAsync(Convert.FromHexString(hex), token);

    /// <summary>串行发送。排队最多 2 秒，底层同步写开始后等待真实结果，不重发。</summary>
    public async Task SendAsync(byte[] data, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        var stream = _stream ?? throw new InvalidOperationException("串口未打开");
        var frame = Framer?.Encode(data) ?? (byte[])data.Clone();
        if (!await _write.WaitAsync(2000, token).ConfigureAwait(false)) throw new TimeoutException("串口发送排队超时");
        try
        {
            await Task.Run(() =>
            {
                if (_stream != stream || _stop!.IsCancellationRequested) throw new IOException("串口连接已更换");
                stream.Write(frame, 0, frame.Length);
                Interlocked.Add(ref _sent, frame.Length);
            }, token).ConfigureAwait(false);
        }
        finally { _write.Release(); }
    }

    /// <summary>停止接收和重开，等待当前读写退出后释放端口。</summary>
    public Task CloseAsync()
    {
        lock (_sync)
        {
            if (!_worker.IsCompleted) _stop?.Cancel();
            return _worker;
        }
    }

    /// <summary>永久关闭此实例。</summary>
    public async ValueTask DisposeAsync()
    {
        lock (_sync) _disposed = true;
        await CloseAsync().ConfigureAwait(false);
        lock (_sync) _stop?.Dispose();
    }

    // 使用 SerialPort 自身的有限读写超时，避免 BaseStream 异步读取消后仍占用端口。
    private sealed class PortStream : Stream
    {
        private readonly SerialPort _port;
        public PortStream(string name, int baud, int bits, Parity parity, StopBits stop)
        {
            _port = new SerialPort(name, baud, parity, bits, stop) { ReadTimeout = 50, WriteTimeout = 2000 };
            try { _port.Open(); }
            catch { _port.Dispose(); throw; }
        }
        public override int Read(byte[] buffer, int offset, int count) => _port.Read(buffer, offset, count);
        public override void Write(byte[] buffer, int offset, int count) => _port.Write(buffer, offset, count);
        protected override void Dispose(bool disposing)
        {
            if (disposing) _port.Dispose();
            base.Dispose(disposing);
        }
        public override bool CanRead => true;
        public override bool CanWrite => true;
        public override bool CanSeek => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() => _port.BaseStream.Flush();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }
}
