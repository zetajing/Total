# InduLink 只读采集手册 · S7-1200 / 1500

| 想做什么 | 复制哪些内容 |
| --- | --- |
| 检查连接、一次读取多个点 | 第 1 节建项目，第 2 节整段覆盖 Program.cs |
| 每 200 ms 读取、判断过期、定时停止 | 第 3 节保存为 PlcMonitor.cs，第 4 节覆盖 Program.cs |
| 在 WinForms 界面显示 | 第 3 节保存为 PlcMonitor.cs，再按第 5 节设置窗体 |
| 查方法、加点位、排查异常 | 第 2、6、7 节 |

示例基于当前仓库 .NET 8 源码，仅读取。用例中的 IP、DB、周期和过期时间都是示例值。先对照[设备设置](protocol-console.md#siemens-s7)核对现场点表、访问权限和偏移。运行示例会连接指定设备。需要模拟环境时见[协议模拟器](protocol-simulators.md)。

## 1. 准备项目

从 1.2.0 起，轮询按单调时钟调度，系统时间回拨不会延长采集间隔。事件的 `Timestamp` 仍使用 UTC 时间，校时后可能早于前一条记录。测试时可通过 `new PollingScheduler(logger, timeProvider)` 注入时钟，等待和唤醒仍使用真实时间。

在仓库根目录打开 PowerShell。选择一种项目，使用空目录。已有项目只需添加 S7 项目引用。项目引用会带入 Core 和 Abstractions。

```powershell
dotnet new console -n S7Reader -f net8.0
dotnet add ./S7Reader/S7Reader.csproj reference ./InduLink.Protocols.S7/InduLink.Protocols.S7.csproj
```

WinForms 用户用下面这组命令，保留模板的 Program.cs、Form1.Designer.cs 和 Form1.resx。

```powershell
dotnet new winforms -n S7Panel -f net8.0
dotnet add ./S7Panel/S7Panel.csproj reference ./InduLink.Protocols.S7/InduLink.Protocols.S7.csproj
```

| 示例点名 | 示例地址 | PLC 类型 | C# 类型 |
| --- | --- | --- | --- |
| 运行中 | DB1.DBX0.0 | BOOL | bool |
| 数量 | DB1.DBW2 | INT | short |
| 温度 | DB1.DBD8 | REAL | float |

地址宽度不能确定业务类型。例如 DBD 也可能存 DINT。数量若为 UINT，应改用 UInt16。S7-1500 将创建方法改成 `Create1500`。两个快捷方法都按 Rack 0、Slot 1 连接，其他配置见[协议参考](protocols.md)。

## 2. 单次读取与按名称取值

覆盖 S7Reader/Program.cs。运行 `dotnet run --project ./S7Reader -- 192.168.1.20`，把最后一个参数换成目标地址。成功后打印每个点的质量和可用值，随后释放连接。

```csharp
using System;
using System.Threading;
using InduLink.Abstractions;
using InduLink.Protocols.S7;
using InduLink.Runtime;

if (args.Length != 1)
{
    Console.Error.WriteLine("请传入 PLC 地址");
    return 1;
}

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
try
{
    await using var plc = SiemensS7Client.Create1200(args[0]);
    await plc.ConnectAsync(deadline.Token);

    var points = plc.CreateReadGroup();
    points.AddBool("运行中", "DB1.DBX0.0");
    points.AddInt16("数量", "DB1.DBW2");
    points.AddFloat("温度", "DB1.DBD8");

    var result = await points.ReadAsync(deadline.Token);
    foreach (var item in result.Values)
    {
        Console.WriteLine($"{item.Address} {item.Quality} {item.ErrorMessage}");
    }

    // 分别处理，避免一个坏点遮住其他正常点。
    bool has_state = result.TryGetBool("运行中", out bool is_running);
    bool has_count = result.TryGetInt16("数量", out short count);
    bool has_temperature = result.TryGetFloat("温度", out float temperature);

    Console.WriteLine(has_state ? $"运行中 = {is_running}" : "运行状态未知");
    Console.WriteLine(has_count ? $"数量 = {count}" : "数量不可用");
    Console.WriteLine(has_temperature ? $"温度 = {temperature:F2}" : "温度不可用");
    return has_state && has_count && has_temperature ? 0 : 2;
}
catch (OperationCanceledException) when (deadline.IsCancellationRequested)
{
    Console.Error.WriteLine("连接和读取超过示例等待预算");
    return 3;
}
catch (Exception error)
{
    Console.Error.WriteLine(error);
    return 4;
}
```

### 方法速查

- `Create1200(host, device_id)` 创建客户端，第二个参数可省略。创建后仍要等待 `ConnectAsync(token)`。同一台设备的多个页面尽量共用一个客户端。
- `plc.CreateReadGroup()` 创建本地读取组。添加点位不会访问 PLC。名称忽略大小写，重复添加会报错。建议在初始化时建组一次。
- `await points.ReadAsync(token)` 返回本轮 `InduLinkTagReadResult`。每调一次都会发起读取，空组会抛异常。读取途中新增的点从下一批生效。
- `result.GetFloat("温度")` 适合缺失就要中止的必需值。名称不存在、质量不合格或无法转换时会抛异常。其他 Get 方法用法相同。
- `result.TryGetFloat("温度", out float value)` 适合允许局部失败的页面。只在返回 true 时使用 value。不要将失败时的默认值当成设备反馈。
- `result.Values` 按点查看 Address、DataType、Value、Quality、Timestamp、ErrorMessage。一次批量调用可能分成多条报文，无法保证来自 PLC 同一扫描周期。

下表中的添加方法前两个参数依次为名称、地址。取值方法传名称，TryGet 还需传对应类型的 out 参数。类型能否使用取决于协议与设备。

| 添加方法 | 返回类型 | 必需值 | 允许失败 |
| --- | --- | --- | --- |
| AddBool | bool | GetBool | TryGetBool |
| AddByte | byte | GetByte | TryGetByte |
| AddInt16 | short | GetInt16 | TryGetInt16 |
| AddUInt16 | ushort | GetUInt16 | TryGetUInt16 |
| AddInt32 | int | GetInt32 | TryGetInt32 |
| AddUInt32 | uint | GetUInt32 | TryGetUInt32 |
| AddInt64 | long | GetInt64 | TryGetInt64 |
| AddUInt64 | ulong | GetUInt64 | TryGetUInt64 |
| AddFloat | float | GetFloat | TryGetFloat |
| AddDouble | double | GetDouble | TryGetDouble |
| AddString，另传 length | string | GetString | TryGetString |
| AddS7String，另传 capacity | string | GetString | TryGetString |
| AddBytes，另传 length | byte[] | GetBytes | TryGetBytes |

固定长度字符串和原始字节要传第三个参数 `ushort length`，按协议核对长度单位。S7 的 STRING[20] 用 `points.AddS7String("批号", "DB1.DBB20", 20)`，容量不加两个头字节，点表需预留完整存储区。其他类型可用 `points.Add(Tag.Int32("DB1.DBD12", "累计数"))`，注意 Tag 工厂的地址在名称前面。对应源码见 [ReadGroup](../InduLink.Core/ReadGroup.cs) 和 [Tag](../InduLink.Core/InduLinkTags.cs)。

## 3. 周期采集共用文件 PlcMonitor.cs

把下面文件放在所选项目的 csproj 旁边。这里的 PlcMonitor 和 PlcSample 是示例代码。SDK 已有的入口是 `SubscribeAsync` 和 `UnsubscribeAsync`，当前 ReadGroup 没有 StartAsync。无需额外创建定时读取任务。

本例只订阅运行状态和温度，两点均为必需值。任一点失败就让整轮失效。每次启动都创建新实例，停止后不复用旧缓存。

```csharp
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Protocols.S7;
using InduLink.Runtime;

internal sealed record PlcSample(long ReceivedAt, bool IsRunning, float Temperature, string? Error);

internal sealed class PlcMonitor
{
    private static readonly TimeSpan INTERVAL = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan EXPIRATION = TimeSpan.FromSeconds(1);
    private PlcSample? _latest;

    public async Task RunAsync(string host, CancellationToken token)
    {
        await using var plc = SiemensS7Client.Create1200(host);
        await plc.ConnectAsync(token).ConfigureAwait(false);

        var items = new[]
        {
            new ReadRequest(plc.DeviceId, "DB1.DBX0.0", DataType.Bool),
            new ReadRequest(plc.DeviceId, "DB1.DBD8", DataType.Float)
        };

        // 即使值不变也需要回调，才能判断最后一轮数据是否过期。
        var request = new SubscriptionRequest(
            "main.display", plc.DeviceId, items, INTERVAL, reportOnChangeOnly: false);

        string id = await plc.SubscribeAsync(request, PublishSample, token).ConfigureAwait(false);
        try
        {
            // 只等待调用方停止，实际采集由 SDK 调度。
            await Task.Delay(Timeout.InfiniteTimeSpan, token).ConfigureAwait(false);
        }
        finally
        {
            // 停止令牌通常已取消，清理时不能再次使用它。
            await plc.UnsubscribeAsync(id, CancellationToken.None).ConfigureAwait(false);
        }
    }

    private void PublishSample(object? sender, SubscriptionEvent sample)
    {
        long received_at = Stopwatch.GetTimestamp();
        foreach (var item in sample.Values)
        {
            if (item.Quality != QualityStatus.Good)
            {
                string error = $"{item.Address} {item.Quality} {item.ErrorMessage}";
                Volatile.Write(ref _latest, new PlcSample(received_at, false, 0, error));
                return;
            }
        }

        // 顺序与 items 一致。坏点中的占位值不会交给界面显示。
        if (sample.Values.Count != 2 || sample.Values[0].Value is not bool is_running ||
            sample.Values[1].Value is not float temperature)
        {
            Volatile.Write(ref _latest, new PlcSample(received_at, false, 0, "点数或类型不符"));
            return;
        }

        Volatile.Write(ref _latest, new PlcSample(received_at, is_running, temperature, null));
    }

    public string GetDisplayText()
    {
        // 一次刷新只取一次引用，保证两个显示值来自同一轮回调。
        var sample = Volatile.Read(ref _latest);
        if (sample == null)
            return "等待首次数据";

        var age = Stopwatch.GetElapsedTime(sample.ReceivedAt);
        if (age > EXPIRATION)
            return "数据已过期";

        if (sample.Error != null)
            return sample.Error;

        string state = sample.IsRunning ? "运行中" : "已停止";
        return $"{state}  温度 {sample.Temperature:F2}  缓存年龄 {age.TotalMilliseconds:F0} ms";
    }
}
```

缓存年龄从进入回调开始计时，包含等待显示的时间，不包含此前的排队和通信耗时。它不能代表 PLC 采样年龄。需要更严格的新鲜度时，应同时检查设备时间或采样序号。这个示例不自动重连，收到坏质量时显示错误，长时间没有回调时显示过期。

## 4. 控制台连续显示 30 秒

保留第 3 节文件，替换第 2 节的 Program.cs。运行命令不变。30 秒包含连接时间，取消后等待退订和释放。这里的 500 ms 仅决定打印频率，后台采集仍为 200 ms。

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;

if (args.Length != 1)
{
    Console.Error.WriteLine("请传入 PLC 地址");
    return 1;
}

using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(30));
var monitor = new PlcMonitor();
Task worker = monitor.RunAsync(args[0], stop.Token);
try
{
    while (!worker.IsCompleted)
    {
        await Task.WhenAny(worker, Task.Delay(500));
        if (!worker.IsCompleted)
            Console.WriteLine(monitor.GetDisplayText());
    }

    await worker;
    return 0;
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    Console.WriteLine("演示时间结束，已退出采集");
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine(error);
    return 2;
}
```

若希望同时观察快慢两组，在同一客户端上分别创建两个 SubscriptionRequest，例如运行状态 200 ms、数量 1 秒。使用不同的订阅键、各自的回调和缓存，分别保存返回 ID。第一组成功后就要进入 try/finally，确保第二组注册失败也能清理第一组。慢组的过期阈值要留出通信和调度余量。

## 5. WinForms 启动、停止和关闭

用第 1 节的 S7Panel 项目。先在设计器中添加以下控件，设置 Name。事件在构造函数里绑定，避免再双击控件生成重复事件。

| 类型 | Name | 设计器建议 |
| --- | --- | --- |
| TextBox | txtHost | 输入目标 IP，初始留空 |
| Button | btnStart | Text 设置为开始 |
| Button | btnStop | Text 设置为停止 |
| Label | lblState | AutoSize 设为 false，留出多行错误显示空间 |
| System.Windows.Forms.Timer | refreshTimer | Enabled 设为 false |

将第 3 节文件放入 S7Panel，下面代码覆盖 Form1.cs。若使用自己的项目，请同步调整命名空间和窗体名。运行 `dotnet run --project ./S7Panel`，输入地址后点开始。每次停止清理完成后才允许再次启动。

```csharp
using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

namespace S7Panel;

public partial class Form1 : Form
{
    private CancellationTokenSource? _stop;
    private PlcMonitor? _monitor;
    private bool _is_closing;

    public Form1()
    {
        InitializeComponent();
        btnStop.Enabled = false;
        lblState.Text = "未启动";
        refreshTimer.Interval = 250;
        btnStart.Click += StartReading;
        btnStop.Click += StopReading;
        refreshTimer.Tick += RefreshDisplay;
        FormClosing += RequestClose;
    }

    private async void StartReading(object? sender, EventArgs args)
    {
        string host = txtHost.Text.Trim();
        if (_stop != null || _is_closing || host.Length == 0)
            return;

        using var stop = new CancellationTokenSource();
        _stop = stop;
        _monitor = new PlcMonitor();
        txtHost.Enabled = false;
        btnStart.Enabled = false;
        btnStop.Enabled = true;
        refreshTimer.Start();
        try
        {
            await _monitor.RunAsync(host, stop.Token);
            lblState.Text = "采集已结束";
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            lblState.Text = "采集已停止";
        }
        catch (Exception error)
        {
            Trace.TraceError(error.ToString());
            lblState.Text = error.Message;
        }
        finally
        {
            refreshTimer.Stop();
            _monitor = null;
            _stop = null;
            btnStop.Enabled = false;
            btnStart.Enabled = true;
            txtHost.Enabled = true;
            if (_is_closing)
                BeginInvoke(new Action(Close));
        }
    }

    private void RefreshDisplay(object? sender, EventArgs args)
    {
        if (_monitor != null)
            lblState.Text = _monitor.GetDisplayText();
    }

    private void StopReading(object? sender, EventArgs args)
    {
        refreshTimer.Stop();
        btnStop.Enabled = false;
        lblState.Text = "正在停止";
        _stop?.Cancel();
    }

    private void RequestClose(object? sender, FormClosingEventArgs args)
    {
        if (_stop == null)
            return;

        // 先保留窗体消息循环，让异步清理结束后再关闭。
        args.Cancel = true;
        _is_closing = true;
        StopReading(sender, args);
    }
}
```

需要现成 Designer 布局和可选重连时，可打开 [S7WinForms](../samples/S7WinForms/MainForm.cs)。该示例读取完成后再等待一秒，与本页固定节拍示例的时间行为不同。

## 6. 周期订阅参数和执行顺序

| 方法或参数 | 用法与边界 |
| --- | --- |
| `new ReadRequest(deviceId, address, dataType, length, timeout)` | 前三项必填。length 为 ushort，默认 1。timeout 可省略，单项超时与采集周期各自独立。 |
| `plc.GetCapabilities()` | 查看 SupportsSubscriptions 和 RecommendedMinPollingInterval。通用轮询调度器会拒绝低于该下限的请求。 |
| `subscriptionKey` | 同一调度器内唯一，忽略大小写。建议用设备名加用途。 |
| `deviceId` | 用 plc.DeviceId，订阅与点位都指向同一客户端。 |
| `items` | 非空读取列表，注册后不要修改。回调按列表顺序取值。 |
| `interval` | 正的 TimeSpan。200 ms 是本例的目标间隔，实际受设备和调度影响。 |
| `reportOnChangeOnly` | false 每轮报告，适合判断数据是否持续刷新。true 仅报告变化，不能通过回调静默时间判断掉线。 |
| `await plc.SubscribeAsync(request, handler, token)` | 返回订阅 ID。注册完成时首轮可能尚未返回。这个 token 用于注册，注册后应显式退订。 |
| `handler(sender, sample)` | 通用轮询在工作循环内同步调用。只做检查和发布，避免阻塞、操作控件或异步写库。 |
| `sample.Values` | 每项先看 Quality 再看 Value。Bad 时检查 Address、ErrorMessage。 |
| `sample.Timestamp` | 当前通用轮询使用读取前取得的调度时间。不要当成 PLC 采样时间或读取完成时间。 |
| `await plc.UnsubscribeAsync(id, token)` | 传注册返回的 ID。退订与底层 I/O 完全退出有区别。每次运行使用独立缓存，防止旧回调污染新会话。 |
| `await using var plc` | 本例拥有客户端，退出时异步释放。若客户端由宿主管理，页面仅退订自己的 ID，由宿主释放连接。 |

S7 通用轮询注册后首轮立即到期，同设备到期请求可合并。假设计划为 0、200、400、600 ms，首轮耗时 450 ms，下一轮可能在约 450 ms 开始。若它很快完成，随后仍可对齐 600 ms。不会为每个错过的时刻排一条任务。协议若实现原生订阅，回调策略应以相应协议为准。

## 7. 调试和验证

| 现象 | 第一个检查位置 |
| --- | --- |
| 只有一个点异常 | 第 2 节 foreach 中看地址、质量和错误，再核对类型、长度和偏移 |
| 订阅启动就失败 | 检查重复键、设备 ID、空点表和协议最小周期 |
| 值不变化就显示过期 | 检查 reportOnChangeOnly，同时确认回调内没有耗时业务 |
| 温度显示为零或运行状态为 false | 先检查 TryGet 返回值和质量，再判断业务含义 |
| 有回调但界面不更新 | 在 PublishSample 和 RefreshDisplay 分别打断点，检查 Timer 和 UI 线程 |
| 停止较慢 | 检查连接超时、在途读取和回调耗时。取消请求不能保证驱动立即退出 |
| 看不到短脉冲 | 最新值会覆盖历史值。需要逐条处理的事件应使用设备侧锁存、序号或握手 |

离线检查可在仓库根目录运行以下命令。

```powershell
dotnet test InduLink.Tests/InduLink.Tests.csproj -c Release --filter "FullyQualifiedName~NamedTagReadTests|FullyQualifiedName~PollingAndTimeoutStabilityTests"
```

这组测试覆盖命名读取、坏点处理、重复请求合并、退订与迟到结果等路径。它不能验证现场地址、网络时延、200 ms 精度或窗体实际显示。调试时长时间停在断点也会造成过期。

源码入口：[订阅分派](../InduLink.Core/Internal/InduLinkClientBase.cs) · [注册校验](../InduLink.Core/Polling/PollingScheduler.cs) · [轮询与回调](../InduLink.Core/Polling/PollingScheduler.DeviceWorker.cs) · [节拍推进](../InduLink.Core/Polling/PollingScheduler.SubscriptionRegistry.cs)。
