using System.Threading.Channels;
using InduLink.Protocols.Socket;
using InduLink.Transport;

namespace TcpSample;

public partial class MainForm : Form
{
    private const int MAX_LINES = 500;
    private const int MAX_PREVIEW_BYTES = 256;
    private readonly Channel<string> _messages = Channel.CreateBounded<string>(
        new BoundedChannelOptions(MAX_LINES) { FullMode = BoundedChannelFullMode.DropOldest });
    private TcpMessageEndpoint? _endpoint;
    private CancellationTokenSource? _operation;
    private bool _closing;
    private volatile bool _show_hex;

    public MainForm()
    {
        InitializeComponent();
        ConfigureWindow();
        mode.SelectedIndexChanged += (_, _) => RefreshState();
        mode.SelectedIndex = 0;
        hex.CheckedChanged += (_, _) => _show_hex = hex.Checked;
        start.Click += StartEndpoint;
        stop.Click += StopEndpoint;
        send.Click += SendMessage;
        clear.Click += (_, _) => log.Clear();
        refresh.Tick += RefreshDisplay;
        FormClosing += RequestClose;
        refresh.Start();
    }

    private TcpMessageOptions ReadOptions()
    {
        int size = (int)length.Value;
        return new TcpMessageOptions
        {
            AutoReconnect = reconnect.Checked,
            CreateFramer = mode.SelectedIndex switch
            {
                0 => () => new DelimiterMessageFramer(new byte[] { 13, 10 }, 65536),
                1 => () => new DelimiterMessageFramer(new byte[] { 10 }, 65536),
                2 => () => new FixedLengthMessageFramer(size),
                3 => () => new LengthPrefixMessageFramer(2, 65535),
                4 => () => new LengthPrefixMessageFramer(4, 65536),
                5 => null,
                _ => throw new InvalidOperationException("请选择分帧方式。")
            }
        };
    }

    private async void StartEndpoint(object? sender, EventArgs args)
    {
        if (_endpoint != null || _operation != null || _closing)
            return;

        using var cancel = new CancellationTokenSource();
        _operation = cancel;
        try
        {
            _endpoint = CreateEndpoint(ReadOptions());
            _endpoint.Connected += (_, session) => AddLog($"已连接  {session.RemoteEndPoint}");
            _endpoint.Disconnected += (_, session) => AddLog($"已断开  {session.RemoteEndPoint}");
            _endpoint.Error += (_, error) => AddLog($"异常  {error.Session?.RemoteEndPoint}  {error.Exception.Message}");
            _endpoint.MessageReceived += ReceiveMessage;
            RefreshState();
            await StartAsync(_endpoint, cancel.Token);
            AddLog("启动完成");
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            AddLog("启动已取消");
            await ReleaseAsync();
        }
        catch (Exception error)
        {
            AddLog($"启动失败  {error.Message}");
            await ReleaseAsync();
        }
        finally
        {
            FinishOperation();
        }
    }

    private async void StopEndpoint(object? sender, EventArgs args)
    {
        if (_operation != null || _endpoint == null)
            return;

        using var cancel = new CancellationTokenSource();
        _operation = cancel;
        RefreshState();
        await ReleaseAsync();
        FinishOperation();
    }

    private async Task ReleaseAsync()
    {
        var endpoint = _endpoint;
        _endpoint = null;
        if (endpoint == null)
            return;
        try
        {
            await endpoint.DisposeAsync();
            AddLog("已停止");
        }
        catch (Exception error)
        {
            AddLog($"释放失败  {error.Message}");
            System.Diagnostics.Trace.TraceError(error.ToString());
        }
    }

    private async void SendMessage(object? sender, EventArgs args)
    {
        if (_operation != null || _endpoint == null || _closing)
            return;

        using var cancel = new CancellationTokenSource();
        _operation = cancel;
        RefreshState();
        try
        {
            byte[] data = hex.Checked
                ? Convert.FromHexString(input.Text.Replace(" ", ""))
                : System.Text.Encoding.UTF8.GetBytes(input.Text);
            if (data.Length == 0)
                throw new ArgumentException("请输入非空正文。");

            await SendAsync(_endpoint, data, cancel.Token);
            AddLog($"发送  {data.Length} 字节  {Preview(data)}");
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            AddLog("已取消发送，请核对对端结果。");
        }
        catch (Exception error)
        {
            AddLog($"发送未确认  {error.Message}");
        }
        finally
        {
            FinishOperation();
        }
    }

    private void ReceiveMessage(object? sender, TcpMessageEventArgs message)
    {
        AddLog($"接收  {message.Session.RemoteEndPoint}  {message.Data.Length} 字节  {Preview(message.Data)}");
    }

    private string Preview(byte[] data)
    {
        var bytes = data.AsSpan(0, Math.Min(MAX_PREVIEW_BYTES, data.Length));
        string text = _show_hex ? Convert.ToHexString(bytes) : System.Text.Encoding.UTF8.GetString(bytes);
        return data.Length > bytes.Length ? text + "…" : text;
    }

    private void AddLog(string message)
    {
        // 后台只排入有限条预览。UI 慢时丢弃旧显示行，不阻塞接收线程。
        message = message.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\0", "\\0");
        _messages.Writer.TryWrite($"{DateTime.Now:HH:mm:ss.fff}  {message}");
    }

    private void RefreshDisplay(object? sender, EventArgs args)
    {
        var batch = new System.Text.StringBuilder();
        for (int i = 0; i < 100 && _messages.Reader.TryRead(out var line); i++)
            batch.AppendLine(line);
        if (batch.Length > 0)
        {
            log.AppendText(batch.ToString());
            int removed = log.Lines.Length - MAX_LINES - 1;
            if (removed > 0)
            {
                int first = log.GetFirstCharIndexFromLine(removed);
                log.Select(0, first);
                log.SelectedText = "";
                log.SelectionStart = log.TextLength;
                log.ScrollToCaret();
            }
        }

        if (_operation == null && _endpoint is { IsRunning: false })
            StopEndpoint(sender, args);
        RefreshState();
    }

    private void RefreshState()
    {
        bool idle = _operation == null && !_closing;
        bool can_start = idle && _endpoint == null;
        start.Enabled = can_start;
        start.BackColor = can_start ? Color.FromArgb(0, 102, 127) : SystemColors.Control;
        host.Enabled = can_start;
        port.Enabled = can_start;
        mode.Enabled = can_start;
        length.Enabled = can_start && mode.SelectedIndex == 2;
        reconnect.Enabled = can_start;
        stop.Enabled = idle && _endpoint != null;
        send.Enabled = idle && CanSend(_endpoint);
        UpdateStatus(_endpoint);
        if (!idle)
            status.Text = "正在处理…";
    }

    private void FinishOperation()
    {
        _operation = null;
        RefreshState();
        if (_closing)
            BeginInvoke(new Action(Close));
    }

    private async void RequestClose(object? sender, FormClosingEventArgs args)
    {
        if (_operation == null && _endpoint == null)
            return;
        args.Cancel = true;
        _closing = true;
        if (_operation != null)
        {
            _operation.Cancel();
            return;
        }

        refresh.Stop();
        using var cancel = new CancellationTokenSource();
        _operation = cancel;
        RefreshState();
        await ReleaseAsync();
        FinishOperation();
    }
}
