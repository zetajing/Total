using InduLink.Protocols.Ads;
using InduLink.Runtime;

namespace DeviceSample;

public partial class MainForm
{
    private AdsClient? _client;
    private VariableMonitor<int>? _monitor;

    private void Configure()
    {
        Text = "InduLink · AdsNative";
        hint.Text = "AMS Net ID（端口 851） / Int32 地址 / 下方填采集间隔（毫秒）";
        endpoint.Text = "127.0.0.1.1.1";
        address.Text = "MAIN.nCount";
        _lockPayload = true;
        payload.Text = "200";
        target.Visible = false;
        send.Text = "查看缓存";
        _send = InspectAsync;
    }

    private async Task OpenAsync(CancellationToken token)
    {
        var report = CreateReporter();
        int interval_ms = int.Parse(payload.Text);
        _client = AdsClient.Create(endpoint.Text, 851);
        await _client.ConnectAsync(token);
        _monitor = await _client.MonitorInt32Async(address.Text, interval_ms, token);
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
        var value = _monitor!.Value;
        Log(value.HasValue ? $"有效缓存 {value}" : "暂无有效缓存");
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
