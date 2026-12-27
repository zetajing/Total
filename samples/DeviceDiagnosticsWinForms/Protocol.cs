using InduLink.Protocols.S7;
using InduLink.Runtime;
using InduLink.Diagnostics;
namespace DeviceSample;

public partial class MainForm
{
    private SiemensS7Client? _client;
    private VariableMonitor<float>? _monitor;

    private void Configure()
    {
        Text = "InduLink · DeviceDiagnostics";
        hint.Text = "S7-1500 IP / Float 地址 / 下方填采集间隔（毫秒）";
        endpoint.Text = "127.0.0.1";
        address.Text = "DB1.DBD0";
        _lockPayload = true;
        payload.Text = "200";
        target.Visible = false;
        send.Text = "查看诊断";
        _send = InspectAsync;
    }

    private async Task OpenAsync(CancellationToken token)
    {
        var report = CreateReporter();
        int interval_ms = int.Parse(payload.Text);
        _client = SiemensS7Client.Create1500(endpoint.Text, "plc01");
        await _client.ConnectAsync(token);
        _monitor = await _client.MonitorFloatAsync(address.Text, interval_ms, token);
        _monitor.SampleReceived += (_, args) =>
        {
            foreach (var sample in args.Values)
                report($"{sample.Address}  {sample.Quality}  {sample.Value}  {sample.ErrorMessage}");
        };
        _monitor.ValueChanged += (_, change) => report($"变化 {change.OldValue} → {change.NewValue}");
        await InspectAsync(token);
    }

    private Task InspectAsync(CancellationToken token)
    {
        var state = _client!.GetDeviceStatus();
        var counters = state.Counters;
        Log($"{state.DeviceId}  连接 {state.IsConnected}  状态 {state.Health.Status}  最近成功 UTC {state.Health.LastSuccessUtc:O}");
        Log($"成功 {counters.SuccessfulOperations}  失败 {counters.FailedOperations}  超时 {counters.TimeoutCount}  " +
            $"连续失败 {state.Health.ConsecutiveFailures}  最近耗时 {counters.LastOperationElapsedMilliseconds} ms  {counters.LastFailureCategory}");
        return Task.CompletedTask;
    }

    private async Task ReleaseAsync()
    {
        await using var client = _client;
        _client = null;
        await using var monitor = _monitor;
        _monitor = null;
    }
}
