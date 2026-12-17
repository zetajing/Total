using InduLink.Protocols.OpcUa;
using InduLink.Runtime;

namespace DeviceSample;

public partial class MainForm
{
    private OpcUaClient? _client;
    private VariableMonitor<float>? _monitor;

    private void Configure()
    {
        Text = "InduLink · OpcUaNative";
        hint.Text = "安全终结点 URL / Float 地址 / 下方填采集间隔（毫秒）";
        endpoint.Text = "opc.tcp://localhost:4840";
        address.Text = "ns=2;s=Demo/Temperature";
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
        _client = new OpcUaClient(new OpcUaClientOptions
        {
            DeviceId = "opc01",
            EndpointUrl = endpoint.Text,
            UseSecurity = true,
            AutoAcceptUntrustedCertificates = false
        });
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
