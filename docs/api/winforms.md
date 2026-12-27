# 多设备 WinForms 监视器

[十批目录](README.md) · [设备宿主方法](runtime.md#indulinkdevicehost) · [单设备 Designer 示例](../polling.md)

目标是一个窗体查看全部启用设备。由同一个宿主处理轮询、重连和缓存。UI 每 500 ms 查缓存，速度点按 Int16 读取。报警点按 Bool 读取，失效时显示“未知”。两个点独立取值，不能当作同一扫描周期的工艺快照。日志仅记录观察到的状态变化，不能代替事件存档。

## 创建和运行

在仓库根目录执行。保留模板的 Form1.resx，分别覆盖下面三个同名文件。布局仍在 Designer 文件里。准备好[设备配置和点表](../architecture.md#配置驱动运行)，检查所有启用设备。下面的 Speed、Alarm 是示例点名，没有该点时应改成实际名称，不要将 Running 当作报警点。

```powershell
dotnet new winforms -n MonitorPanel -f net8.0
dotnet add MonitorPanel/MonitorPanel.csproj reference InduLink/InduLink.csproj
# 覆盖三个文件之后运行。参数依次为配置路径、速度点名和报警点名。
dotnet run --project MonitorPanel -- ./Config/devices.json Speed Alarm
```

启动后会读取配置并连接所有启用设备，不写 PLC。所有设备共用命令行中的两个点名，点名不统一时按设备名配置映射。显示有效期为示例值 3 秒，应大于实际正常采集间隔并留出抖动余量。

## Program.cs

```csharp
using System;
using System.Windows.Forms;

namespace MonitorPanel;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Length != 3)
        {
            MessageBox.Show("请传入配置路径、速度点名、报警点名");
            return;
        }
        Application.Run(new Form1(args[0], args[1], args[2]));
    }
}
```

## Form1.Designer.cs

```csharp
namespace MonitorPanel;

partial class Form1
{
    private System.ComponentModel.IContainer components = null!;
    private System.Windows.Forms.ListView deviceList = null!;
    private System.Windows.Forms.Timer refreshTimer = null!;
    private System.Windows.Forms.Label statusLabel = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        deviceList = new System.Windows.Forms.ListView();
        refreshTimer = new System.Windows.Forms.Timer(components);
        statusLabel = new System.Windows.Forms.Label();
        SuspendLayout();
        deviceList.Dock = System.Windows.Forms.DockStyle.Fill;
        deviceList.View = System.Windows.Forms.View.Details;
        deviceList.FullRowSelect = true;
        deviceList.GridLines = true;
        deviceList.Columns.Add("设备", 170);
        deviceList.Columns.Add("通信状态", 150);
        deviceList.Columns.Add("速度", 110);
        deviceList.Columns.Add("报警", 110);
        deviceList.Columns.Add("重连次数", 110);
        refreshTimer.Interval = 500;
        statusLabel.Dock = System.Windows.Forms.DockStyle.Bottom;
        statusLabel.Height = 36;
        statusLabel.Text = "正在启动";
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        ClientSize = new System.Drawing.Size(800, 440);
        Controls.Add(deviceList);
        Controls.Add(statusLabel);
        Text = "设备监视";
        ResumeLayout(false);
    }
}
```

## Form1.cs

```csharp
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using InduLink;
using InduLink.Runtime;

namespace MonitorPanel;

public partial class Form1 : Form
{
    private readonly string _config_path;
    private readonly string _speed_name;
    private readonly string _alarm_name;
    private readonly Dictionary<string, ListViewItem> _rows = new();
    private CancellationTokenSource? _stop;
    private InduLinkDeviceHost? _host;
    private bool _is_closing;

    public Form1(string config_path, string speed_name, string alarm_name)
    {
        InitializeComponent();
        _config_path = config_path;
        _speed_name = speed_name;
        _alarm_name = alarm_name;
        Shown += StartMonitoring;
        FormClosing += RequestClose;
        refreshTimer.Tick += RefreshDevices;
    }

    private async void StartMonitoring(object? sender, EventArgs args)
    {
        using var stop = new CancellationTokenSource();
        _stop = stop;
        try
        {
            var sdk = InduLinkSdk.CreateDefault();
            await using var host = sdk.CreateDeviceHost(_config_path);
            await host.StartAsync(stop.Token);
            try
            {
                stop.Token.ThrowIfCancellationRequested();
                _host = host;
                foreach (string name in host.Devices.Keys)
                {
                    var row = new ListViewItem(new[] { name, "等待", "--", "未知", "0" });
                    _rows.Add(name, row);
                    deviceList.Items.Add(row);
                }
                refreshTimer.Start();
                statusLabel.Text = $"已启用 {_rows.Count} 台设备";
                await Task.Delay(Timeout.InfiniteTimeSpan, stop.Token);
            }
            finally
            {
                refreshTimer.Stop();
                _host = null;
                await host.StopAsync(CancellationToken.None);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            statusLabel.Text = "监视已停止";
        }
        catch (Exception error)
        {
            Trace.TraceError(error.ToString());
            statusLabel.Text = $"启动或停止失败，查看诊断输出。{error.GetType().Name}";
        }
        finally
        {
            _stop = null;
            if (_is_closing)
                BeginInvoke(new Action(Close));
        }
    }

    private void RefreshDevices(object? sender, EventArgs args)
    {
        if (_host == null)
            return;

        var max_age = TimeSpan.FromSeconds(3);
        foreach (var pair in _host.Devices)
        {
            var device = pair.Value;
            var row = _rows[pair.Key];
            var state = device.GetMonitoringSnapshot();
            string status = state.State.ToString();
            bool has_speed = device.TryGetFresh<short>(_speed_name, max_age, out short speed);
            bool has_alarm = device.TryGetFresh<bool>(_alarm_name, max_age, out bool alarm);
            string alarm_text = "未知";
            if (has_alarm)
                alarm_text = alarm ? "报警" : "正常";

            // 只记录本轮观察到的变化，避免每次刷新重复写日志。
            if (row.SubItems[1].Text != status || row.SubItems[3].Text != alarm_text)
                Trace.TraceInformation($"{DateTimeOffset.Now:O} {pair.Key} {status} {alarm_text}");

            row.SubItems[1].Text = status;
            row.SubItems[2].Text = has_speed ? speed.ToString() : "--";
            row.SubItems[3].Text = alarm_text;
            row.SubItems[4].Text = state.ReconnectAttempts.ToString();
        }
    }

    private void RequestClose(object? sender, FormClosingEventArgs args)
    {
        if (_stop == null)
            return;
        args.Cancel = true;
        if (_is_closing)
            return;

        _is_closing = true;
        refreshTimer.Stop();
        statusLabel.Text = "正在停止通信";
        _stop.Cancel();
    }
}
```

## 调试和验收

- 在 StartMonitoring 中检查 host.Devices.Keys。空表先查 enabled 和配置路径。首次启动未获得有效采样时速度应显示双横线，报警未知。
- 在 RefreshDevices 查看 has_speed、has_alarm 和 state.State。若设备在线而数据无效，查点名、实际类型、数据质量和缓存年龄。调试会暂停采集，长断点后可能过期。
- 单设备离线时，其他设备仍按各自缓存显示。重连后等待新样本。日志输出到 Trace 监听器，未配置文件监听器时不会自动落盘。
- 关闭过程中等待宿主退出，不能用 Thread.Sleep 或 Task.Wait 阻塞 UI。对于短脉冲报警和生产完成事件，另外设计 PLC 锁存或序号确认。
- 此窗体展示监视流程。需要核对 DPI、列宽、快速关闭、设备较多时的刷新耗时和实际点表兼容性。
