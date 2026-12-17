using InduLink.Diagnostics;
using InduLink.Protocols.S7;
using InduLink.Runtime;

namespace DeviceSample;

public partial class MainForm
{
    private readonly SiemensS7Client?[] _clients = new SiemensS7Client?[2];
    private readonly VariableMonitor<float>?[] _monitors = new VariableMonitor<float>?[2];

    private void Configure()
    {
        Text = "InduLink · 双 S7-1500 监控";
        hint.Text = "左、右分别输入两台设备 IP，下方填共享 REAL 地址。可单独停止或恢复选中设备。";
        endpoint.Text = "127.0.0.1";
        address.Text = "127.0.0.2";
        _lockPayload = true;
        payload.Text = "DB1.DBD0";
        send.Text = "单机启停";
        alternate.Text = "全部诊断";
        _send = ToggleAsync;
        _alternate = InspectAsync;
    }

    private async Task OpenAsync(CancellationToken token)
    {
        target.Items.AddRange(new object[] { "PLC-1", "PLC-2" });
        target.SelectedIndex = 0;
        await Task.WhenAll(StartDeviceAsync(0, token), StartDeviceAsync(1, token));
        if (_monitors.All(item => item == null)) throw new InvalidOperationException("两台设备均未启动");
    }

    private async Task StartDeviceAsync(int index, CancellationToken token)
    {
        string id = $"PLC-{index + 1}";
        string host = index == 0 ? endpoint.Text : address.Text;
        try
        {
            var client = SiemensS7Client.Create1500(host, id);
            _clients[index] = client;
            var report = CreateReporter(() => _clients[index] == client);
            await client.ConnectAsync(token);
            var monitor = await client.MonitorFloatAsync(payload.Text, 200, token);
            _monitors[index] = monitor;
            monitor.SampleReceived += (_, args) =>
            {
                foreach (var sample in args.Values)
                    report($"{id}  {sample.Quality}  {sample.Value}  {sample.ErrorMessage}");
            };
        }
        catch (Exception error)
        {
            await StopDeviceAsync(index);
            if (token.IsCancellationRequested) throw;
            Log($"{id} 启动失败 {error.Message}");
        }
    }

    private Task ToggleAsync(CancellationToken token)
    {
        int index = target.SelectedIndex;
        return _clients[index] == null ? StartDeviceAsync(index, token) : StopDeviceAsync(index);
    }

    private Task InspectAsync(CancellationToken token)
    {
        foreach (var client in _clients)
        {
            if (client == null) continue;
            var status = client.GetDeviceStatus();
            Log($"{status.DeviceId}  {status.Health.Status}  失败 {status.Counters.FailedOperations}");
        }
        return Task.CompletedTask;
    }

    private async Task StopDeviceAsync(int index)
    {
        await using var client = _clients[index];
        _clients[index] = null;
        await using var monitor = _monitors[index];
        _monitors[index] = null;
        Log($"PLC-{index + 1} 停止监控");
    }

    private Task ReleaseAsync() => Task.WhenAll(StopDeviceAsync(0), StopDeviceAsync(1));
}
