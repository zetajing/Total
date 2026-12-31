# InduLink 仓库开发参考

## 项目定位与模块边界

InduLink 是 .NET 8 工业通信 SDK。公共契约、运行时、传输、协议和存储拆成独立程序集；应用可按需引用模块，或引用聚合入口 `InduLink`。

| 程序集 | 责任 |
| --- | --- |
| `InduLink.Abstractions` | 客户端契约、请求/返回模型、枚举、能力、日志、诊断、异常 |
| `InduLink.Core` | 客户端基类、点位、轮询、协议注册表、设备配置模型、快捷扩展 |
| `InduLink.Runtime` | `InduLinkDeviceHost`、配置序列化、`TagTable`、`InduLinkTagGateway` |
| `InduLink.Protocols.*` | 各协议 Options、地址解析、连接和读写实现 |
| `InduLink.Gateway` | 工业 WebAPI 与 MQTT 点表桥接 |
| `InduLink.Mes.Http` / `InduLink.Web` / `InduLink.FileTransfer.Ftp` | MES、HTTP/WebSocket、FTP |
| `InduLink.Storage` / `InduLink.Storage.MySql` | 历史存储契约、SQL Server/MySQL、CSV |
| `InduLink.Simulation` | Modbus TCP / OPC UA 本地虚拟服务 |
| `InduLink` | 引用全部内置模块并提供默认注册表 |
| `InduLink.Cli` | 命令行设备操作入口（工具项目，不属于 SDK 发布模块） |

约束：协议程序集之间互不引用，也不引用聚合 `InduLink`；聚合只负责引用和默认注册。

## 构建与测试

```powershell
dotnet restore Total.sln
dotnet build Total.sln -c Release
dotnet test InduLink.Tests/InduLink.Tests.csproj -c Release
dotnet test InduLink.Demo.Tests/InduLink.Demo.Tests.csproj -c Release
dotnet test InduLink.Tests/InduLink.Tests.csproj -c Release --filter "TestCategory=Cli"
```

CI（`.github/workflows/build.yml`）会跳过 `DatabaseIntegration` 和 `Snap7Integration` 类别做默认回归；真实数据库和 Snap7 集成单独执行。本地模拟/测试通过不等于真实 PLC、数据库、Broker 或 FTP 现场验收。

修改公共 API 后，在根目录执行：

```powershell
powershell -NoProfile -File ./tools/Test-DocExamples.ps1
```

发布相关：`tools/Publish-Modules.ps1` 显式列出 SDK 模块，`Directory.Build.targets` 的 `_DllModule` 决定 DLL 整理目录；新增 SDK 模块需要同步这两处。`InduLink.Cli` 属于工具项目，不加入 SDK 发布清单。

## 配置驱动运行

`devices.json` 的公共字段、运行参数和协议 `settings` 严格分离：

- 公共字段：`name`、`protocol`、`deviceId`、`pointsFile`、`enabled`。
- `runtime`：`pollingIntervalMilliseconds`、`reconnectDelayMilliseconds`、`maxReconnectDelayMilliseconds`、`operationTimeoutMilliseconds`、`reportOnChangeOnly`。
- `settings`：由协议 Provider 决定，例如 Modbus TCP 的 `host`、`port`、`slaveId`、`deviceProfile`、`connectTimeoutMilliseconds`。
- 点位文件：`{"tags":[{"name":"Speed","address":"D100","type":"Int16","writable":true}]}`；也支持 CSV。

加载与校验：

```csharp
var sdk = InduLinkSdk.CreateDefault();
var config = sdk.LoadConfiguration("Config/devices.json");
var validation = config.Validate("Config", sdk.Protocols);
await using var host = sdk.CreateDeviceHost(config, "Config");
await host.StartAsync();
```

要点：

- `config.Validate` 是离线校验（协议键、settings、点位文件、运行参数），不测试网络连通性。
- `pointsFile` 必须留在配置目录内，越界路径会被拒绝。
- 协议键固定为 canonical 小写：`modbus-tcp`、`modbus-rtu`、`siemens-s7`、`mitsubishi-mc`、`ads`、`opc-ua`、`mqtt`、`redis`。
- Modbus TCP 默认 `deviceProfile` 为 `inovance-easyplc`；通用寄存器可用 `generic-modbus`（也接受 `generic`、`modbus`）。
- `InduLinkDeviceHost` 只加载 `enabled: true` 的设备；启动时单台设备连接失败会记录错误并进入重连，不会阻止宿主启动。`IsStarted` 不代表首轮数据已就绪，应使用 `TryGetFresh`、`ReadCachedOrRefreshAsync` 或检查 `Quality`。

## 按名称访问设备（网关）

`InduLinkTagGateway` 提供按业务点位名称的读写，并默认隐藏原始地址和详细驱动错误：

```csharp
using var gateway = new InduLinkTagGateway(host, new InduLinkTagGatewayOptions
{
    EnableRemoteWrites = false,   // 写入总开关，默认关闭
    AllowRawAddressReads = false, // 按原始地址读取，默认关闭
    ExposeRawAddresses = false,   // 暴露原始地址和详细错误，默认关闭
});
```

写入还要求点位 `writable: true`。`WriteAsync` 返回 `Succeeded` / `Failed` / `Uncertain` / `NotAttempted`；`Uncertain` 表示结果不确定，禁止自动重试。CLI 和 Web/MQTT 网关都复用这套语义。

## 扩展协议

1. 新建独立协议项目，引用 `InduLink.Abstractions` / `InduLink.Core`（按需引用 `InduLink.Transport`、`InduLink.Protocols.Common`），不要引用聚合 `InduLink` 或其他协议项目。
2. 定义 `IProtocolSettings` 实现和 `InduLinkProtocolProvider<TSettings>`，实现校验、创建客户端和地址解析。
3. 在 `InduLinkSdk.CreateDefault` 注册 Provider；自定义协议也可以使用 `new InduLinkProtocolRegistry().Register(...)` 创建自定义 SDK。
4. 补配置校验、地址、读写、异常/超时和模拟器测试；同步更新 `docs/`、`README.md` 和发布脚本清单（如属于 SDK 模块）。

## 可靠性检查清单

修改通信、轮询、写入或存储逻辑时，对照 `docs/engineering-notes.md` 和 `docs/reliability-regressions.md`：

- 所有外部通信有超时，不允许无限等待或无间隔无限重试；重连可取消、可停止。
- 取消/超时后底层任务未结束时不能复用同一连接并发发请求。
- 写入结果不确定（`InduLinkWriteUncertainException` / `Uncertain`）不得自动重复发送。
- 旧连接/旧订阅的迟到回调不得影响新连接或恢复旧缓存。
- 停止和释放要等待或跟踪后台任务，超时不能假装清理完成。
- 高频异常限流或合并日志；不记录密码、密钥、连接凭据。
- 不要把默认值或模拟数据当成真实设备数据；读取失败要区分质量与错误。

## 文档索引

- `docs/architecture.md`：模块边界、配置模型、轮询和生命周期。
- `docs/sdk-recipes.md`：可复制的完整 C# 程序。
- `docs/protocols.md`、`docs/protocol-console.md`：各协议入口、配置与排错。
- `docs/engineering-notes.md`、`docs/reliability-regressions.md`：可靠性设计和验证边界。
- `docs/cli.md`：InduLink.Cli 使用说明。
- `docs/README.md`：文档总览。

## 编码与提交约定

- 遵循用户编码规范和现有代码风格：简单直白、中文注释、4 空格缩进、局部变量 snake_case、私有字段 `_snake_case`、公共成员 PascalCase；不做无关重构和格式化。
- 只改与当前任务相关的文件，保留用户已有修改；不擅自升级依赖、改公共 API 或改变业务逻辑。
- 修改前看 `git status`；验证后只提交本次任务相关文件，使用清晰提交说明并推送当前任务分支（用户明确不使用 Git 时除外）。
- 回复时区分：已完成代码修改、已通过编译、已通过模拟测试、已通过真实设备测试、尚未验证的内容。
