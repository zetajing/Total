# 架构与配置

本文是 SDK 使用者和维护者共用的当前架构说明：先说明如何选择入口，再说明程序集边界、配置模型、轮询和可扩展平台。

## 使用路线

- 只连接一种 PLC：引用对应协议程序集，直接创建 `Options + Client`。
- 配置驱动、多设备运行：引用 `InduLink`，使用 `InduLinkSdk`、`InduLinkDeviceHost`。
- 只做 MES JSON：引用 `InduLink.Mes.Http`。
- 原始 TCP 收发引用 `InduLink.Transport`。使用 SocketBridgeClient 或
  TcpSocketServerHost 时引用 `InduLink.Protocols.Socket`。
- 升级需重新编译应用并部署新依赖。公共命名空间保持原样。手工引用 DLL 时补上
  `InduLink.Core`，需要宿主的应用显式引用 Runtime。普通 MQTT 和 Web 客户端无需引用 Runtime。
- 使用 `MqttTagGatewayBridge` 或 `InduLinkWebGateway` 时，引用 `InduLink.Gateway` 并重新编译。
  两个网关保留原命名空间。聚合入口已引入网关，手工部署 DLL 时须同步部署 Web、MQTT、
  Runtime 及各自的依赖。
- 需要历史数据：业务层依赖 `IInduLinkHistoryStore`，数据库选择只放在创建入口。

SDK 类库当前目标框架为 `net8.0`，WPF/WinForms 应用目标框架为 `net8.0-windows`，Snap7Server 为 x86 的 `net8.0` 控制台项目。快捷扩展、Tag 和轮询位于 `InduLink.Runtime`；配置位于 `InduLink.Runtime.Configuration`；存储公共类型位于 `InduLink.Storage`。

## 程序集边界

| 程序集 | 责任 |
| --- | --- |
| `InduLink.Abstractions` | 客户端契约、请求/返回模型、枚举、能力、日志、诊断和异常 |
| `InduLink.Core` | 客户端基类、轮询、点位、协议注册表、设备配置模型、快捷扩展 |
| `InduLink.Runtime` | DeviceHost、配置文件序列化、TagTable、网关 |
| `InduLink.Protocols.Socket` | 工业 Socket 适配器和服务端宿主 |
| `InduLink.Transport` | TCP 客户端/服务端、会话、分帧、原始 Socket |
| `InduLink.Protocols.Common` | 寄存器、文本编解码等协议共享实现 |
| `InduLink.Protocols.*` | 各协议的 Options、地址解析、连接和读写实现 |
| `InduLink.Mes.Http` | 开放式 MES HTTP JSON 发送和接收 |
| `InduLink.Web` | HTTP/HTTPS、WebSocket 客户端/服务端 |
| `InduLink.Gateway` | 工业 WebAPI 与 MQTT 点表桥接 |
| `InduLink.FileTransfer.Ftp` | FTP/FTPS 文件客户端 |
| `InduLink.Storage` | 历史存储契约、SQL Server、缓冲记录器和 CSV |
| `InduLink.Storage.MySql` | MySQL 8.0+ 历史存储提供程序 |
| `InduLink.Simulation` | 可选 Modbus TCP / OPC UA 虚拟服务、模拟点位和周期变化，供 Demo 与回归共用 |
| `InduLink` | 引用全部内置模块并提供默认注册表 |

这是一次有意的破坏性模块化升级。旧 `SimpleClient`、`InduLinkClientFactory`、`InduLinkDeployment` 和旧配置兼容层已删除，不提供类型转发或旧 JSON 自动迁移。

## 配置驱动运行

可将本节两份 JSON 与[设备宿主完整程序](sdk-recipes.md#设备宿主)配套使用。程序按命令行指定的点名检查缓存，并在退出时等待宿主停止。

```csharp
var sdk = InduLinkSdk.CreateDefault();
var config = sdk.LoadConfiguration("Config/devices.json");
var validation = config.Validate("Config", sdk.Protocols);

if (!validation.IsValid)
{
    foreach (var error in validation.Errors)
        Console.WriteLine(error);
    return;
}

using (var host = sdk.CreateDeviceHost(config, "Config"))
{
    host.ValuesReceived += (sender, e) =>
    {
        foreach (var value in e.Values)
            Console.WriteLine(value.Address + " = " + value.Value);
    };

    await host.StartAsync();
    Console.ReadLine();
    await host.StopAsync();
}
```

`devices.json` 的公共字段、运行参数和协议参数严格分离：

```json
{
  "devices": [
    {
      "name": "plc1",
      "protocol": "modbus-tcp",
      "deviceId": "plc1",
      "pointsFile": "points/plc1.json",
      "enabled": true,
      "runtime": {
        "pollingIntervalMilliseconds": 1000,
        "reconnectDelayMilliseconds": 3000,
        "operationTimeoutMilliseconds": 5000,
        "reportOnChangeOnly": false
      },
      "settings": {
        "host": "127.0.0.1",
        "port": 502,
        "slaveId": 1,
        "deviceProfile": "inovance-easyplc",
        "connectTimeoutMilliseconds": 3000
      }
    }
  ]
}
```

配置注册表只接受 canonical 小写协议键：`modbus-tcp`、`modbus-rtu`、`siemens-s7`、`mitsubishi-mc`、`ads`、`opc-ua`、`mqtt`、`redis`。未知协议、旧别名、空 `settings`、类型不匹配和 Provider 字段错误在解析或离线校验阶段暴露。

点位文件保持独立：

```json
{
  "tags": [
    { "name": "Speed", "address": "D100", "type": "Int16" },
    { "name": "Running", "address": "M10", "type": "Bool" }
  ]
}
```

配置客户端和托管设备都可按业务点位名称选择批量读取，无需在业务代码中重复设备地址：

```csharp
// host 已启动，Speed 和 Running 是点位表中的 name。
var device = host.Get("plc1");
var values = await device.ReadManyAsync("Speed", "Running");
short speed = values.GetByName<short>("Speed");
bool running = values.GetByName<bool>("Running");

// 带取消令牌时传入名称集合；所有名称会在发请求前校验。
var selected = await device.ReadManyAsync(new[] { "Speed", "Running" }, cancellationToken);
if (!selected.TryGetByName<short>("Speed", out var latestSpeed))
    Console.WriteLine("Speed 本次没有可用值，请查看 selected.Values 中的质量和错误。");
```

名称匹配不区分大小写，重复选择只读取一次，保留首次出现的顺序。便捷重载至少指定两个名称；只选一个名称并需要批量结果时，可使用集合与取消令牌重载。无参数的 `ReadManyAsync()` 仍读取整个点位表。`GetByName<T>` 在名称不存在、数据质量不为 Good 或类型转换失败时抛出异常；`TryGetByName<T>` 对这些情况返回 false，原始质量、时间和错误保留在 `Values` 中。已有 `Get<T>(string address)` 继续按设备地址取值。

## 轮询和生命周期

`PollingScheduler` 将同一设备/同一客户端的订阅放入一个 Worker：

1. 合并同一轮到期订阅的重复点位。
2. 协议实现 `IBatchOperationPlanner` 时，先生成 `BatchSplitPlan`。
3. 按计划组调用 `ReadManyAsync`；没有 planner 时按能力中的 `MaxReadItems` 保守拆分。
4. 批次独立容错，失败批次返回 `QualityStatus.Bad`，不阻断其他批次。
5. 按订阅原始点位顺序上报，并隔离回调异常。

订阅会拒绝不支持订阅的协议、低于推荐最小周期的请求、DeviceId 不匹配和同一 DeviceId 绑定不同客户端实例。最后一个订阅移除后 Worker 退出；`Dispose` 会等待活动和退役 Worker。

客户端操作超时或外部取消后，如果协议核心任务仍未真正退出，它会继续独占连接，防止下一请求与旧请求并发复用同一 PLC 连接。自定义协议若完全忽略取消，后续请求和同步释放可能等待底层 I/O 结束，这是连接安全边界。

## 可扩展平台

### 能力模型

```csharp
var capabilities = client.GetCapabilities();
```

`ProtocolCapabilities` 描述批量读写、优化批量、位地址、字符串、ByteArray、原始传输、连接诊断、最大批量数量、最大地址跨度、PDU 限制、推荐轮询周期和默认超时。`InduLinkClientBase` 提供默认能力，第三方客户端可实现 `IProtocolCapabilityProvider` 覆盖它。

### 地址和批量模型

平台类型包括 `IInduLinkAddress`、`ModbusAddress`、`S7Address`、`McAddress`、`BatchReadOptions`、`BatchWriteOptions`、`BatchSplitPlan`、`IBatchOperationPlanner` 和 `BatchPlanDiagnostics`。对外仍可使用字符串地址，协议内部优先使用强类型解析。

Modbus、S7、MC 已建立读取拆批计划。S7/MC 的 `ReadManyCoreAsync` 已将同一存储区内的连续点位合并为协议级读取：S7 一次读取共享字节区，MC 一次读取连续字/位设备，再按原始请求分别解码。planner 负责物理边界，客户端负责实际报文和结果映射。

### 自定义协议

```csharp
var registry = new InduLinkProtocolRegistry()
    .Register(new MyProtocolProvider());

var sdk = new InduLinkSdk(registry, logger);
```

自定义 `Settings` 实现 `IProtocolSettings`，Provider 继承 `InduLinkProtocolProvider<TSettings>`。注册表要求 canonical 小写键，拒绝重复键，并在创建客户端前检查 Settings 类型。

## 当前限制和验证边界

- 当前 SDK 类库目标为 `net8.0`，WPF/WinForms 应用目标为 `net8.0-windows`；尚未发布独立 NuGet 包。
- 密码仍由应用配置提供，生产部署应接入 Windows 凭据管理器、DPAPI 或其他受保护来源。
- S7/MC 已完成连续区单报文批量读取；跨边界、断线恢复和真实设备行为仍需仿真/现场验收。
- OPC UA 客户端已使用底层库异步 API，并默认拒绝未受信证书；证书签发、信任链和真实 Server 互操作仍需集成验收。
- SQL Server/MySQL 真实服务器集成测试不在默认离线测试内。
- SDK 不替代急停、联锁和现场安全回路。

更详细的可靠性和验证记录见 [工程记录](engineering-notes.md)；数据库边界见 [历史存储](storage.md)。

## 宿主与实时样本

DeviceHost 接管支持 IHostedReconnectClient 的 MQTT 客户端后，统一由宿主发起断线重连。
独立 MQTT 客户端仍使用 AutoReconnect。宿主停止超时后，后台清理继续进行。
清理完成前 StartAsync 会明确报错，清理失败时应先重试 StopAsync。

~~~csharp
// 使用当前订阅收到的最近有效样本，不额外读取 PLC。
var device = host.Get("PLC01");
if (device.TryGetFresh<short>("Speed", TimeSpan.FromSeconds(1), out var speed))
{
    UpdateDisplay(speed);
}
~~~

名称按点表匹配，值类型必须一致。接收时遇到未来时间戳或异常质量会清除该点旧值，
直到收到新的正常样本才重新有效。读取时同时检查时间戳和接收后的单调计时，
初始传输耗时计入有效期。断线或超过有效期均返回 false。只在变化时通知的订阅可能因数值长期不变而过期。
显示持续新鲜度时使用周期上报。事件处理器逐个隔离异常，耗时业务仍须自行移出回调。

### 按需共享刷新

只在允许使用缓存的显示场景调用以下接口。max_age 必须大于零，返回类型须匹配点位。

~~~csharp
var speed = await device.ReadCachedOrRefreshAsync<short>(
    "Speed", TimeSpan.FromSeconds(1), token);
~~~

同一连接的同一点位只发起一次并发刷新。某个页面取消等待不影响其他页面。
等待期间若收到订阅通知，以通知为准，质量异常不会被迟到读取覆盖。
每个调用方分别检查自己的有效期。失效或类型不匹配会抛出异常。
刷新不会生成额外订阅事件。需主动请求设备时继续使用 ReadAsync。

### 设备状态

界面通过 device.GetMonitoringSnapshot().State 获取设备运行状态。判定顺序如下。

- Stopped 表示宿主未启动或已停止。
- Connecting 和 Reconnecting 覆盖建立连接及恢复订阅阶段。排队等候重连时仍显示原状态。
- Faulted 表示驱动报告故障。Offline 表示驱动未连接。
- Degraded 表示连接已建立但缺少订阅或仍有宿主错误。
- Online 表示已连接并已建立订阅。点位是否有效请另用 TryGetFresh 判断。

## 超时与批量写入

公共基类的 ReadAsync、WriteAsync、ReadManyAsync 和 WriteManyAsync 现在把等锁耗时计入
操作预算。单点使用显式 Timeout 或设备默认值。批次外层预算仍取默认值与显式超时的最大值，
不保证合并读取时每个点位各自的截止时间。排队过期读取返回 Bad，写入抛出
InduLinkQueueTimeoutException，代表尚未调用驱动。驱动收到写入后若失去确认，
InduLinkWriteUncertainException 必须按结果未知处理。

ADS 结构体与数组、S7 数据块、Redis 和 MQTT 键值接口共用设备的操作预算。
专用读取无法返回 Bad 样本时抛出超时异常。RTU 原始帧的 01 到 04 功能码按读取处理，
其余功能码在失去确认时按可能写入处理。订阅管理操作不视作设备写入。
S7 原地填充已有对象的 ReadDbClassAsync 重载会等驱动退出再返回，
防止调用方重新使用对象时仍被后台修改。若驱动忽略取消，等待可能超过预算。
需要及时结束等待时应使用返回新对象的重载。

基类默认逐项执行的批量读写会在调用驱动前后检查取消状态。单项读取超时后，
迟到的结果标记为 Bad，批次仍有预算时继续下一项。写入超时后停止下发后续项，
已发出的写入不能撤回。协议自行实现的合并报文不具备逐项取消能力。

需要逐项结果时调用 await client.WriteWithResultsAsync(requests, token)。
方法先核对设备和非空地址，再按顺序逐项调用 WriteAsync。每项独立计时和加锁，
其他客户端调用可能穿插。首项异常后停止，剩余项标记 NotExecuted。
Succeeded 表示收到成功结果，Failed 表示地址或转换错误，Unknown 表示需对账，
Cancelled 表示在发起该项前取消。没有自动重放。需要协议原生批量性能时保留 WriteManyAsync。

诊断快照增加 WaitingOperations 和 QueueTimeoutCount。前者用于观察设备是否积压请求，
后者是 TimeoutCount 的子集，统计尚未发送到驱动的超时次数。
这两个指标只覆盖客户端基类公共单点及批量读写入口。

客户端基类的 `GetDiagnosticSnapshot().MostRecentFailure` 保留最近一次计入
`FailedOperations` 的失败摘要。首次失败前为 null，成功后仍保留，客户端重建后清空。
`OccurredUtc` 是记录失败的 UTC 时间，`ElapsedMilliseconds` 是该次操作耗时。
`IsQueueTimeout` 为 true 表示请求尚未发往设备。当前状态仍看健康快照，
不要用历史故障判断设备是否在线。部分点位异常但计为成功的批次不会覆盖这条摘要。

## 设备监控与慢消费者

实时显示或趋势图可以单独打开异步数据流。下面的消费方法在自己的任务中运行。
应在设备开始采集之前打开流。取消 token 可结束等待，using 负责解除订阅。

~~~csharp
var device = host.Get("PLC01");
const int CAPACITY = 16;
using var stream = device.OpenValueStream(CAPACITY);
await foreach (var batch in stream.ReadAllAsync(token))
{
    // 原生通知可能只包含本次变化的点位，按同一批次的 Tags 和 Values 配对。
    for (int i = 0; i < batch.Values.Count; i++)
    {
        Console.WriteLine($"{batch.Tags[i].Name} = {batch.Values[i].Value}");
    }
}
~~~

每个流按批次限容，满时淘汰最早的待处理批次。分别查看 PendingBatches 和 DroppedBatches。
流之间不争抢样本。设备停止、重启及重连时流保留，队列内可能有旧样本，显示前需核对时间和质量。
释放流或宿主后，已缓冲批次仍可排空。已有 ValuesReceived 事件仍同步执行。
必须完整保留的生产事件不能使用允许跳帧的流，参见 [本地持久化队列](storage.md)。

GetMonitoringSnapshot() 汇总连接、订阅、重连尝试、收到批次、最近收到时间、
活动流数及累计淘汰批次。淘汰数按消费者统计，同一批可被多个流分别淘汰。
LastReceivedUtc 为本机收到通知的时间，变化订阅长期无新值不代表断线。
Communication 包含读写排队、超时等统计。设备重新加载时重新累计。
