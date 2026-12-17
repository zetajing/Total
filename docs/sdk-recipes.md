# InduLink 开发手册 · 从方法到完整程序

按方法和重载查询请打开[十批 API 索引](api/README.md)，更多完整程序见[协议与集成实战](api/practice.md)。

先选任务，再复制对应章节的整个 C# 代码块到新项目的 Program.cs。各段独立运行，不要把多个顶级程序拼进一个文件。手册用 .NET 8，命令从仓库根目录执行。

| 任务 | 入口 | 引用项目 |
| --- | --- | --- |
| 读一个值、处理坏点、读混合类型 | [单点和批量读取](#单点和批量读取) | InduLink.Protocols.S7 |
| 写单个数值、明确类型和写入结果 | [写入与核对](#写入与核对) | InduLink.Protocols.S7 |
| 多台设备、重连、共享缓存 | [设备宿主](#设备宿主) | InduLink |
| 自定义 TCP、会话、分帧 | [Socket 收发](#socket-收发) | InduLink.Protocols.Socket |
| MES 提交和业务判定 | [MES 请求](#mes-请求) | InduLink.Mes.Http |
| SQL Server、MySQL 增量查询 | [历史数据](#历史数据) | InduLink.Storage.MySql |
| 周期采集、界面启停 | [完整 WinForms 代码](polling.md) | InduLink.Protocols.S7 |
| 按方法名定位 | [方法速查](#方法速查) | 按所用协议选择 |

## 建立项目

将第二行改成表中引用项目名。每换一个例子，换一个空目录名或单独建项目。仓库外使用 DLL 时见[发布包说明](../tools/DLL-README.md)。

```powershell
$name = 'ReaderDemo'
$module = 'InduLink.Protocols.S7'
dotnet new console -n $name -f net8.0
dotnet add "./$name/$name.csproj" reference "./$module/$module.csproj"
# 替换 Program.cs 后编译，编译不会启动通信。
dotnet build "./$name/$name.csproj" -c Release
```

下文用 `dotnet run --project ./ReaderDemo -- 参数` 传参。示例 IP、地址、类型、时限仅用于说明。先核对点表和配置，使用自己的测试环境。写入、MES 提交、数据库初始化的副作用见对应小节。

## 单点和批量读取

**适用场景**　先读一个 REAL，再读一个 BOOL 和一个 INT。第三个参数是位地址，第四个是有符号 16 位整数地址。下面的地址仅适用于这样的测试点表。

```powershell
dotnet run --project ./ReaderDemo -- 192.168.1.20 DB1.DBD8 DB1.DBX0.0 DB1.DBW2
```

<!-- example: ReadPoints InduLink.Protocols.S7 -->
```csharp
using System;
using System.Threading;
using InduLink.Abstractions;
using InduLink.Protocols.S7;
using InduLink.Runtime;

if (args.Length != 4)
{
    Console.Error.WriteLine("用法：主机 REAL地址 BOOL地址 INT地址");
    return 1;
}

using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(10));
var token = budget.Token;
await using var plc = SiemensS7Client.Create1200(args[0]);
await plc.ConnectAsync(token);

// 尝试读取允许缺失的点。只在成功分支使用返回值。
var temperature = await plc.TryReadAsync<float>(args[1], token);
if (temperature.IsSuccess)
    Console.WriteLine($"温度 {temperature.Value:F2}");
else
    Console.Error.WriteLine($"温度不可用 {temperature.ErrorMessage}");

InduLinkTag[] tags =
{
    Tag.Bool(args[2], "运行"),
    Tag.Int16(args[3], "数量")
};
var result = await plc.ReadManyAsync(tags, token);
foreach (var item in result.Values)
{
    if (item.Quality != QualityStatus.Good)
        Console.Error.WriteLine($"{item.Address} {item.Quality} {item.ErrorMessage}");
}

bool has_state = result.TryGetBool("运行", out bool is_running);
bool has_count = result.TryGetInt16("数量", out short count);
Console.WriteLine(has_state ? $"运行 = {is_running}" : "运行状态未知");
Console.WriteLine(has_count ? $"数量 = {count}" : "数量未知");
return temperature.IsSuccess && has_state && has_count ? 0 : 2;
```

### ReadFloatAsync 与 TryReadAsync

| 调用 | 参数和返回 | 什么时候选 |
| --- | --- | --- |
| `await plc.ReadFloatAsync(args[1], token)` | 地址 string、可选 CancellationToken，等待后得到 float | 失败就中止本步骤，坏质量会抛异常 |
| `await plc.ReadAsync<float>(args[1], token)` | T 指定目标类型，另有带 ushort 长度的重载 | 通用代码已知 T |
| `await plc.TryReadAsync<float>(args[1], token)` | 返回 InduLinkResult<float>，检查 IsSuccess、Value、ErrorMessage、Exception、DataValue | 允许一个点失败后继续读其他点 |
| `await plc.ReadAsync(new ReadRequest(plc.DeviceId, args[1], DataType.Float), token)` | 返回 DataValue，检查 Quality、Timestamp、ErrorMessage、Value | 需要原始质量和时间戳 |

TryRead 的通信失败可从结果获取，取消仍会抛 OperationCanceledException。参数、类型映射等错误也可能在请求发出前抛出。示例的十秒是整段共用的取消预算，驱动释放时间另计。未处理异常会终止控制台并保留堆栈。窗体中应在事件入口处理，参照[关闭窗体与停止](polling.md)。

### ReadManyAsync 的三种结果

| 输入 | 等待后得到 | 取值方式 |
| --- | --- | --- |
| 同类型地址数组，例如 `await plc.ReadManyAsync<short>(new[] { "DB1.DBW2", "DB1.DBW4" }, token)` | 按地址索引的只读字典 | `values["DB1.DBW2"]`，任一点转换失败需处理整次调用异常 |
| InduLinkTag 数组 | InduLinkTagReadResult | 见上方完整程序，可分别处理坏点 |
| ReadRequest 数组 | BatchReadResult | 遍历 Values，先看 Quality，再解码 Value |

经常重复读同一组时用 [CreateReadGroup](polling.md)，其 Add 方法先传名称再传地址。Tag 工厂先传地址再传名称。主程序中第一次单点和第二次批量是两次读取，不能用来拼接严格同步的生产记录。

## 写入与核对

**仅用于独立测试 DB 中允许写入的 INT。** 不带确认参数只读。显式加第四个参数 `--write-test` 才会写一次，测试值保留在设备上。不要用于启动、复位、脉冲、互锁等命令点。

```powershell
dotnet run --project ./ReaderDemo -- 192.168.1.20 DB1.DBW2 12
```

<!-- example: VerifyWrite InduLink.Protocols.S7 -->
```csharp
using System;
using System.Threading;
using InduLink.Protocols.S7;
using InduLink.Runtime;

if (args.Length < 3 || args.Length > 4 || !short.TryParse(args[2], out short target) ||
    (args.Length == 4 && args[3] != "--write-test"))
{
    Console.Error.WriteLine("用法：主机 INT地址 目标值 [--write-test]");
    return 1;
}

using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(15));
var token = budget.Token;
await using var plc = SiemensS7Client.Create1200(args[0]);
await plc.ConnectAsync(token);
short before = await plc.ReadInt16Async(args[1], token);
Console.WriteLine($"当前值 {before}，目标值 {target}");
if (args.Length == 3 || before == target)
    return 0;

try
{
    // target 为 short，避免整数常量被选为 32 位重载。
    await plc.WriteAsync(args[1], target, token);
}
catch (Exception error)
{
    Console.Error.WriteLine($"写入未确认，先核对设备，禁止盲目重发。{error}");
    return 2;
}

try
{
    short actual = await plc.ReadInt16Async(args[1], token);
    Console.WriteLine($"回读 {actual}");
    return actual == target ? 0 : 3;
}
catch (Exception error)
{
    Console.Error.WriteLine($"写入调用已返回，回读失败。{error}");
    return 4;
}
```

| 方法 | 参数 | 返回与限制 |
| --- | --- | --- |
| `WriteAsync(address, value, token)` | value 的 C# 静态类型决定重载。short 对应 Int16，int 对应 Int32，float 应写成 12.5f | Task 完成表示写调用返回，不能推断机械动作完成 |
| `WriteAsync(tag, value, token)` | InduLinkTag<T> 与同类型 T | 适合类型和长度由点表确定的场合 |
| `WriteStringAsync(address, value, length, token)` | length 为 ushort，按协议核对编码和保留长度 | 固定长度文本与 S7 STRING 的头部规则不同 |
| `WriteByteArrayAsync(address, bytes, length, token)` | byte[] 和 ushort 长度 | 等待完成前不要更改共享缓冲区 |
| `WriteManyAsync(writes, token)` | InduLinkWrite[]，可由 `Tag.Int16(address).WithValue((short)12)` 等构建 | 可能拆包或部分成功，异常时逐项核对，不能整批重发 |

退出码 0 也可能表示只读预览或值已相同。2 表示写调用异常，3 表示回读不一致，4 表示回读失败。回读相等只能证明当次读到目标值。涉及生产动作应使用设备侧确认号，参见[超时与批量写入](architecture.md#超时与批量写入)。

## 设备宿主

将[配置示例](architecture.md#配置驱动运行)中的设备和点表分别保存为 Config/devices.json 和 Config/points/plc1.json。第二台设备在 devices 中新增独立条目，使用唯一 name、deviceId 和匹配的点表。宿主启动会处理配置里所有启用的设备，即使命令行仅指定其中一台。

```powershell
dotnet run --project ./ReaderDemo -- ./Config/devices.json plc1 Speed
```

<!-- example: DeviceCache InduLink -->
```csharp
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using InduLink;
using InduLink.Runtime;

if (args.Length != 3)
{
    Console.Error.WriteLine("用法：设备配置文件 设备名 Int16点名");
    return 1;
}

var sdk = InduLinkSdk.CreateDefault();
string path = Path.GetFullPath(args[0]);
string directory = Path.GetDirectoryName(path) ?? throw new ArgumentException("缺少配置目录");
var config = sdk.LoadConfiguration(path);
var validation = config.Validate(directory, sdk.Protocols);
if (!validation.IsValid)
{
    foreach (var error in validation.Errors)
        Console.Error.WriteLine(error);
    return 2;
}

await using var host = sdk.CreateDeviceHost(config, directory);
using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(30));
await host.StartAsync(budget.Token);
try
{
    var device = host.Get(args[1]);
    var max_age = TimeSpan.FromSeconds(3);
    bool has_sample = false;
    for (int i = 0; i < 20; i++)
    {
        if (device.TryGetFresh<short>(args[2], max_age, out short speed))
        {
            has_sample = true;
            Console.WriteLine($"速度 {speed}");
        }
        else
        {
            Console.WriteLine($"暂无有效数据 {device.Health.Status} {device.LastError}");
        }
        await Task.Delay(500, budget.Token);
    }
    return has_sample ? 0 : 3;
}
finally
{
    await host.StopAsync(CancellationToken.None);
}
```

| 调用 | 作用 | 失败时检查 |
| --- | --- | --- |
| `LoadConfiguration(path)` 和 `Validate(directory, sdk.Protocols)` | 读取配置，按基准目录解析点表，离线检查错误 | 相对路径、协议键、重复名称、字段类型 |
| `StartAsync(token)` | 启动宿主管理，随后用 Get 按设备 name 查找 | 已启动不代表首轮数据就绪 |
| `TryGetFresh<short>(name, max_age, out value)` | 只查缓存，false 时不能使用 value | 连接、质量、年龄、类型和订阅是否就绪 |
| `await device.ReadCachedOrRefreshAsync<short>(args[2], max_age, budget.Token)` | 缓存可用时返回，否则可能访问设备 | max_age 必须大于零，未连接或刷新时切换连接会失败 |
| `await device.ReadAsync<short>(args[2], budget.Token)` | 按点名直接读取 | 点名与物理地址不能混用 |
| `StopAsync(token)` 和 DisposeAsync | 由创建宿主的一方停止并释放 | 不要让每个页面分别启动宿主或重连循环 |

每 500 ms 查一次缓存不会把设备轮询改成 500 ms。上例 3 秒阈值配合配置示例中的 1 秒轮询。调慢采集后要重新核对阈值。掉线时先观察 Health、LastError 和新鲜度，恢复连接后等有效样本再显示。持续不变化的数值也要验证回调策略。多设备页面逐台查缓存，一个点失败时继续显示其他设备。

## Socket 收发

以下程序只在本机回环地址运行，参数为未占用的测试端口，例如 `dotnet run --project ./ReaderDemo -- 19001`。服务端原样回送收到的字节，客户端按已知长度读取并核对。没有使用任何现场协议。

<!-- example: LocalSocket InduLink.Protocols.Socket -->
```csharp
using System;
using System.Net;
using System.Text;
using System.Threading;
using InduLink.Protocols.Socket;
using InduLink.Transport;

if (args.Length != 1 || !int.TryParse(args[0], out int port) || port < 1024 || port > 65535)
    return 1;

using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(10));
var token = budget.Token;
using var server = new TcpSocketServerHost(IPAddress.Loopback, port);
server.DataReceivedAsync += (sender, received, cancellation) =>
    received.Session.SendAsync(received.Payload, cancellation);

await server.StartAsync(token);
try
{
    using var client = new TcpTransportClient(new TcpTransportOptions
    {
        Host = "127.0.0.1",
        Port = port,
        AutoReconnect = false,
        ConnectTimeoutMilliseconds = 2000,
        SendTimeoutMilliseconds = 2000,
        ReceiveTimeoutMilliseconds = 2000
    });
    await client.ConnectAsync(token);
    byte[] sent = Encoding.ASCII.GetBytes("PING");
    await client.SendAsync(sent, token);
    byte[] reply = await client.ReceiveExactAsync(sent.Length, token);
    bool matches = sent.AsSpan().SequenceEqual(reply);
    Console.WriteLine(matches ? "回环一致" : "回环内容不符");
    return matches ? 0 : 2;
}
finally
{
    await server.StopAsync(CancellationToken.None);
}
```

| 方法 | 参数与结果 | 易错点 |
| --- | --- | --- |
| TcpSocketServerHost(address, port) | IPAddress 与监听端口 | 端口占用时先换本地测试端口 |
| DataReceivedAsync | 使用本次事件的 Session 和 Payload | 对应会话分别缓存，断线时清理残余字节 |
| SendAsync(payload, token) | 发送 byte[] | 发送完成不代表对方业务处理成功 |
| ReceiveAsync(maxLength, token) | 返回本次拿到的字节，最多 maxLength | TCP 可能拆分一帧或合并多帧 |
| ReceiveExactAsync(length, token) | 等到指定字节数或失败 | 长度头应先校验字节序和上限，再读正文 |

按结束符分帧时，先把字节追加到对应会话的缓冲区，循环取出所有完整帧，剩余半帧留给下一次接收。限制最大帧长和等待时间。发生超时后不要把迟到响应当下一次结果。已有设备协议要接入统一读写时，实现 [ISocketProtocolAdapter](../InduLink.Protocols.Socket/Socket/SocketBridge.cs)，由适配器负责编码、校验应答并返回 DataValue。

### 不接设备验证粘包与拆包

引用 InduLink.Transport 即可。下面用两次输入模拟半帧和连续两帧，预期依次输出 A、B，最后缓冲区为空。此示例无需参数。

<!-- example: SplitFrames InduLink.Transport -->
```csharp
using System;
using System.Collections.Generic;
using System.Text;
using InduLink.Transport;

var framer = new DelimiterMessageFramer(Encoding.ASCII.GetBytes("\r\n"), 1024);
var buffer = new List<byte>();
string[] chunks = { "A\r", "\nB\r\n" };
int count = 0;
foreach (string chunk in chunks)
{
    buffer.AddRange(Encoding.ASCII.GetBytes(chunk));
    while (framer.TryExtractFrame(buffer, out byte[] payload))
    {
        Console.WriteLine(Encoding.ASCII.GetString(payload));
        count++;
    }
}
return count == 2 && buffer.Count == 0 ? 0 : 1;
```

固定长度用 FixedLengthMessageFramer(frameLength)，以字节为单位。长度前缀用 LengthPrefixMessageFramer(prefixLength, maximumFrameLength)，前缀只接受 2 或 4 字节。使用 [FramedTcpClient](../InduLink.Transport/Transport/TcpMessageFraming.cs) 时，SendFrameAsync 会调用 Encode，传入正文即可。ReceiveFrameAsync 返回解析后的帧。

## MES 请求

仅对测试服务使用。程序从文件读取一个 JSON 对象，明确传入 `--submit` 才发送一次 POST。按实际接口给出基地址、相对路径、请求文件、业务码字段和成功码。示例不携带身份凭据。

```powershell
dotnet run --project ./ReaderDemo -- http://127.0.0.1:8080/api/ events/upload ./request.json code OK --submit
```

<!-- example: MesRequest InduLink.Mes.Http -->
```csharp
using System;
using System.IO;
using System.Threading;
using InduLink.Mes;

if (args.Length != 6 || args[5] != "--submit")
    return 1;

using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(10));
string json = await File.ReadAllTextAsync(args[2], budget.Token);
using var mes = new MesHttpClient(new MesHttpClientOptions
{
    BaseUrl = args[0],
    TimeoutMilliseconds = 5000,
    MaxRetries = 0,
    ReturnServerErrorResponse = true
});

var response = await mes.SendJsonAsync(args[1], json, budget.Token);
Console.WriteLine($"HTTP {response.StatusCode}");
if (!response.IsSuccessStatusCode)
    return 2;

var business = response.ReadBusinessResult(args[3]);
bool accepted = string.Equals(business.Code, args[4], StringComparison.Ordinal);
Console.WriteLine(accepted ? "业务确认成功" : "业务未确认成功");
return accepted ? 0 : 3;
```

- SendJsonAsync 接收相对路径、JSON 字符串、取消令牌。BaseUrl 保留末尾斜杠。程序没有创建 request.json，内容必须来自双方接口约定。
- StatusCode 为 HTTP 状态，IsSuccessStatusCode 仅表示 2xx。ReadBusinessResult 按指定字段读取业务码。纯文本、空正文或特殊嵌套结构需按约定单独解析。
- 退出码 2 表示 HTTP 未通过，3 表示业务码未匹配。遇到网络异常、取消或回包无法解析时，保留业务编号及错误，按编号查询是否入账再决定补交。不要把原始凭据或敏感报文写进日志。
- 接收端、认证、Broker、WebAPI、WebSocket 和文件传输见[集成手册](integrations.md)。

## 历史数据

这个例子引用 MySQL 项目并通过传递依赖使用 SQL Server。只使用 SQL Server 时可直接引用 InduLink.Storage，移除 MySQL 的 using 和分支。连接字符串通过当前进程的 `INDULINK_HISTORY` 环境变量提供，不放在命令行和仓库。

**运行会调用 InitializeAsync，可能创建表和索引。** 仅在允许初始化的测试库运行。第一个参数为 sqlserver 或 mysql，第二个参数为上次成功处理的非负记录 ID，第三个参数确认允许初始化。

```powershell
dotnet run --project ./ReaderDemo -- mysql 0 --initialize
```

<!-- example: ReadHistory InduLink.Storage.MySql -->
```csharp
using System;
using System.Threading;
using InduLink.Storage;
using InduLink.Storage.MySql;

if (args.Length != 3 || !long.TryParse(args[1], out long after_id) || after_id < 0 ||
    args[2] != "--initialize")
    return 1;

string connection = Environment.GetEnvironmentVariable("INDULINK_HISTORY")
    ?? throw new InvalidOperationException("请设置 INDULINK_HISTORY");
using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(20));
var token = budget.Token;
const int PAGE_SIZE = 100;

if (args[0] == "mysql")
{
    using var store = new MySqlInduLinkDataStore(new MySqlDataStoreOptions
    {
        ConnectionString = connection,
        TableName = "InduLinkDataHistory"
    });
    await store.InitializeAsync(token);
    var rows = await store.ReadAfterAsync(after_id, PAGE_SIZE, token);
    Console.WriteLine($"本页 {rows.Count} 条");
}
else if (args[0] == "sqlserver")
{
    using var store = new SqlServerInduLinkDataStore(new SqlServerDataStoreOptions
    {
        ConnectionString = connection,
        TableName = "dbo.InduLinkDataHistory"
    });
    await store.InitializeAsync(token);
    var rows = await store.ReadAfterAsync(after_id, PAGE_SIZE, token);
    Console.WriteLine($"本页 {rows.Count} 条");
}
else
{
    return 1;
}
return 0;
```

| 调用 | 参数与返回 | 使用建议 |
| --- | --- | --- |
| InitializeAsync(token) | 初始化连接和表结构 | 确认库、schema、权限和表名 |
| WriteAsync(records, token) | 一批 InduLinkDataRecord | 异常时核对实际落库结果，按业务键防重 |
| ReadLatestAsync(maxRows, token) | 最新一批记录 | 用于历史页面首次展示 |
| ReadAfterAsync(afterId, maxRows, token) | 读取 ID 大于游标的一页记录 | 下游确认处理后再持久化游标，空页不推进 |
| QueryPageAsync(request, token) | HistoryPageRequest 到 HistoryPageResult | 用于筛选和分页，避免一次加载全部历史 |

此程序仅打印一页条数，不保存游标。生产数据的本地待发、断库恢复和缓冲写入见[存储手册](storage.md)。

## 方法速查

快捷方法引入 `InduLink.Runtime`。下表是公共入口，硬件与协议可能只支持其中一部分。普通读取参数依次为地址和可选取消令牌，带长度的方法在令牌前传 ushort。对照[读取实现](../InduLink.Core/InduLinkClientQuickExtensions.cs)与[写入实现](../InduLink.Core/InduLinkClientQuickExtensions.Write.cs)。

| 读取方法 | 等待后的 C# 类型 | 对应写入 |
| --- | --- | --- |
| ReadBoolAsync | bool | WriteAsync |
| ReadSByteAsync | sbyte | WriteAsync |
| ReadInt16Async / ReadUInt16Async | short / ushort | WriteAsync |
| ReadInt32Async / ReadUInt32Async | int / uint | WriteAsync |
| ReadInt64Async / ReadUInt64Async | long / ulong | WriteAsync |
| ReadFloatAsync / ReadDoubleAsync | float / double | WriteAsync |
| ReadTimeAsync | TimeSpan | WriteAsync，先核对协议时间单位 |
| ReadTimeOfDayAsync / ReadLTimeAsync | TimeSpan | WriteTimeOfDayAsync / WriteLTimeAsync |
| ReadDateAsync / ReadDateTimeAsync | DateTimeOffset | WriteDateAsync / WriteDateTimeAsync |
| ReadStringAsync / ReadWStringAsync | string，需长度 | WriteStringAsync / WriteWStringAsync |
| ReadByteArrayAsync | byte[]，需长度 | WriteByteArrayAsync |

单字节可用 `await plc.ReadAsync(Tag.Byte(address), token)`。不要凭方法名猜测协议支持。多个设备协议相同也可能有不同字节序、字符串格式和点位权限。

### 按协议找完整入口

| 协议 | 示例与优先检查项 |
| --- | --- |
| [Modbus TCP](protocol-console.md#modbus-tcp) | 主机、端口、站号、映射配置、寄存器偏移和字序 |
| [Modbus RTU](protocol-console.md#modbus-rtu) | 串口、波特率、校验、停止位、站号及串口占用 |
| [S7](protocol-console.md#siemens-s7) | CPU、机架、槽位、DB 偏移与访问权限 |
| [MC 3E](protocol-console.md#mitsubishi-mc-3e) | 设备区、地址进制、字与位访问 |
| [ADS](protocols.md#ads-控制台实战) | 路由、AMS Net ID、运行时端口、符号及数组长度 |
| [OPC UA](protocol-console.md#opc-ua) | 端点、证书信任、NodeId 与实际类型 |
| [MQTT](protocol-console.md#mqtt) | Broker、主题、客户端标识、首次消息与保留值 |
| [Redis](protocol-console.md#redis) | 数据库编号、Key、编码和缺失值 |

### 如何验证代码

在仓库根目录执行 `powershell -NoProfile -File ./tools/Test-DocExamples.ps1`。脚本在临时目录创建项目，编译本页全部 C# 代码块、8 个协议控制台示例、采集手册的 3 个组合及[十批手册示例](api/README.md#验证和维护)，不运行示例。单台窗体用字段声明代替设计器，多设备窗体包含实际 Designer 文件。构建需要可用的 .NET SDK 和依赖包。新增完整控制台示例时，沿用代码块前的 HTML 注释，填写唯一项目名和引用模块名。
