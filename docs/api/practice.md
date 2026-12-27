# 十批实战 · 可直接替换的 Program.cs

[八批通信示例与中文手册](device-guide/README.md) · [TCP Server 与 Client 持续收发、重连及双窗体联调](tcp-messages.md)

[回到方法索引](README.md) · [按症状查错](troubleshooting.md) · [原有完整控制台程序](../protocol-console.md)

每个 C# 代码块都是独立入口。按小节标出的引用模块在仓库根目录执行下面的命令。将代码块完整覆盖新项目的 Program.cs。更换示例时重新选择模块并换一个目录名，避免保留无关依赖。

```powershell
$name = 'Example01'
$module = 'InduLink.Core'
dotnet new console -n $name -f net8.0
dotnet add "./$name/$name.csproj" reference "./$module/$module.csproj"
# 覆盖 Program.cs 后
dotnet build "./$name/$name.csproj" -c Release
dotnet run --project "./$name"
```

有参数的示例在命令末尾加 `--` 再按顺序传值。所有地址和点位只说明格式。在线示例先核对目标，生产环境不要用未知地址试写。示例未捕获的异常由控制台输出堆栈并终止，移入窗体时按[第七批](#07-界面与宿主)管理取消和异常。

## 01 通用读写

引用 `InduLink.Core`。离线构造同一轮的两个结果，第二项模拟故障。预期输出“数量 0”和“温度不可用”。这说明有效的零与读取失败必须分开处理。要改成实机读取，只需从[单点和批量读取](../sdk-recipes.md#单点和批量读取)取得 result，再复用下方判断。

<!-- example: QualityDemo InduLink.Core -->
```csharp
using System;
using InduLink.Abstractions;
using InduLink.Runtime;

InduLinkTag[] tags =
{
    Tag.Int16("DB1.DBW2", "数量"),
    Tag.Float("DB1.DBD8", "温度")
};
var now = DateTimeOffset.UtcNow;
DataValue[] values =
{
    new DataValue("DB1.DBW2", DataType.Int16, (short)0, null, QualityStatus.Good, now, null),
    new DataValue("DB1.DBD8", DataType.Float, null, null, QualityStatus.Bad, now, "离线示例")
};
var result = new InduLinkTagReadResult(tags, values);
if (result.TryGetInt16("数量", out short count))
    Console.WriteLine($"数量 {count}");
if (!result.TryGetFloat("温度", out float temperature))
    Console.WriteLine("温度不可用");
else
    Console.WriteLine($"温度 {temperature:F2}");
```

**如何选写方法**　一个具体点用 WriteAsync。独立点允许拆包时可用 WriteManyAsync。需要逐项知道是否执行时，用 [WriteWithResultsAsync](core.md#writesequence)。该方法先校验列表，再按顺序写，遇到首个未成功项停止。每项单独取得设备锁，不保证整个列表连续独占。完整程序见[写入与回读](../sdk-recipes.md#写入与核对)。

| WriteStatus | 调用方处理 |
| --- | --- |
| Succeeded | 本项写调用完成。需要动作确认时另读设备应答 |
| NotExecuted | 排队超时或前项未成功导致跳过，先查前一项 |
| Failed | 检查地址、数据类型和转换范围 |
| Cancelled | 准备执行该项前已取消，停止本次流程 |
| Unknown | 可能已发出，先核实设备端业务号，禁止盲目重发 |

## 02 西门子 S7

引用 `InduLink.Protocols.S7`。不传参仅解析地址，无网络请求。传参示例 `-- 192.168.1.20 DB1.DBB20 20` 会按 S7-1200 读取一个 STRING[20]。1500 换成 Create1500。Rack 或 Slot 不同用 [Create](protocols-s7.md#siemenss7client)。

<!-- example: S7StringDemo InduLink.Protocols.S7 -->
```csharp
using System;
using System.Threading;
using InduLink.Protocols.S7;

var parser = new S7AddressParser();
if (args.Length == 0)
{
    foreach (string text in new[] { "DB1.DBX0.3", "DB1.DBW2", "DB1.DBD8", "DB1.DBB20" })
    {
        var address = parser.ParseTyped(text);
        Console.WriteLine($"{text} DB={address.DbNumber} 字节={address.ByteOffset} 位={address.BitOffset}");
    }
    return 0;
}

if (args.Length != 3 || !int.TryParse(args[2], out int capacity))
    return 1;

using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(8));
await using var plc = SiemensS7Client.Create1200(args[0]);
await plc.ConnectAsync(budget.Token);
string value = await plc.ReadDbStringAsync(args[1], capacity, budget.Token);
Console.WriteLine($"读取到 {value.Length} 个字符");
return 0;
```

STRING[20] 的头部从字节 20 开始时，头占 20、21，字符区为 22 至 41，下一字段最早从 42 开始。reservedLength 传 20。固定长度字符区用 ReadStringAsync。DBX0.3 表示字节 0 的位 3，DBW2 占 2 个字节，DBD8 占 4 个字节。先确认 DBD8 是 REAL、DINT 还是 DWORD。

**读取整个类**　ReadDbClassAsync<T> 的无工厂重载需要可公开无参创建的类。需要先分配数组则传 Func<T>，已有对象则传 instance 并检查字节数。核对字段顺序、对齐、头部和字符串声明。不要仅凭单个字段读对就写回整块。连续读取和多点批量见 [S7 完整示例](../protocol-console.md#siemens-s7)。

## 03 Modbus TCP 与 RTU

引用 `InduLink.Protocols.Modbus`。以下程序不访问串口，按通用映射解析 HR0，并验证一条模拟 RTU 读请求的 CRC。预期原帧 true、修改后 false。TCP 客户端不应自行添加 RTU 的 CRC。

<!-- example: RtuCheck InduLink.Protocols.Modbus -->
```csharp
using System;
using InduLink.Protocols.Modbus;

var parser = new ModbusAddressParser(ModbusDeviceProfiles.Generic);
var address = parser.ParseTyped("HR0");
Console.WriteLine($"{address.Area} 偏移 {address.ZeroBasedAddress}");

byte[] body = ModbusRtuFrameCodec.ParseHex("01 03 00 00 00 02");
byte[] frame = ModbusRtuFrameCodec.AppendCrc(body);
Console.WriteLine(BitConverter.ToString(frame));
bool valid = ModbusRtuFrameCodec.HasValidCrc(frame);
frame[5] ^= 1;
bool corrupted = ModbusRtuFrameCodec.HasValidCrc(frame);
Console.WriteLine($"原帧 {valid}，修改后 {corrupted}");
return valid && !corrupted ? 0 : 1;
```

| 访问范围 | 常用功能码（十六进制） | 先确认 |
| --- | --- | --- |
| 线圈 | 01 读，05 / 0F 写 | 位序、是否允许写 |
| 离散输入 | 02 读 | 只读输入与线圈的区别 |
| 保持寄存器 | 03 读，06 / 10 写 | 符号、比例、字序 |
| 输入寄存器 | 04 读 | 设备映射与起始偏移 |

本仓库 ModbusTcpClientOptions 的默认 DeviceProfile 是 InovanceEasyPlc。使用 HR0 时显式选 Generic，不能把设备手册中的 40001 原样当成零基偏移。示例帧中 01 为站号，03 为功能码，0000 为偏移，0002 为数量。两个寄存器拼一个 REAL 时，用设备能确认的已知值核对字序，避免同时在配置和业务代码交换。仅在明确配置了相同站号、波特率、数据位、校验和停止位后使用 [RTU](../protocol-console.md#modbus-rtu)；网口用 [TCP](../protocol-console.md#modbus-tcp)。

## 04 三菱 MC

引用 `InduLink.Protocols.Mc`。只运行地址解析。预期 D10 的 Index 为 10，而 X10 和 W10 为 16。调试时看 DeviceType、Index 和 IsBitDevice。

<!-- example: McAddressDemo InduLink.Protocols.Mc -->
```csharp
using System;
using InduLink.Protocols.Mc;

var parser = new McAddressParser();
foreach (string text in new[] { "D10", "M10", "X10", "Y10", "W10", "ZR10" })
{
    var point = parser.ParseTyped(text);
    Console.WriteLine($"{text} 区域={point.DeviceType} 索引={point.Index} 位设备={point.IsBitDevice}");
}
```

| 本仓库地址目录 | 十进制编号 | 十六进制编号 |
| --- | --- | --- |
| 位设备 | M、L、SS | X、Y |
| 字设备 | D、R、SD、Z、TN、SN、CN | W、ZR |

这是[当前 MC 实现](../../InduLink.Protocols.Mc/Mc/MitsubishiMcClient.cs)的解析约定。不同 PLC 工程的显示进制可能不同。读取 32 位数前检查两个相邻字是否属于同一变量。输入输出映射由设备工程决定，不要用输出点验证写入。连接和批量读取见 [MC 完整程序](../protocol-console.md#mitsubishi-mc-3e)。

## 05 倍福 ADS

引用 `InduLink.Protocols.Ads`。不传参仅处理示例符号。要读取 DINT 数组，按顺序传入目标 AMS Net ID、ADS 端口、符号名、元素个数。端口必须指向正确的 PLC 实例。长度是元素个数，不能把字节数当成元素数。

<!-- example: AdsArrayDemo InduLink.Protocols.Ads -->
```csharp
using System;
using System.Threading;
using InduLink.Protocols.Ads;

if (args.Length == 0)
{
    var parser = new AdsAddressParser();
    Console.WriteLine(parser.ParseTyped("MAIN.aCounts").Normalized);
    return 0;
}

if (args.Length != 4 || !int.TryParse(args[1], out int port) || port < 1 || port > 65535 ||
    !int.TryParse(args[3], out int length) || length < 1 || length > 4096)
    return 1;

using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(12));
await using var plc = AdsClient.Create(args[0], port);
await plc.ConnectAsync(budget.Token);
var state = await plc.ReadDeviceStateAsync(budget.Token);
Console.WriteLine($"ADS={state.AdsState} 设备状态={state.DeviceState}");
int[] counts = await plc.ReadArrayAsync<int>(args[2], length, budget.Token);
Console.WriteLine($"收到 {counts.Length} 个 DINT");
return counts.Length == length ? 0 : 2;
```

4096 是本示例的输入保护上限，设备限制以实际符号和传输能力为准。ReadAnyAsync<T> 读单个类型，ReadArrayAsync<T> 可显式传长度或由支持的符号信息推断。PLC 数组下标若从 1 开始，返回的 C# 数组仍从 0 开始。结构体须核对 Pack、字段顺序、数组及字符串保留长度。通知用 SubscribeAnyAsync 保存标识，再用 UnsubscribeAnyAsync 清理。按变化上报的通知不能单独当作在线心跳。参见 [ADS 读写实战](../protocols.md#ads-控制台实战)和[路由器入口](protocols-ads-router.md)。

**订阅一个 DINT**　引用 `InduLink.Protocols.Ads`。依次传入 AMS Net ID、运行时端口和 DINT 符号名。程序等待第一条通知后退订，避免在回调里操作 UI。超时或异常也会进入清理流程。

<!-- example: AdsNotification InduLink.Protocols.Ads -->
```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Protocols.Ads;

if (args.Length != 3 || !int.TryParse(args[1], out int port) || port < 1 || port > 65535)
    return 1;

using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(15));
await using var plc = AdsClient.Create(args[0], port);
await plc.ConnectAsync(budget.Token);
var first = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
string id = await plc.SubscribeAnyAsync(args[2], typeof(int), TimeSpan.FromMilliseconds(200),
    (sender, sample) =>
    {
        if (sample.Value is int count)
            first.TrySetResult(count);
        else
            first.TrySetException(new InvalidCastException("通知不是 DINT"));
    },
    reportOnChangeOnly: false,
    cancellationToken: budget.Token);
try
{
    int count = await first.Task.WaitAsync(budget.Token);
    Console.WriteLine($"收到 DINT {count}");
}
finally
{
    using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(3));
    await plc.UnsubscribeAnyAsync(id, cleanup.Token);
}
return 0;
```

## 06 OPC UA、MQTT 和 Redis

**OPC UA**　引用 `InduLink.Protocols.OpcUa`。这段只解析 NodeId，不连接服务器。s 标识字符串节点，i 标识数值节点。解析通过仍要在目标服务器核对命名空间、证书、权限和节点数据类型。

<!-- example: UaNodeDemo InduLink.Protocols.OpcUa -->
```csharp
using System;
using InduLink.Protocols.OpcUa;

foreach (string address in new[] { "ns=2;s=Demo.Temperature", "ns=2;i=1001" })
{
    var node = OpcUaClient.ParseNodeId(address);
    Console.WriteLine($"命名空间 {node.NamespaceIndex}，标识 {node.Identifier}");
}
```

**MQTT**　引用 `InduLink.Protocols.Mqtt`。传入测试 Broker 主机、TLS 端口和一个精确主题。凭据从 MQTT_USERNAME 和 MQTT_PASSWORD 读取。程序只订阅，等待第一条匹配消息后退出。不要把保留消息当成刚发生的生产事件。

<!-- example: MqttListen InduLink.Protocols.Mqtt -->
```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Protocols.Mqtt;

if (args.Length != 3 || !int.TryParse(args[1], out int port) || port < 1 || port > 65535)
    return 1;

using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(15));
await using var client = new MqttClient(new MqttClientOptions
{
    DeviceId = "manual-reader",
    ClientId = "reader-" + Guid.NewGuid().ToString("N"),
    Host = args[0],
    Port = port,
    UseTls = true,
    Username = Environment.GetEnvironmentVariable("MQTT_USERNAME"),
    Password = Environment.GetEnvironmentVariable("MQTT_PASSWORD")
});

var first = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
client.MessageReceived += (sender, message) =>
{
    if (message.Topic == args[2])
        first.TrySetResult(message.Payload.Length);
};

await client.ConnectAsync(budget.Token);
await client.SubscribeTopicAsync(args[2], budget.Token);
try
{
    int length = await first.Task.WaitAsync(budget.Token);
    Console.WriteLine($"收到 {length} 字节");
}
finally
{
    using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(3));
    await client.UnsubscribeTopicAsync(args[2], cleanup.Token);
}
return 0;
```

**Redis**　引用 `InduLink.Protocols.Redis`。传主机、TLS 端口、数据库序号、键名。凭据从 REDIS_USERNAME 和 REDIS_PASSWORD 读取。检查 Exists 区分键缺失和空内容。不要将缺失键当作数值零。

<!-- example: RedisLookup InduLink.Protocols.Redis -->
```csharp
using System;
using System.Threading;
using InduLink.Protocols.Redis;

if (args.Length != 4 || !int.TryParse(args[1], out int port) || port < 1 || port > 65535 ||
    !int.TryParse(args[2], out int database) || database < 0)
    return 1;

using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(10));
await using var client = new RedisClient(new RedisClientOptions
{
    DeviceId = "manual-cache",
    Host = args[0],
    Port = port,
    Database = database,
    Ssl = true,
    Username = Environment.GetEnvironmentVariable("REDIS_USERNAME"),
    Password = Environment.GetEnvironmentVariable("REDIS_PASSWORD")
});
await client.ConnectAsync(budget.Token);
var result = await client.GetAsync(args[3], budget.Token);
Console.WriteLine(result.Exists ? "键存在" : "键不存在");
return result.Exists ? 0 : 2;
```

完整读写分别见 [OPC UA](../protocol-console.md#opc-ua)、[MQTT](../protocol-console.md#mqtt)、[Redis](../protocol-console.md#redis)。MQTT 取值依赖客户端接收的消息，Redis 按数据库和键访问。两者所用的键名相同也不会自动互通。

## 07 界面与宿主

**直接运行窗体**　打开 [25 个协议窗体所在的解决方案](../../samples/InduLink.Samples.sln)。每个示例的 Protocol.cs 定义协议参数和通信操作。查看[窗体选择表](../../samples/README.md)，或依照 [WinForms 手册](../polling.md)创建带开始、停止和关闭保护的完整窗体。

**多设备诊断**　引用 `InduLink`，传入配置文件路径，例如 `-- ./Config/devices.json`。程序会启动配置里全部已启用设备，先使用[隔离的测试配置](../architecture.md#配置驱动运行)。这里每秒只取宿主快照，未增加设备读取任务。

<!-- example: HostMonitor InduLink -->
```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using InduLink;

if (args.Length != 1)
    return 1;

var sdk = InduLinkSdk.CreateDefault();
await using var host = sdk.CreateDeviceHost(args[0]);
using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(25));
await host.StartAsync(budget.Token);
try
{
    for (int i = 0; i < 10; i++)
    {
        foreach (var pair in host.Devices)
        {
            var state = pair.Value.GetMonitoringSnapshot();
            Console.WriteLine($"{pair.Key} {state.State} 重连尝试 {state.ReconnectAttempts} " +
                $"收到 {state.ReceivedBatches} 批，丢弃 {state.DroppedBatches} 批");
        }
        await Task.Delay(1000, budget.Token);
    }
}
finally
{
    await host.StopAsync(CancellationToken.None);
}
return 0;
```

| 位置 | 具体做法 |
| --- | --- |
| 主窗体启动 | 只创建一个宿主。等待 StartAsync，启动过程禁用重复启动按钮 |
| 页面刷新 | Timer 里读 GetMonitoringSnapshot 和 TryGetFresh，区分等待、过期、Bad、离线。用 Label 显示状态，异常时报警状态显示未知 |
| 多页面共用 | 把同一宿主的 Get 结果传给各页面。页面关闭只移除本页事件，不释放共享设备 |
| 报警与日志 | DeviceStateChanged 回调内只收集信息，按设备和错误类别合并重复错误，恢复时记录一次。禁止在回调内同步等待 UI |
| 慢消费者 | OpenValueStream 的容量必须大于零，检查 DroppedBatches。生产事件不能仅依赖可丢弃的显示流 |
| 主窗体关闭 | 停 UI Timer，取消后台等待，等待 StopAsync 和 DisposeAsync。取消中的窗体不要用 Wait 或 Result 阻塞消息循环 |

## 08 MES 与数据库

完整程序见 [MES 提交](../sdk-recipes.md#mes-请求)、[SQL Server 和 MySQL](../sdk-recipes.md#历史数据)。下面引用 `InduLink.Storage` 验证生产记录待发。仅在系统临时目录创建随机测试目录，不连接数据库。先模拟一次保存失败，再用相同业务号投递，输出业务号和成功条数。保留目录供检查，示例接收端的内存集合不跨进程持久化。

<!-- example: PendingDemo InduLink.Storage -->
```csharp
using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Storage;

string folder = Path.Combine(Path.GetTempPath(), "InduLinkDemo-" + Guid.NewGuid().ToString("N"));
var queue = new ProductionOutbox(folder);
Console.WriteLine(folder);
var record = new InduLinkDataRecord
{
    Protocol = ProtocolKind.SiemensS7,
    DeviceId = "offline-demo",
    Address = "DB1.DBW2",
    DataType = DataType.Int16,
    ValueText = "12",
    Timestamp = DateTimeOffset.UtcNow,
    Quality = QualityStatus.Good
};
queue.Enqueue("demo-001", record);
var sink = new DemoSink();
using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(5));
try
{
    await queue.DeliverPendingAsync(sink, budget.Token);
    return 1;
}
catch (IOException error) when (error.Message == DemoSink.TEST_ERROR)
{
    Console.WriteLine(error.Message);
}

int delivered = await queue.DeliverPendingAsync(sink, budget.Token);
int remaining = await queue.DeliverPendingAsync(sink, budget.Token);
Console.WriteLine($"已投递 {delivered}，再次投递 {remaining}");
return delivered == 1 && remaining == 0 ? 0 : 2;

sealed class DemoSink : IProductionSink
{
    public const string TEST_ERROR = "模拟离线，保留待发记录";
    private bool _should_fail = true;
    private readonly HashSet<string> _saved = new();

    public Task SaveOnceAsync(string event_id, IReadOnlyList<InduLinkDataRecord> records,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (_should_fail)
        {
            _should_fail = false;
            throw new IOException(TEST_ERROR);
        }
        if (_saved.Add(event_id))
            Console.WriteLine($"{event_id} 首次保存 {records.Count} 条");
        return Task.CompletedTask;
    }
}
```

实际接收端应将业务唯一号去重和保存记录放在同一事务里，提交成功或确认已提交后才能返回成功。一个目录只对应一个接收端。Enqueue 相同 ID 时会比较已有待发内容，不能重新生成时间戳覆盖旧事件。若目标 MES 没有幂等接口，超时后先查单，再决定补交。不要把普通日志缓冲当成生产数据的可靠队列。

## 09 HTTP、WebSocket 与 FTP

**HTTP GET**　引用 `InduLink.Web`，传入完整 HTTPS 查询地址。仅打印状态和正文长度。要读取内容可按响应类型选 ReadText 或 ReadJson<T>，先确认 Content-Type 和字符集。

<!-- example: HttpQuery InduLink.Web -->
```csharp
using System;
using System.Net.Http;
using System.Threading;
using InduLink.Web.Http;

if (args.Length != 1 || !Uri.TryCreate(args[0], UriKind.Absolute, out var uri) || uri.Scheme != "https")
    return 1;

using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(10));
using var client = new HttpApiClient(new HttpApiClientOptions
{
    Timeout = TimeSpan.FromSeconds(8),
    MaxResponseContentBytes = 1024 * 1024
});
var request = new HttpApiRequest(HttpMethod.Get, uri);
var response = await client.SendAsync(request, budget.Token);
Console.WriteLine($"HTTP {(int)response.StatusCode}，正文 {response.Content.Length} 字节");
return response.IsSuccessStatusCode ? 0 : 2;
```

**WebSocket**　引用 `InduLink.Web`，传入完整 wss 地址。先绑定接收和关闭事件，再连接。服务端必须主动推送，超过预算则停止等待。回调不直接访问 UI。

<!-- example: SocketMessage InduLink.Web -->
```csharp
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Web.WebSockets;

if (args.Length != 1 || !Uri.TryCreate(args[0], UriKind.Absolute, out var uri) || uri.Scheme != "wss")
    return 1;

using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var client = new InduLinkWebSocketClient(new InduLinkWebSocketClientOptions
{
    Uri = uri,
    AutoReconnect = false
});
var first = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
client.MessageReceived += (sender, message) => first.TrySetResult(message.Payload.Length);
client.Closed += (sender, closed) => first.TrySetException(new IOException("连接已关闭"));
await client.ConnectAsync(budget.Token);
try
{
    int bytes = await first.Task.WaitAsync(budget.Token);
    Console.WriteLine($"首条消息 {bytes} 字节");
}
finally
{
    using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(3));
    await client.CloseAsync(cleanup.Token);
}
return 0;
```

**显式 FTPS**　引用 `InduLink.FileTransfer.Ftp`。传入主机、端口、远端目录。设置环境变量 FTP_USERNAME、FTP_PASSWORD，勿放在命令行。仅列目录。下载与上传的源、目标参数顺序不同，见[文件传输方法](filetransfer-ftp.md#ftpfileclient)。

<!-- example: ListFiles InduLink.FileTransfer.Ftp -->
```csharp
using System;
using System.Threading;
using InduLink.FileTransfer.Ftp;

if (args.Length != 3 || !int.TryParse(args[1], out int port) || port < 1 || port > 65535)
    return 1;

using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var client = new FtpFileClient(new FtpClientOptions
{
    Host = args[0],
    Port = port,
    Username = Environment.GetEnvironmentVariable("FTP_USERNAME")
        ?? throw new InvalidOperationException("缺少 FTP_USERNAME"),
    Password = Environment.GetEnvironmentVariable("FTP_PASSWORD")
        ?? throw new InvalidOperationException("缺少 FTP_PASSWORD"),
    SecurityMode = FtpSecurityMode.ExplicitTls
});
await client.ConnectAsync(budget.Token);
try
{
    var entries = await client.ListDirectoryAsync(args[2], budget.Token);
    Console.WriteLine($"目录中有 {entries.Count} 项");
}
finally
{
    using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(3));
    await client.DisconnectAsync(cleanup.Token);
}
return 0;
```

FTP 下载使用 Resume 时要检查已有部分文件是否确实属于本次任务。WasVerified 为 false 时，不能将文件存在视作已完成校验。HTTP、FTP 和 WebSocket 的连接预算、操作预算、清理预算分别设置。TCP 服务端与拆包见 [Socket 本机回环](../sdk-recipes.md#socket-收发)。

**带进度的文件传输**　引用 `InduLink.FileTransfer.Ftp`。沿用上面的凭据。参数为主机、端口、远端文件、本地文件、方向。最后一项只接受 `--download` 或 `--upload`。两种方向都可能创建文件，目标需是明确授权的测试路径。示例禁用覆盖、续传和自动建目录。Ctrl+C 取消，退出码 2 表示传输返回但校验未确认。

<!-- example: TransferFiles InduLink.FileTransfer.Ftp -->
```csharp
using System;
using System.Threading;
using InduLink.FileTransfer.Ftp;

if (args.Length != 5 || !int.TryParse(args[1], out int port) || port < 1 || port > 65535 ||
    (args[4] != "--download" && args[4] != "--upload"))
    return 1;

using var budget = new CancellationTokenSource(TimeSpan.FromMinutes(2));
using var client = new FtpFileClient(new FtpClientOptions
{
    Host = args[0],
    Port = port,
    Username = Environment.GetEnvironmentVariable("FTP_USERNAME")
        ?? throw new InvalidOperationException("缺少 FTP_USERNAME"),
    Password = Environment.GetEnvironmentVariable("FTP_PASSWORD")
        ?? throw new InvalidOperationException("缺少 FTP_PASSWORD"),
    SecurityMode = FtpSecurityMode.ExplicitTls
});
var progress = new Progress<FtpTransferProgress>(update =>
    Console.WriteLine($"已传输 {update.TransferredBytes} 字节"));

void CancelTransfer(object? sender, ConsoleCancelEventArgs cancel)
{
    cancel.Cancel = true;
    budget.Cancel();
}

Console.CancelKeyPress += CancelTransfer;
try
{
    await client.ConnectAsync(budget.Token);
    FtpTransferResult result;
    if (args[4] == "--download")
    {
        var options = new FtpDownloadOptions
        {
            Overwrite = false, Resume = false, Verify = true, CreateLocalDirectory = false
        };
        result = await client.DownloadFileAsync(args[2], args[3], options, progress, budget.Token);
    }
    else
    {
        var options = new FtpUploadOptions
        {
            Overwrite = false, Resume = false, Verify = true, Atomic = true, CreateRemoteDirectory = false
        };
        result = await client.UploadFileAsync(args[3], args[2], options, progress, budget.Token);
    }
    Console.WriteLine($"传输 {result.Bytes} 字节，校验 {result.WasVerified}");
    return result.WasVerified ? 0 : 2;
}
catch (OperationCanceledException) when (budget.IsCancellationRequested)
{
    Console.Error.WriteLine("取消或到达时间上限，请核对目标文件");
    return 3;
}
finally
{
    Console.CancelKeyPress -= CancelTransfer;
}
```

## 10 连接和故障定位

引用 `InduLink.Protocols.S7`。传入测试 PLC 主机地址。TestAsync 在未连接时尝试连接，读取健康信息后尝试断开。它捕获异常并写入结果，需检查 Exception 是否为正常取消。该方法不读取 DB，不验证地址权限。

<!-- example: CheckConnection InduLink.Protocols.S7 -->
```csharp
using System;
using System.Threading;
using InduLink.Protocols.S7;
using InduLink.Runtime;
using InduLink.Diagnostics;

if (args.Length != 1)
    return 1;

using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(8));
await using var plc = SiemensS7Client.Create1200(args[0]);
var result = await plc.TestAsync(budget.Token);
if (result.Exception is OperationCanceledException && budget.IsCancellationRequested)
{
    Console.Error.WriteLine("自检已取消或已到等待上限");
    return 2;
}

var snapshot = plc.GetDiagnosticSnapshot();
Console.WriteLine($"连接检查 {result.IsSuccess}，耗时 {result.ElapsedMilliseconds} ms");
Console.WriteLine($"排队超时 {snapshot.QueueTimeoutCount}，应答超时 {snapshot.ResponseTimeoutCount}");
if (!result.IsSuccess)
    Console.Error.WriteLine(result.ErrorMessage);
return result.IsSuccess ? 0 : 3;
```

连接检查和通信统计的计数范围不同。要分析一次慢操作，在同一个客户端执行前后各取一次快照，比较增量，结合调用时间确定是否排队。更多分支见[故障处理对照表](troubleshooting.md)。
