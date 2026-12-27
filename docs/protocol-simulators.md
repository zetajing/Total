# 本地虚拟协议服务

Demo 的 **调试与维护 → 虚拟 PLC** 提供三个页签：已有的 Siemens S7（Snap7 Server）、Modbus TCP 和 OPC UA。Modbus/OPC UA 通过 `InduLink.Simulation` 类库实现真实协议服务，其他进程的客户端也可以连接。

## 从 Demo 使用

1. 选择 Modbus TCP 或 OPC UA 页签。默认设置只接受本机连接。
2. 在点位表中设置地址、类型、初值、变化方式和步长，或点击“导入配置”。
3. 点击“启动服务”，选中需要读取的点位，点击“在客户端打开”。对应客户端页会预填实际端点、站号、类型和地址，再点击连接及读取。
4. 选中点位，在“选中点位的新值”输入数值并应用；客户端写入后的值也会显示在“当前值”中。
5. 点击“停止”释放端口；再次启动会恢复配置中的初值。关闭 Demo 时会清理全部虚拟服务。

运行期间点位结构与服务设置锁定；调整地址/类型需要先停止服务。配置导出保存设置和初值，不保存当前运行值。已有 S7 的使用方式见 [Snap7 Server 文档](snap7-server.md)。

“在客户端打开”用于 Modbus TCP / OPC UA，Modbus 自动选择 Generic Modbus Profile，OPC UA 使用选中变量的完整 NodeId。该操作只传递参数，不自动连接或写入；若目标客户端正在连接或已经连接，会提示先断开，避免覆盖现有会话。

## 故障模拟

进入 **调试与维护 → 虚拟 PLC**，启动 Siemens S7、Modbus TCP 或 OPC UA 服务，使用 **故障模拟**。所有故障默认关闭，按模拟器实例隔离。导出 JSON 不包含故障设置，停止服务再启动时清空设置和计数。S7 的本机进程及端口配置见 [Snap7 Server](snap7-server.md)。

### S7 与 OPC UA 请求故障

点击“应用设置”启用固定延迟与随机增加（各 0～60000 ms）、超时和设备异常概率（合计不超过 100%）。概率命中时不执行请求。单次读故障优先于概率，后台轮询也可能消耗一次故障。清除故障可停止周期重启并恢复监听。

| 操作 | S7 | OPC UA |
| --- | --- | --- |
| 超时 | 不回包 | 返回服务错误 BadTimeout，需测试实际等待时可将延迟设为大于客户端超时 |
| 断开连接 | 关闭请求连接 | 关闭发起读取的会话 |
| 结果不完整 | S7 数据区少一个字节 | 读结果少一项 |
| 数据异常 | 翻转首个数据字节的最低位 | 改变第一个匹配变量的返回值，原始内存保持不变 |
| 设备故障 | 返回资源异常 | 返回 BadDeviceFailure |
| 指定读取故障 | 填 DB1 字节偏移，影响覆盖该字节的整个请求 | 填点位表中的完整地址，例如 ns=2;s=Demo/Temperature，仅该项返回 BadNoCommunication |
| 写后无成功确认 | DB1 已写入，丢弃响应 | 节点已写入，返回 BadTimeout，仍有协议响应 |

OPC UA 只处理模拟节点的 Value 读写，浏览、建连及订阅采样不消耗单次故障。S7 只处理标准读写变量请求。两种服务均可用 `Faults.Configure(delayMs: 50, jitterMs: 10)`、`Faults.SetNextReadFault(SimulationReadFault.Timeout)` 和 `Faults.DropNextWriteReply()`。使用 SDK 清除时调用 `Faults.Clear()`，另用 `SetBadReadByte(null)` 或 `SetBadReadNode(null)` 关闭指定位置故障。

### 断线、恢复与重启

| 操作 | 客户端连接 | 模拟点位 |
| --- | --- | --- |
| 模拟断线 | 关闭监听，断开全部客户端 | 保留当前值，暂停递增和切换 |
| 恢复连接 | 恢复原端口，客户端需要重连 | 从保留值继续变化 |
| 立即重启 | 断开客户端并重开原端口 | 已配置点位恢复初值 |
| 周期重启 | 输入 2～86400 秒并点“应用设置”，0 关闭 | 每次按立即重启处理 |
| 清除故障 | 停止周期重启，离线时尝试恢复监听 | 保留当前值，清除持续和单次故障及计数 |

周期重启由 Demo 定时执行，切换到客户端页面后仍然有效。手动断线期间周期暂停。端口被占用导致恢复失败时会保持离线，释放端口后可再次恢复。单独模拟断线或重启会保留故障设置。使用多个实例测试同时掉线时，每台模拟器应使用不同的监听端口。

### Modbus TCP 请求故障

持续设置需点击 **应用设置**。单次按钮立即生效，无需再次应用。查看页面上的“当前值”或调用本地 `ReadValues()` 不消耗故障。

| 设置 | 网络请求的实际行为 |
| --- | --- |
| 延迟、随机增加 | 各 0～60000 ms。处理前等待固定时间，再加上 0 到随机上限的毫秒数。延迟长于客户端超时时间时，客户端可能先超时，写请求仍可能随后执行。 |
| 超时概率 | 不执行且不回包，保持连接。设为 100% 可模拟连续超时或长期无响应。 |
| 异常概率 | 不执行，返回 04 设备故障。两项概率均为整数百分比，合计不超过 100%。 |
| 故障读地址 | 填入一个地址，如 `HR2`。包含该地址的整个读块返回 02，其他读块正常。留空关闭。 |
| 下一次读取超时 / 断开连接 | 仅丢弃该次读响应，或在收到读请求后关闭发起请求的连接。 |
| 下一次读取长度不足 / 数据异常 | 返回少 1 字节的完整短响应，或翻转第一个数据字节的最低位。模拟内存保持不变。 |
| 下一次写入丢确认 | 写入成功后不发送响应。先在模拟器核对值，再重连读回。切勿根据超时自动重发命令。 |

单次故障以**协议请求**为单位，同一模拟器的所有客户端共享。读故障匹配功能码 01～04，写确认匹配 05、06、15、16、23（十进制）。再次指定单次读故障会替换前一个，读写可分别设置。测试时可先暂停后台轮询，避免轮询抢先触发。先匹配单次故障，再匹配故障读地址，最后抽取概率。延迟独立生效。清除设置不会撤销已开始处理的请求。每个 Modbus TCP 实例最多同时接入 128 个客户端，半帧接收与回包分别限时 10 秒。

### 用 SDK 复现写入丢确认

下例只连接当前进程启动的本机模拟器，端口由系统分配。项目需引用 `InduLink.Simulation`、`InduLink.Runtime` 和 Modbus 模块。

```csharp
using InduLink.Abstractions;
using InduLink.Exceptions;
using InduLink.Protocols.Modbus;
using InduLink.Runtime;
using InduLink.Simulation;

await using var simulator = new ModbusTcpSimulator(new[]
{
    new SimulationPoint("HR0", DataType.Int16, "7")
}, port: 0);
await simulator.StartAsync();
using var client = ModbusTcpClient.Create("127.0.0.1", port: simulator.Port,
    deviceProfile: ModbusDeviceProfiles.Generic);
await client.ConnectAsync();

simulator.Faults.DropNextWriteReply();
var write = new WriteRequest(client.DeviceId, "HR0", DataType.Int16, (short)42,
    timeout: TimeSpan.FromSeconds(1));
try
{
    await client.WriteAsync(write, CancellationToken.None);
}
catch (InduLinkWriteUncertainException)
{
    // 客户端没有收到确认。此处只重连读回，不再发写命令。
    await client.DisconnectAsync();
    await client.ConnectAsync();
    Console.WriteLine(await client.ReadInt16Async("HR0")); // 42
}
```

调用 `simulator.Faults.Configure(delayMs: 30, jitterMs: 20, badReadAddress: "HR2")` 可替换持续设置。
`simulator.Faults.SetNextReadFault(ModbusReadFault.Timeout)` 安排一次读超时，
`simulator.Faults.Clear()` 清除请求故障，`Count` 和 `LastFault` 可查看已注入次数及最近一次原因。
两种服务均可调用 `SimulateDisconnectAsync()`、`RestoreConnectionAsync()` 和 `RestartAsync()`。
模拟断线时 `IsRunning` 和 `IsOffline` 均为 true。

## Modbus TCP

默认监听 `127.0.0.1:1502`，站号 `1`。客户端设备类型选择 **Generic Modbus**（配置键 `generic-modbus`），无需套用 PLC 品牌地址映射。

| 区域 | 零基地址示例 | 类型与权限 |
| --- | --- | --- |
| 线圈 | `C0` | Bool，客户端可读写 |
| 离散输入 | `DI0` | Bool，客户端只读 |
| 保持寄存器 | `HR0` | 数值，客户端可读写 |
| 输入寄存器 | `IR0` | 数值，客户端只读 |

也支持 `00001/10001/40001/30001` 等一基引用地址，分别对应上述零号位置。表中的地址不能在同一存储区域内重叠；例如 `HR0` 的 Int32 占用两个寄存器，下一点必须从 `HR2` 开始。

支持 Int16、UInt16、Int32、UInt32、Float、Double。每个寄存器使用大端字节序，多寄存器使用高字在前；Float 占两个寄存器，Double 占四个。输入区域可通过模拟器界面修改，协议侧维持只读。未配置的内存位置初始为零，完整内存区域为 0–65535；重启重置已配置点位。

客户端请求跨出完整内存范围时返回 `0x02 IllegalDataAddress`。停止时先关闭监听并等待接收循环退出，再清理全部已接受的连接，避免停止边界的新连接遗漏释放。

示例点位：`C0=true`、`DI0=false`（周期切换）、`HR0=100`（Int16 递增）、`HR2=12.5`（Float）、`IR0=42`（UInt16）。

## OPC UA

默认 Endpoint 为 `opc.tcp://localhost:4840/InduLinkSimulator`。`localhost` 实际绑定 `127.0.0.1`；如需选择其他监听接口，填写该接口的数字 IP 地址。这个处理避免协议栈把 DNS 主机名解释为全接口监听，相关实现可见 [当前引用版本的 OPC Foundation TCP Listener 源码](https://github.com/OPCFoundation/UA-.NETStandard/blob/2a7346e7d74f42b8c4f04223eb020e33d2c7edb4/Stack/Opc.Ua.Core/Stack/Tcp/TcpTransportListener.cs#L544)。

节点位于 Objects 下，命名空间 URI 为 `urn:indulink:simulator:points`，索引为 `2`。配置可填写完整 `ns=2;s=Demo/Temperature`，或填写 `Demo/Temperature` 后通过 `GetNodeId(...)` 获取客户端地址；字符串标识区分大小写。

节点支持 Bool、Int16、UInt16、Int32、UInt32、Float、Double、String，可浏览、读写、原生订阅。默认节点为：

| NodeId | 类型 | 初值 |
| --- | --- | --- |
| `ns=2;s=Demo/Running` | Bool | true |
| `ns=2;s=Demo/Counter` | Int32 | 0，每周期递增 1 |
| `ns=2;s=Demo/Temperature` | Float | 23.5 |
| `ns=2;s=Demo/Status` | String | Ready |

默认使用无加密、匿名连接，客户端“安全连接”也应关闭。勾选“加密连接”时只提供 Basic256Sha256 / SignAndEncrypt，客户端和服务端都需要显式信任对方应用证书：

- 服务端 PKI：`%LocalAppData%/InduLink/simulation/opcua/pki`；客户端默认 PKI：`%LocalAppData%/InduLink/pki`。界面的“证书目录”可为不同实例选择独立目录。
- 将服务端 `own/certs` 的 `.der` 公共证书复制到客户端 `trusted/certs`。
- 将客户端 `own/certs` 的 `.der` 公共证书复制到服务端 `trusted/certs`。
- 初次安全连接会创建客户端证书；完成复制后重启虚拟服务并重新连接客户端。不复制 `own/private` 中的私钥。
- 类库调用可通过 `certificateStoreDirectory` 隔离不同实例的 PKI。

## 点位变化

- **固定值：**保留初值、界面设值或客户端写入后的值。
- **递增：**每个周期将当前数值加上步长，支持负数步长；整数点位要求整数步长。
- **周期切换：**每个周期取反，仅用于 Bool。

默认周期为 1000 ms，最小为 20 ms。初值和界面写入数值使用小数点（例如 `12.5`），Bool 使用 `true/false`。超出类型范围或产生非有限浮点数时保留最后有效值，并在状态栏给出错误；周期变化仍可能覆盖用户刚写入的值，持续手动测试可改用“固定值”。

## 配置文件

“导入/导出配置”使用独立 JSON 文件，避免和生产设备配置混用。下面是一份可导入 Modbus 页面的最小示例：

```json
{
  "Protocol": "modbus-tcp",
  "Address": "127.0.0.1",
  "Port": 1502,
  "SlaveId": 1,
  "IntervalMilliseconds": 1000,
  "Points": [
    { "Address": "C0", "DataType": "Bool", "InitialValue": "true", "Behavior": "Fixed", "Step": 1 },
    { "Address": "HR0", "DataType": "Int32", "InitialValue": "0", "Behavior": "Increment", "Step": 1 }
  ]
}
```

OPC UA 配置使用 `"Protocol": "opcua"`、`"Endpoint": "opc.tcp://localhost:4840/InduLinkSimulator"` 和 `"UseSecurity": false`。不匹配当前页面的协议配置会被拒绝。

## 在自己的程序中运行

引用 `InduLink.Simulation/InduLink.Simulation.csproj`，通过异步生命周期使用服务。省略地址和端口时采用上述默认值：

```csharp
using InduLink.Abstractions;
using InduLink.Simulation;

await using var modbus = new ModbusTcpSimulator(new[]
{
    new SimulationPoint("C0", DataType.Bool, "true"),
    new SimulationPoint("HR0", DataType.Float, "12.5"),
});
await modbus.StartAsync();
modbus.SetValue("HR0", "31.25");

await using var opcua = new OpcUaSimulator(new[]
{
    new SimulationPoint("Demo/Counter", DataType.Int32, "0", SimulationBehavior.Increment),
});
await opcua.StartAsync();
Console.WriteLine(opcua.GetNodeId("Demo/Counter")); // ns=2;s=Demo/Counter
Console.ReadLine();
```

`ReadValues()` 返回点位当前快照；`StopAsync()` 允许再次启动，`DisposeAsync()` 释放服务后禁止重新启动。端口冲突、非法初值、重叠地址或非法变化方式不会被报告为启动成功。

## 本机稳定性与异常压力测试

以下命令在 Windows 仓库根目录执行。测试自行分配回环端口，使用独立的模拟 DB1、寄存器和 OPC UA 临时证书目录，无需现场 PLC。先生成本项目的 x86 子进程。

```powershell
dotnet publish InduLinkDemo.Snap7Server -c Release -r win-x86 --self-contained true -o artifacts/snap7
$env:INDULINK_TEST_SNAP7_SERVER = "$PWD/artifacts/snap7/InduLinkDemo.Snap7Server.exe"
```

持续测试需要显式选择方法。每个协议建立两条独立连接，分别写入正数和负数并立即检查读回值及数据质量。每个循环结束后等待 10 ms。运行时间支持 1～1440 分钟，默认为 30 分钟。

```powershell
$env:INDULINK_SOAK_MINUTES = "30"
$env:INDULINK_SOAK_RECONNECT = "0"
dotnet test InduLink.Tests -c Release --filter "FullyQualifiedName=InduLink.Tests.SimulatorSoakTests.RunThreeProtocolSoak" --logger "console;verbosity=normal"
```

将 `INDULINK_SOAK_RECONNECT` 设为 `1` 后重新执行可加入 0～5 ms 随机延迟，每个客户端每 2000 次在写入确认后主动断开，重新连接并读回。不会因超时自动重发写入。每 30 秒输出一次累计成功的写读对数（依次为 S7、Modbus TCP、OPC UA 各两列），以及测试进程的私有字节数、托管堆估算字节数、句柄与线程数量。Snap7 子进程的资源需要单独观察。建议保留原始日志，对照预热后和结束前的数据，关注持续增长和读写停滞。

异常测试可按场景分别调整轮数（1～500）。断线测试每轮使用 16 个 TCP 连接，其中一个只发送首字节，另 15 个在服务关闭时接入。并发读测试每轮由六个客户端竞争一次故障，随后校验下一批结果。OPC UA 延迟测试在 60 秒延迟期间关闭服务，交替验证恢复和重启后的数据。

```powershell
$env:INDULINK_PRESSURE_ROUNDS = "100"
dotnet test InduLink.Tests -c Release --filter "FullyQualifiedName~RepeatedDisconnectCloses|FullyQualifiedName~SingleFaultIsConsumedOnceAcrossClients"
$env:INDULINK_PRESSURE_ROUNDS = "10"
dotnet test InduLink.Tests -c Release --filter "FullyQualifiedName~OpcUaShutdownInterruptsDelayedReads"
Remove-Item Env:INDULINK_PRESSURE_ROUNDS, Env:INDULINK_SOAK_MINUTES, Env:INDULINK_SOAK_RECONNECT, Env:INDULINK_TEST_SNAP7_SERVER
```

## 自动化回归

```powershell
dotnet test InduLink.Tests/InduLink.Tests.csproj -c Release --filter 'TestCategory=SimulatorIntegration'
dotnet test InduLink.Demo.Tests/InduLink.Demo.Tests.csproj -c Release --filter 'FullyQualifiedName~VirtualProtocolUiTests'
```

协议回归覆盖四类 Modbus 区域与多寄存器类型、客户端写入、周期变化、重启/端口释放、OPC UA 浏览/大小写/写入/订阅、双向证书信任、端口冲突与取消后的再次启动。WPF 回归通过实际界面控件启动服务、应用新值并使用 SDK 客户端读回，再验证停止和窗口清理路径。两组均纳入已有 SDK/Windows CI 作业。

这些服务用于通信与数据模拟；点位变化由定时器生成，不执行 PLC 用户程序。本轮新增范围为 Modbus TCP 和 OPC UA，MC 保持跳过。
