# InduLink

面向工业现场的 .NET 8 通信 SDK，统一封装 PLC、工业协议、MES、网络服务和历史存储。SDK 将公共契约、运行时、传输、协议、存储拆成独立程序集；应用可以只引用需要的模块，也可以引用 `InduLink` 聚合入口。

## 下载与中文使用手册

试用新功能可下载[开发预览版 dev-latest](https://github.com/zetajing/Total/releases/tag/dev-latest)。仅 master 分支推送并通过测试和打包校验后才会更新。请记录发布页上的提交号并校验附件。

以下下载指向[最新正式版](https://github.com/zetajing/Total/releases/latest)。开发分支可能包含尚未发布的功能。维护已有设备时，可从[历史版本](https://github.com/zetajing/Total/releases)选择与现场一致的版本。

[下载完整中文文档](https://github.com/zetajing/Total/releases/latest/download/Documentation.zip) · [SHA-256 校验清单](https://github.com/zetajing/Total/releases/latest/download/SHA256.txt) · [版本记录](CHANGELOG.md) · [发布与校验指南](docs/releasing.md)

| 我想做什么 | 下载或阅读 | 使用说明 |
| --- | --- | --- |
| 在现有项目中引用 DLL | **[下载 DLL.zip](https://github.com/zetajing/Total/releases/latest/download/DLL.zip)** | 解压后按[导入说明](tools/DLL-README.md)引用所需模块的 `InduLink.props`。 |
| 运行或修改 WinForms 示例 | **[下载 WinForms.zip](https://github.com/zetajing/Total/releases/latest/download/WinForms.zip)** | 含 25 个独立示例包、项目源码、依赖 DLL、已编译的 EXE 和中文手册。参见[示例选择表](samples/README.md)。 |
| 按场景学习通信开发 | **[中文使用手册](docs/api/device-guide/README.md)** | 覆盖 PLC 监控、边沿事件、原生订阅、串口、诊断、多设备、WebSocket 和 MQTT。另见 [TCP 双端联调](docs/api/tcp-messages.md)。 |
| 查询方法和复制代码 | **[完整 API 手册](docs/api/README.md)** | 按程序集查找 741 个公开方法及构造函数的签名、参数和示例。 |

**首次运行**　解压 WinForms.zip，再解压选中的示例包。在 Windows x64 上安装 .NET 8 桌面运行时，启动 `bin/Release/net8.0-windows` 下的 EXE。修改源码可打开包内的 `.csproj`，或克隆仓库后打开 [InduLink.Samples.sln](samples/InduLink.Samples.sln)。

## 从源码生成发布包

在 Windows x64、PowerShell 7 和 .NET SDK 环境中，从仓库根目录执行以下命令。
每次使用新目录，防止混入旧 DLL。第二步会生成 DLL.zip、WinForms.zip 和 packages 下的独立示例包。

```powershell
$release = "artifacts/InduLink-$(Get-Date -Format yyyyMMdd-HHmmss)"
./tools/Publish-Modules.ps1 -OutputDirectory $release
./tools/Publish-WinForms.ps1 -OutputDirectory $release
./tools/Test-Release.ps1 -OutputDirectory $release
```

第三步校验 SHA-256，解压所有示例、重新编译并检查 SQL Server 本机依赖。
本地构建生成的 `artifacts` 目录默认由 Git 忽略。正式发布时推送与 Directory.Build.props 版本一致的标签，由 GitHub Actions 编译、测试、校验并发布。普通分支提交不会更新正式版。

## 能做什么

| 能力 | 程序集 |
| --- | --- |
| 公共契约、数据值、诊断、异常 | `InduLink.Abstractions` |
| 客户端、点位、轮询、快捷读写 | `InduLink.Core` |
| 配置文件、DeviceHost、TagTable | `InduLink.Runtime` |
| 自定义 Socket 设备适配器 | `InduLink.Protocols.Socket` |
| TCP、分帧、会话、Socket | `InduLink.Transport` |
| Modbus TCP/RTU | `InduLink.Protocols.Modbus` |
| Siemens S7 | `InduLink.Protocols.S7` |
| Mitsubishi MC 3E | `InduLink.Protocols.Mc` |
| TwinCAT ADS | `InduLink.Protocols.Ads` |
| TwinCAT ADS 独立 TCP Router | `InduLink.Protocols.Ads.Router` |
| OPC UA | `InduLink.Protocols.OpcUa` |
| MQTT | `InduLink.Protocols.Mqtt` |
| Redis Key/Value | `InduLink.Protocols.Redis` |
| 开放式 MES HTTP JSON | `InduLink.Mes.Http` |
| HTTP/HTTPS、WebSocket | `InduLink.Web` |
| WebAPI 点表网关、MQTT 点表桥接 | `InduLink.Gateway` |
| FTP/FTPS | `InduLink.FileTransfer.Ftp` |
| SQL Server 历史存储、缓冲记录、CSV | `InduLink.Storage` |
| MySQL 8.0+ 历史存储 | `InduLink.Storage.MySql` |

协议程序集之间互不引用，也不引用聚合程序集；第三方驱动只由所属模块携带。Redis 是独立的缓存/键值协议，不属于 SQL Server/MySQL 历史存储。

## 快速开始

**[十批开发手册与 API 索引](docs/api/README.md)**　按协议查方法签名、参数、返回值和可复制的调用代码。直接建项目可用[实战程序](docs/api/practice.md)或[多设备 WinForms](docs/api/winforms.md)，现场异常见[故障排查](docs/api/troubleshooting.md)。

想直接复制完整程序，请打开 [SDK 开发手册](docs/sdk-recipes.md)。可按任务选择读写、宿主缓存、TCP、MES 和历史查询，也可查阅[各协议入口](docs/sdk-recipes.md#按协议找完整入口)。

环境要求：Windows、Visual Studio 2022 或 .NET 8 SDK。WPF/WinForms 项目使用 `net8.0-windows`，Snap7Server 使用 x86 目标。

```powershell
dotnet restore Total.sln
dotnet build Total.sln -c Release
dotnet test InduLink.Tests/InduLink.Tests.csproj -c Release
dotnet test InduLink.Demo.Tests/InduLink.Demo.Tests.csproj -c Release
```

### 一台西门子 PLC

只需引用 `InduLink.Protocols.S7` 项目。以下示例从已配置为 REAL 的地址读取一次。

```csharp
using InduLink.Protocols.S7;
using InduLink.Runtime;

// S7-1500 改用 Create1500。请先核对 PLC 地址和 DB 偏移。
await using var plc = SiemensS7Client.Create1200("192.168.1.20");
await plc.ConnectAsync();
float temperature = await plc.ReadFloatAsync("DB1.DBD8");
Console.WriteLine(temperature);
```

两个快捷方法都使用 Rack 0、Slot 1。已有的 `Create(host)` 默认选择 S7-1200，
需要指定机架和槽号时继续用 `Create`，需要调整超时和重试时用 `SiemensS7ClientOptions`。

[连续只读示例](samples/S7QuickStart/Program.cs) 可从仓库根目录运行，参数依次为型号、地址、REAL 点位。

```powershell
dotnet run --project samples/S7QuickStart -- 1500 192.168.1.20 DB1.DBD8
```

先核对[设备设置和地址表](docs/protocol-console.md#siemens-s7)。读取完成后等待一秒再读，
按 Ctrl+C 退出。连接失败或读取异常时程序报错退出，不在后台持续重连。

#### 一次读取多个变量

沿用上面已连接的 `plc`。点位只需添加一次，轮询时重复调用 `points.ReadAsync()`。
下面的地址仅作示例，使用前请核对 PLC 的数据类型和偏移。

```csharp
var points = plc.CreateReadGroup();
points.AddBool("运行中", "DB1.DBX0.0");
points.AddFloat("温度", "DB1.DBD8");

var result = await points.ReadAsync();
bool is_running = result.GetBool("运行中");

// 温度无效时不要把默认值 0 当成实测值。
if (result.TryGetFloat("温度", out float temperature_value))
    Console.WriteLine(temperature_value);
else
    Console.WriteLine("温度不可用");
```

组内名称忽略大小写，重名会在添加时抛出异常。取值时，名称缺失、质量异常或转换失败会让
`GetFloat` 抛出异常，`TryGetFloat` 则返回 `false`。各点的质量和错误信息可在
`result.Values` 查看。一次批量调用可能拆成多次协议请求，不保证所有值来自同一扫描周期。

#### WinForms 单台采集

用 Visual Studio 打开 [S7WinForms.csproj](samples/S7WinForms/S7WinForms.csproj)，
或在仓库根目录运行 `dotnet run --project samples/S7WinForms`。

选择 S7-1200 或 S7-1500，填写 PLC 地址，核对 REAL 点位后点击“连接并采集”。
示例使用 Rack 0、Slot 1，默认点位 DB1.DBD8 仅作示例。每次读取完成后等待一秒。
默认遇到异常会释放客户端并停止。勾选“断线后自动重连”后，连接失败或超时时会清空读数，
等待 5 秒再连接。地址或数据转换错误仍会停止，修正后手动开始。停止按钮可以取消重连等待。
此选项只影响这个只读示例，不改变协议客户端的写入重试设置。

调试时从 [MainForm.cs](samples/S7WinForms/MainForm.cs) 的 StartReading 开始，
在 ReadUntilStoppedAsync 中查看连接和重试，在 ReadConnectedAsync 中查看读数，
在 RequestClose 中查看退出流程。

### 一台 Modbus TCP 设备

```csharp
using InduLink.Protocols.Modbus;
using InduLink.Runtime;

var client = ModbusTcpClient.Create(
    "192.168.1.10",
    slaveId: 1,
    deviceId: "plc1",
    deviceProfile: ModbusDeviceProfiles.InovanceEasyPlc);

await client.UseAsync(async connected =>
{
    var speed = await connected.ReadInt16Async("D100");
    await connected.WriteAsync("D101", (short)(speed + 1));
});
```

需要设置重连、超时、串口校验位或批量上限时，继续使用原有 `*ClientOptions` 构造函数。

配置驱动的多设备程序使用聚合入口：

```csharp
var sdk = InduLinkSdk.CreateDefault(logger);
var config = sdk.LoadConfiguration("Config/devices.json");
var validation = config.Validate(
    Path.GetDirectoryName(Path.GetFullPath("Config/devices.json")),
    sdk.Protocols,
    logger);

if (!validation.IsValid)
    throw new InvalidOperationException(string.Join(Environment.NewLine, validation.Errors));

await using var host = sdk.CreateDeviceHost(config, "Config");
await host.StartAsync();
var value = await host.Get("plc1").ReadAsync("Speed");

// 按业务名称选择多个点位，结果也可以直接按名称取得。
var values = await host.Get("plc1").ReadManyAsync("Speed", "Running");
short speed = values.GetByName<short>("Speed");
bool running = values.GetByName<bool>("Running");
```

协议键固定为 `modbus-tcp`、`modbus-rtu`、`siemens-s7`、`mitsubishi-mc`、`ads`、`opc-ua`、`mqtt` 和 `redis`。设备公共字段、运行参数和协议 `settings` 分离，完整配置约定见 [架构与配置](docs/architecture.md#配置驱动运行)。

## 文档导航

从 [文档总览](docs/README.md) 选择入口：

- [入门、选择引用方式和排错](docs/architecture.md#使用路线)
- [S7 只读采集手册：命名读取、200 ms 周期订阅、缓存和 WinForms](docs/polling.md)
- [协议最小示例与现场注意事项](docs/protocols.md)
- [其他协议完整控制台示例、类型对照与排错](docs/protocol-console.md)
- [SQL Server/MySQL 历史存储](docs/storage.md)
- [MES、Web、MQTT Broker、WebSocket、FTP/FTPS](docs/integrations.md)
- [可靠性、审查结论、验证边界和路线图](docs/engineering-notes.md)
- [地址大小写、网关写入状态、停止预算与服务端回归](docs/reliability-regressions.md)
- [S7、Modbus TCP、OPC UA 本地虚拟服务](docs/protocol-simulators.md)
- [命令行工具与 DSH 项目 Skill](docs/cli.md)

## 命令行与 AI Skill

`InduLink.Cli` 按 `devices.json` 和点位名称查看设备、读取实时值，默认只读；写入需显式 `--enable-writes` 且点位 `writable: true`。仓库内置 DSH 项目 skill（`.dsh/skills/indulink`），DSH 会自动发现并指导 AI 使用 CLI、遵守写入安全边界和仓库开发规范。

```powershell
dotnet build InduLink.Cli/InduLink.Cli.csproj -c Release
dotnet InduLink.Cli/bin/Release/net8.0/InduLink.Cli.dll devices --config Config/devices.json --json
```

完整命令、配置示例和退出码见[命令行工具与项目 Skill](docs/cli.md)。

## 示例程序

- `InduLinkDemo`：WPF 完整 Demo，包含协议页、配置页、运行中心、MES、数据库和网络服务页面。
- `InduLinkDemo.Snap7Server`：x86 本地 Snap7 通信模拟器，用于在没有实体 PLC 时验证 S7 Demo 的 DB1 多个 Bool/INT/DINT/REAL 点位读写。
- `InduLink.Simulation`：可独立使用的 Modbus TCP / OPC UA 模拟服务，支持内存点位、客户端读写、周期变化、断线恢复与重启。Demo 的“虚拟 PLC”页面可通过“在客户端打开”预填端点和点位。Modbus TCP 还支持[延迟、读超时、异常数据与写入丢确认模拟](docs/protocol-simulators.md#故障模拟)。
- `InduLinkMinimal.WinForms`：直接引用所需模块的最小验证程序，不依赖聚合程序集。
- `S7TriggerRecorder`：WinForms 版 S7 字符串触发记录器，按触发位只读采样 DB 字符串、按天导出 CSV；使用说明见 [使用说明](S7TriggerRecorder/使用说明.md)。
- `InduLink.AdsRouter.Host`：独立 ADS TCP Router 宿主，用于未安装 TwinCAT 的机器连接远程 ADS 设备；配置见 [TwinCAT ADS](docs/protocols.md#twincat-ads)。

## 重要边界

- SDK 不替代 PLC 急停、硬件联锁和现场安全回路。
- 写入前由业务层完成权限、范围、点位和设备状态校验。
- 数据库故障不应阻塞 PLC 实时通信；缓冲队列有界，满载时会记录丢弃计数。
- 密码和 API Key 不应提交到源码或普通配置；生产环境接入受保护的凭据来源。
- 当前目标为 .NET 8；WPF/WinForms 应用使用 Windows 专用目标框架，Snap7Server 保持 x86 sidecar。
- Runtime 中的 `DpapiSecretStore` 仅支持 Windows，非 Windows 环境在构造时明确报错；其他平台应提供自己的 `ISecretStore` 实现，详见 [平台和密钥存储](docs/engineering-notes.md#平台和密钥存储)。
- 本地构建/测试通过不等于真实 PLC、数据库、Broker 或 FTP 现场验收通过；现场集成需单独安排。
