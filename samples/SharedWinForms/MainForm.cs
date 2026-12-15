namespace ProtocolSample;

public partial class MainForm : Form
{
    private const int POLL_MS = 1000;
    private CancellationTokenSource _stop;
    private bool _is_closing;

    public MainForm()
    {
        InitializeComponent();
        ConfigureProtocol();
        Text = "InduLink · " + title_label.Text;
    }

    private async void StartReading(object sender, EventArgs args)
    {
        if (_stop != null || _is_closing) return;
        var host = host_box.Text.Trim();
        var address = address_box.Text.Trim();
        if (host.Length == 0 || (address_box.Visible && address.Length == 0))
        {
            status_label.Text = "请填写连接目标和读取参数。";
            return;
        }

        _stop = new CancellationTokenSource();
        SetRunning(true);
        result_box.Clear();
        status_label.Text = "正在连接…";
        try
        {
            await RunProtocolAsync(host, address, _stop.Token);
            status_label.Text = "读取完成，连接已释放。";
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
            status_label.Text = "已停止";
        }
        catch (Exception error)
        {
            result_box.Clear();
            status_label.Text = "操作失败。" + error.Message;
        }
        finally
        {
            FinishReading();
        }
    }

    private void SetRunning(bool is_running)
    {
        host_box.Enabled = !is_running;
        address_box.Enabled = !is_running;
        number_box.Enabled = !is_running;
        start_button.Enabled = !is_running;
        stop_button.Enabled = is_running;
    }

    private void FinishReading()
    {
        // 慢驱动可能在取消后才返回，旧读数不能当作最新结果。
        if (_stop.IsCancellationRequested)
        {
            result_box.Clear();
            status_label.Text = "已停止";
        }
        _stop.Dispose();
        _stop = null;
        SetRunning(false);
        if (_is_closing) BeginInvoke(Close);
    }

    private void ShowResult(string value)
    {
        _stop.Token.ThrowIfCancellationRequested();
        result_box.Text = value;
        status_label.Text = $"最近读取成功  {DateTime.Now:HH:mm:ss}";
    }

    private void StopReading(object sender, EventArgs args)
    {
        if (_stop == null) return;
        stop_button.Enabled = false;
        status_label.Text = "正在停止…";
        result_box.Clear();
        _stop.Cancel();
    }

    private void RequestClose(object sender, FormClosingEventArgs args)
    {
        // 让等待中的异步调用退出后再销毁控件，避免阻塞界面线程。
        if (_stop == null) return;
        args.Cancel = true;
        _is_closing = true;
        StopReading(sender, args);
    }
}
