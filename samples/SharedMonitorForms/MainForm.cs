namespace DeviceSample;

public partial class MainForm : Form
{
    private CancellationTokenSource? _lifetime;
    private Task _work = Task.CompletedTask;
    private bool _closing;
    private bool _busy;
    private Func<CancellationToken, Task>? _send;
    private Func<CancellationToken, Task>? _alternate = null;
    private bool _lockPayload = false;
    private readonly SemaphoreSlim _displaySlots = new(500, 500);

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }

    public MainForm()
    {
        InitializeComponent();
        Configure();
        start.Click += async (_, _) => await (_work = RunAsync(OpenAsync, true));
        stop.Click += async (_, _) => await (_work = StopAsync());
        send.Click += async (_, _) => await (_work = RunAsync(_send!, false));
        alternate.Click += async (_, _) => await (_work = RunAsync(_alternate!, false));
        FormClosing += CloseWindow;
        UpdateControls();
    }

    private void UpdateControls()
    {
        bool active = _lifetime != null;
        endpoint.Enabled = address.Enabled = start.Enabled = !active && !_busy;
        payload.Enabled = !active || !_lockPayload;
        stop.Enabled = active && !_busy;
        send.Enabled = alternate.Enabled = active && !_busy;
        send.Visible = _send != null;
        alternate.Visible = _alternate != null;
    }

    private async Task RunAsync(Func<CancellationToken, Task> action, bool opening)
    {
        _busy = true;
        if (opening) _lifetime = new CancellationTokenSource();
        UpdateControls();
        var token = _lifetime!.Token;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            await action(deadline.Token);
            Log(opening ? "启动完成" : "操作完成");
        }
        catch (Exception error)
        {
            if (!token.IsCancellationRequested)
                Log(error is OperationCanceledException ? "操作超时" : error.Message);
            if (opening) await CleanupAsync();
        }
        finally
        {
            _busy = false;
            UpdateControls();
        }
    }

    private async Task StopAsync()
    {
        if (_lifetime == null) return;
        _busy = true;
        UpdateControls();
        await CleanupAsync();
        _busy = false;
        UpdateControls();
    }

    private async Task CleanupAsync()
    {
        var source = _lifetime!;
        _lifetime = null;
        source.Cancel();
        try
        {
            await ReleaseAsync();
            Log("已停止");
        }
        catch (Exception error)
        {
            Log("停止异常 " + error.Message);
        }
        finally
        {
            source.Dispose();
            target.Items.Clear();
        }
    }

    private async void CloseWindow(object? sender, FormClosingEventArgs args)
    {
        if (_closing && _lifetime == null && !_busy) return;
        args.Cancel = true;
        if (_closing) return;
        _closing = true;
        Enabled = false;
        _lifetime?.Cancel();
        await Task.Yield();
        await _work;
        await StopAsync();
        Close();
    }

    // 只允许当前连接的通知更新 UI，关闭或重新启动后丢弃旧回调。
    private Action<string> CreateReporter(Func<bool>? stillCurrent = null)
    {
        var owner = _lifetime;
        var ui = SynchronizationContext.Current!;
        return line =>
        {
            // 仅限制界面预览队列，生产消息处理不要依赖日志列表。
            if (!_displaySlots.Wait(0)) return;
            string preview = line.Length > 512 ? line[..512] + "…" : line;
            ui.Post(_ =>
            {
                _displaySlots.Release();
                if (!_closing && owner == _lifetime && owner != null && (stillCurrent == null || stillCurrent()))
                    Log(preview);
            }, null);
        };
    }

    private void Log(string line)
    {
        if (history.Items.Count >= 500) history.Items.RemoveAt(0);
        if (line.Length > 512) line = line[..512] + "…";
        history.Items.Add($"{DateTime.Now:HH:mm:ss.fff}  {line}");
        history.TopIndex = history.Items.Count - 1;
    }
}
