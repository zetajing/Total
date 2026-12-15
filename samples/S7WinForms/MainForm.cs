using InduLink.Diagnostics;
using InduLink.Exceptions;
using InduLink.Protocols.S7;
using InduLink.Runtime;

namespace S7WinForms;

public partial class MainForm : Form
{
    private const int POLL_INTERVAL_MS = 1000;
    private const string NO_VALUE = "—";
    private CancellationTokenSource _stop;
    private bool _is_closing;

    public MainForm()
    {
        InitializeComponent();
        cpu_box.SelectedIndex = 0;
    }

    private async void StartReading(object sender, EventArgs args)
    {
        if (_stop != null || _is_closing) return;

        var host = host_box.Text.Trim();
        var address = address_box.Text.Trim();
        if (host.Length == 0 || address.Length == 0)
        {
            status_label.Text = "请填写 PLC 地址和 REAL 点位。";
            return;
        }

        _stop = new CancellationTokenSource();
        SetRunning(true);
        value_label.Text = NO_VALUE;
        try
        {
            await ReadUntilStoppedAsync(host, address, _stop.Token);
            status_label.Text = "已停止";
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
            status_label.Text = "已停止";
        }
        catch (Exception error)
        {
            status_label.Text = "采集失败，已停止。" + error.Message;
        }
        finally
        {
            RestoreIdleState();
        }
    }

    private void RestoreIdleState()
    {
        // 断线或停止后清空旧值，防止操作者将其当成当前读数。
        value_label.Text = NO_VALUE;
        _stop.Dispose();
        _stop = null;
        SetRunning(false);
        if (_is_closing) BeginInvoke(Close);
    }

    private async Task ReadUntilStoppedAsync(string host, string address, CancellationToken token)
    {
        await using var plc = cpu_box.SelectedIndex == 0
            ? SiemensS7Client.Create1200(host)
            : SiemensS7Client.Create1500(host);

        const int RETRY_SECONDS = 5;
        while (!token.IsCancellationRequested)
        {
            try
            {
                status_label.Text = "正在连接…";
                await plc.ConnectAsync(token);
                await ReadConnectedAsync(plc, address, token);
                return;
            }
            catch (InduLinkCommunicationException error)
            {
                token.ThrowIfCancellationRequested();
                if (!retry_box.Checked || !IsConnectionFailure(plc, error)) throw;

                value_label.Text = NO_VALUE;
                status_label.Text = $"通信中断，{RETRY_SECONDS} 秒后重连。{error.Message}";
                await Task.Delay(TimeSpan.FromSeconds(RETRY_SECONDS), token);
            }
        }
    }

    private static bool IsConnectionFailure(SiemensS7Client plc, Exception error)
    {
        if (error is InduLinkConnectionException or InduLinkTimeoutException) return true;

        // 快捷读取会把坏质量转成协议异常，使用本次操作分类区分断线和配置错误。
        var category = plc.GetDiagnosticSnapshot().LastFailureCategory;
        return category is InduLinkFailureCategory.Connection or InduLinkFailureCategory.Timeout;
    }

    private async Task ReadConnectedAsync(
        SiemensS7Client plc, string address, CancellationToken token)
    {
        status_label.Text = "已连接，等待读取…";

        // 前一次读取结束后再计时，避免慢设备积压请求。
        while (!token.IsCancellationRequested)
        {
            float value = await plc.ReadFloatAsync(address, token);
            token.ThrowIfCancellationRequested();
            value_label.Text = value.ToString("G9");
            status_label.Text = $"最近读取成功  {DateTime.Now:HH:mm:ss}";
            await Task.Delay(POLL_INTERVAL_MS, token);
        }
    }

    private void SetRunning(bool is_running)
    {
        retry_box.Enabled = !is_running;
        cpu_box.Enabled = !is_running;
        host_box.Enabled = !is_running;
        address_box.Enabled = !is_running;
        start_button.Enabled = !is_running;
        stop_button.Enabled = is_running;
    }

    private void StopReading(object sender, EventArgs args)
    {
        if (_stop == null) return;
        stop_button.Enabled = false;
        status_label.Text = "正在停止…";
        value_label.Text = NO_VALUE;
        _stop.Cancel();
    }

    private void RequestClose(object sender, FormClosingEventArgs args)
    {
        // 窗体要等采集和释放完成后再关闭，避免异步回调访问已销毁的控件。
        if (_stop == null) return;
        args.Cancel = true;
        _is_closing = true;
        StopReading(sender, args);
    }
}
