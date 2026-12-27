# 工程记录

本文把原先分散在“可靠性更新、协议审查、核心扩展设计、后续修改意见”中的内容收敛为一份维护记录。这里区分当前设计、验证边界和后续建议；历史提交号不固化在文档中，当前分支和代码状态以 Git 为准。

## 状态快照（0.x 内部迭代，2026-09-23）

### 已完成

- `[0.x]` .NET 8 模块化 SDK，包含 Modbus TCP/RTU、S7、MC、ADS、OPC UA、MQTT、Redis 客户端和统一 `IInduLinkClient` 入口。
- `[0.x]` 协议能力模型、轮询拆批、配置模板与 JSON Schema 校验。
- `[0.x]` S7/MC 连续区协议级批量读取：同一存储区一次读取连续字节/字或位设备，再按请求分别解码；批量写入仍保持逐项执行。
- `[0.x]` 基础连接生命周期、超时、重连、健康状态、诊断快照和 Demo 验证页面。
- `[0.x]` 客户端、TCP 服务和缓冲记录器的停止流程增加等待上限；超时后的回调或协议操作仍受跟踪，相关资源延后回收。
- `[0.x]` MES HTTP Receiver 对非本机监听强制 HTTPS 和 Authorization；支持可选浏览器 Origin 白名单。
- `[0.x]` 配置与点位文件采用原子写入；配置引用的点位文件限制在配置目录内，TagTable 拒绝重复地址。

- `[0.x]` GitHub Actions 已配置独立 SDK、Windows Demo/Snap7 和数据库容器回归；触发条件为 `master`、`codex/**` 推送、目标为 `master` 的 PR 或手动运行。详见 [服务端回归](reliability-regressions.md)。
- `[0.x]` 已提供 x86 Snap7 仿真 Server，以及需显式启用的 ADS 虚拟 PLC 集成测试。

### 尚待完善

- `[下一次 0.x]` NuGet 版本元数据；PR 必需检查仍需在仓库分支保护中配置。
- `[下一次 0.x]` 继续扩大现有 S7、OPC UA 和数据库服务端回归的覆盖范围；MC 黄金报文另行安排。
- `[下一次 0.x]` 统一设备协议密钥引用，逐步从明文 `Password` 迁移到 DPAPI `ISecretStore`。

### 待办

- `[后续 0.x]` 暴露 Mitsubishi MC 复杂拓扑路由参数。
- `[后续 0.x]` 完善 S7/MC 跨边界、超时、断线恢复和真实设备验收。
- `[1.0 前]` 冻结公共 API、配置模型、错误模型和点位语义，再决定多目标框架与正式包拆分。

## 当前已完成

### 模块化和公开 API

- SDK 已拆为 Abstractions、Runtime、Transport、协议、MES、Web、FTP、Storage 和 MySQL 提供程序等程序集。
- 公开命名空间已收敛到程序集边界，不提供旧命名空间包装或类型转发。
- `InduLinkSdk` 提供默认注册表、配置解析、离线校验和 `InduLinkDeviceHost` 创建；单协议仍可直接使用具体 Options + Client。
- `devices.json` 将公共字段、`runtime` 和强类型 `settings` 分开，canonical 协议键拒绝旧别名和重复注册。
- `TransportDataReceivedAsyncEventHandler` 增加 `CancellationToken` 参数，接收回调应把令牌传递给内部异步操作；0.x 阶段公开 API 仍可能调整，1.0 前再冻结兼容承诺。

### 协议和 Demo

- Modbus TCP/RTU、S7、MC、OPC UA、MQTT、Redis 均有直接客户端入口和最小示例。
- Modbus TCP Options 会在构造阶段校验设备 ID、主机、端口、站号、连接超时和设备 Profile。
- S7 加固连接生命周期、失效连接清理、DB/DBX/M/I/Q 地址校验和明确 bit 地址要求。
- MC 地址解析使用集中元数据，`ZR` 按 MC 3E/SLMP 规范使用十六进制，`X/Y/W` 等协议语义地址按十六进制；后续扩设备类型应继续扩展元数据表。
- 原始 TCP 支持固定长度、分隔符、2/4 字节大端长度头，以及半包/粘包缓存。
- WinForms 最小程序隔离验证 Modbus TCP、Modbus RTU、S7、MC、原始 TCP 和开放式 MES HTTP JSON；WPF Demo 负责配置驱动运行和综合展示。
- MES 保持开放 JSON，不内置 FACHECK、FATRACK、FANUM 等业务流程；5xx 重试有界，响应及时释放，并支持注入 `HttpMessageHandler` / 外部 `HttpClient`。
- MES HTTP Receiver 的非回环监听必须使用 HTTPS 并配置 Authorization；配置 `AllowedOrigins` 后，只接受白名单中的浏览器 Origin。未带 Origin 的非浏览器客户端仍可请求，Origin 白名单不替代身份认证。
- MQTT 客户端与 Broker 的 TLS 配置拒绝 SSL 2.0/3.0，并要求显式协议集合包含 TLS 1.2；使用系统默认协议时可保留 `SslProtocols.None`。
- `TagTable` 地址索引按协议选择大小写规则，同一规则下的重复地址会在构造时失败；配置、点位和存储路径配置文件写入采用临时文件替换，降低进程中断留下半文件的风险。

### 能力模型和批量计划

- `ProtocolCapabilities` 统一描述批量、位地址、类型、PDU、超时和推荐轮询能力。
- `IInduLinkAddress` 及 Modbus/S7/MC 强类型地址解析已接入平台模型。
- `BatchReadOptions`、`BatchWriteOptions`、`BatchSplitPlan`、`IBatchOperationPlanner` 和 `BatchPlanDiagnostics` 已建立。
- Modbus、S7、MC 已能生成读取拆批计划；`PollingScheduler` 会优先使用 planner，批次独立容错并按订阅顺序上报。
- S7/MC 已在 `ReadManyCoreAsync` 中执行协议级连续区合并读取；S7 读取共享字节区，MC 读取连续字/位设备，再按原始请求分别解码。

## 可靠性设计

### S7、ADS、Modbus TCP 第一轮收敛（2026-09-05）

- S7：`ReadDbStringAsync`、各 `ReadDbClassAsync` 重载和 `WriteDbClassAsync` 使用 `OperationTimeoutMilliseconds`，超时预算覆盖该次操作及其内部重连；读取超时抛 `InduLinkTimeoutException`。写入仍遵循原有默认不重放及结果不确定语义。
- 多设备重连：每个宿主通过 InduLinkDeviceHostOptions.MaxConcurrentReconnects 限制并发，
  默认 4，必须大于零。恢复订阅占用同一个名额。首次启动和其他宿主不受此限制。
  长时间无响应的驱动会持续占用名额，请结合设备超时和现场并发能力设置。
- 每台设备可以在 `runtime` 下设置 `maxReconnectDelayMilliseconds`。省略或填 0 使用原固定间隔。
  例如基础周期 `reconnectDelayMilliseconds` 为 1000，上限为 30000，首次失败等 1 秒，
  此后每次连续失败将等待上限翻倍，到 30 秒封顶。每次最多随机缩短 20%，不低于基础周期。
  上限不能小于基础周期。连接和订阅恢复后清零，停止宿主会取消等待。
- 同一台设备连续出现类型和消息均相同的连接错误时，宿主每分钟最多重复记录一次。
  新错误及恢复后的首次故障立即记录。状态通知、重连次数和驱动自身的日志不受此限制。
- ADS：保持 Beckhoff.TwinCAT.Ads 7.0.317。旧客户端连接事件、通知和释放不应改变新客户端状态；发生连接丢失后，仅有底层 Connected 事件不足以恢复 SDK 可用状态，需要重新执行 `ConnectAsync` 的连接及订阅安装流程。DeviceHost 可通过既有重连循环执行；直接客户端由调用方安排重连。恢复期间 IsConnected 为 false。任一原生订阅恢复失败会撤销本轮通知并使连接失败，保留逻辑订阅供下次重试。若 PLC 符号已永久删除，需取消对应订阅或修正配置后再连接。订阅恢复的实机结果仍需单独验收。
- Modbus TCP：NModbus 异步 I/O 不接收取消令牌，SDK 在在途事务取消时关闭该事务的 socket，使底层等待结束，允许后续断开/重连；清理时先关闭 socket，再释放主站对象。取消与响应完成同时发生时，先等待取消回调退出再返回，避免返回成功后仍由该次取消关闭健康连接。RTU 行为未改动。
- 公共写入入口：进入底层写入后的取消保守报告 `InduLinkWriteUncertainException`，包括批量写入；在排队/开始前取消仍是 `OperationCanceledException`。结果不确定不能作为自动重放写入的依据。这是调用方需要注意的异常行为变更。

本轮新增 13 项回归：S7 默认超时及取消边界、ADS 旧事件/旧客户端释放隔离、Modbus TCP 单点/批量读写取消后重连读回，以及写入开始前取消。Release 全解决方案构建通过；测试汇总 297 项通过、0 项失败、1 项跳过，ADS 显式虚拟 PLC 测试未执行。

验证边界：S7 测试注入已建立的 S7.Net TCP 传输，不覆盖握手和真实 PLC；ADS 使用事件注入测试，不覆盖 Router/PLC 重启及程序下载；Modbus 使用本地 TCP 服务验证真实请求和响应。24 小时持续运行、现场断网恢复和 ADS 符号变更仍待验收，不应据此宣称整个稳定性计划已完成。

参考入口：[S7NetPlus 测试说明](https://github.com/S7NetPlus/s7netplus)、[Beckhoff 官方 ADS .NET 示例](https://github.com/Beckhoff/TF6000_ADS_DOTNET_V5_Samples)、[NModbus 传输接口](https://nmodbus.github.io/api/NModbus.IModbusTransport.html)。官方示例与本地依赖可能不同版本，实际代码以当前依赖 API 为准。

### 有界停止和资源回收（2026-09-17）

- `InduLinkClientBase.DisposeAsync` 默认最多等待 10 秒清理轮询器，并最多等待 10 秒取得当前操作锁。若协议操作未在等待期限内退出，释放核心资源会延后到该操作结束后执行；取消令牌不响应的驱动不会被强行终止。
- `TcpTransportServer` 默认最多等待 10 秒排空已关闭会话的接收回调。异步数据回调现在收到会话取消令牌，可用它尽快停止处理；忽略取消的回调可能在 `StopAsync` 返回后继续运行。
- MQTT Broker 的 Started/Stopped 事件在生命周期锁释放后触发，避免事件处理器重入启动/停止时卡住生命周期操作。事件处理器异常会被单独隔离记录。
- FTP、MQTT 客户端和 MQTT Broker 通过运行时检查保留对旧 TLS 枚举数值的拒绝能力，不再直接引用现代 .NET 中已过时的 SSL 2.0/3.0 枚举成员。

### 客户端和连接

- 单点和批量操作使用一致的请求级/默认超时策略；批量请求校验 DeviceId，空批量直接完成。
- 地址解析和数据转换错误不当作连接故障；连接、超时、Socket、IO 等传输异常才影响健康状态。
- 读失败倾向于返回 `DataValue.Bad`，写失败抛异常；业务层必须检查 `DataValue.Quality`，不能只判断是否抛异常。
- 每个客户端串行化核心操作，避免同一 TCP/串口连接上的请求响应错位。
- TCP 使用连接代际隔离旧连接错误；断线、重连、分帧失败会清理对应残帧，排队接收取消不会破坏活动接收的半帧。
- 客户端释放有界等待；若轮询或协议操作超时仍未结束，实际协议资源释放延后到操作退出后，避免与仍在使用连接的操作并发释放。

### 平台和密钥存储

- Runtime 保持 `net8.0`；目标框架不代表其中每个实现都支持所有操作系统。WPF/WinForms 使用 `net8.0-windows`。
- `DpapiSecretStore` 标注为仅支持 Windows，非 Windows 环境在构造时抛出 `PlatformNotSupportedException`，在访问密钥文件前明确失败。面向通用 `net8.0` 的调用方应先使用 `OperatingSystem.IsWindows()` 判断平台。
- DPAPI 使用 `CurrentUser` 保护数据，密钥文件不应视为可跨用户、跨机器迁移的凭据格式。其他操作系统通过 `ISecretStore` 接入适合部署环境的密钥实现；SDK 不自动降级为明文存储。

### 轮询和 Host

- 同一设备/客户端使用一个 Worker 合并重复点位，轮询按固定计划推进，减少“读取耗时 + 间隔”造成的漂移。
- 轮询落后多个周期时直接推进到下一个未来周期，不逐个补跑过期周期，避免长操作结束后形成密集追赶读取。
- 回调异常被隔离，不会杀死轮询循环；Worker 替换、停止和新订阅并发时会重新绑定，避免订阅挂在正在退出的 Worker 上。
- `InduLinkDeviceHost` 启动失败会回滚已启动设备；停止失败保留可重试状态；构造中途失败会释放已经创建的客户端。
- SDK 主动周期读取不是 PLC 主动推送；需要推送时使用网络服务或设备原生能力。

### 存储和 MES Receiver

- `BufferedInduLinkDataRecorder` 串行化 Start/Stop/Dispose，停止后不可重启；生产者与停止并发时只返回拒绝，不抛出队列竞态异常。
- 缓冲队列有界，数据库故障不会阻塞 PLC 实时通信。正常 `StopAsync` 会尝试排空已接受的数据；同步 `Dispose` 默认最多等待 5 秒（可由 `DisposeTimeout` 调整），超时后取消消费者并丢弃仍排队、尚未开始写入的批次，同时增加丢弃计数。已进入存储调用的批次不能保证撤回；若自定义存储不响应取消，存储和队列资源会等后台任务真正退出后再释放。
- MES Receiver 在锁外有界等待在途请求；处理器内 Stop 不自等待；同步阻塞处理器可以返回 504；超时处理器继续受跟踪并占用容量；过载快速返回 429。
- MES Receiver 对非回环监听强制 HTTPS 和非空 `RequiredAuthorizationHeaderValue`。`AllowedOrigins` 为空时不限制 Origin；设置白名单后，带 Origin 的请求须匹配，未带 Origin 的请求仍按非浏览器客户端处理。Origin 校验不代替 Authorization。
- TCP 传输服务停止时先停止接收新会话，再关闭已有会话并限时等待回调；停止等待超时不代表业务回调已完成，回调应响应传入的取消令牌并避免在服务停止后访问已释放的业务资源。

## 审查结论和现场风险

涉及帧格式、超时和重试语义的调整，应配合模拟器、回环测试或实机回归，不应只凭静态审查改变默认行为。

| 项目 | 当前结论 | 现场注意 |
| --- | --- | --- |
| Modbus TCP/RTU | 已有 Profile、串口参数和基本读写路径 | TCP 无认证；RTU 还要检查总线、电气和串口占用 |
| Siemens S7 | 地址和连接生命周期已加固 | 需按 CPU 设置 Rack/Slot、PUT/GET 和 DB 优化访问；TCP 102 应隔离 |
| Mitsubishi MC | 支持二进制 3E 直连 | 网络号、PC 号、目标 I/O、目标站号仍有固定默认边界，复杂路由需另行设计 |
| OPC UA | 基于成熟 OPC Foundation 库 | 生产使用安全端点和证书信任；NamespaceArray 变化需现场核对 |
| MQTT | 客户端及网关支持 TLS、ACL、重连和 Topic 约束 | 控制 Topic 慎用 Retain；账号、Key 和 Broker 端口要按网络边界保护 |
| MySQL/SQL Server | 共同历史存储契约和离线参数校验 | 真实建表、时区、事务、取消和权限必须做集成测试 |
| FTP/FTPS | 客户端默认显式 FTPS、被动模式和安全路径 | 明文 FTP 需显式双开关；SFTP 不属于 v1 |

## 验证边界

建议每次改动至少分开记录三类结果：

1. **编译**：Release 全解决方案或受影响项目是否构建成功。
2. **离线测试**：协议解析、配置校验、生命周期、分帧、批量计划和存储契约测试是否通过。
3. **现场/外部集成**：真实 PLC、串口总线、OPC UA Server、MQTT Broker、数据库和 FTP 服务是否验证。

编译成功不代表现场通信成功；不连接外部数据库的测试也不代表 MySQL/SQL Server 已完成验收。密码、连接字符串和现场地址不得写入测试输出或诊断包。

### 本次拉取后的本地检查（2026-09-23）

- `dotnet build Total.sln --no-restore`（Debug）：成功，0 个警告、0 个错误。
- `git diff --check HEAD~3..HEAD`：通过。
- 本次未运行测试；未连接真实 PLC、Broker、数据库、MES 或 FTP 服务，因此不代表离线测试或现场集成验收通过。

## 后续路线

### P0：质量门禁

- 保持现有独立 SDK、Windows Demo/Snap7、数据库容器作业，并在仓库分支保护中配置 PR 必需检查。
- 明确 SemVer、CHANGELOG、NuGet 元数据、包级兼容性和协议兼容矩阵。
- 让文档、示例和配置 schema 在 API 变更时成为同一检查项。

### P1：核心平台

- 继续将能力矩阵和 batch plan 快照用于诊断。
- 用 `BatchPlanDiagnostics` 替换协议和轮询中的手写批量日志。
- 根据 `ProtocolCapabilities` 动态启用/禁用 Demo 输入项。
- S7/MC 协议级合并读取已完成；后续补充跨边界、超时、断线恢复和仿真/现场验收，不改变现有单点语义。

### P2：测试和可观测性

- Modbus 完善本地 loopback 覆盖；S7 将现有 Snap7 仿真 Server 纳入自动化回归；MC 增加帧和响应黄金样本。
- 增加可选真实数据库集成测试，覆盖建表、事务回滚、时区往返和取消。
- 评估 `InduLinkClientMetrics`、`PollingMetrics`、`TransportMetrics`、`StorageMetrics`，记录成功率、超时、延迟、连续失败、轮询周期和批量节省数。
- 统一事件 ID，并提供脱敏诊断包；诊断包必须移除 Host、账号、连接字符串、密码和 API Key。

### P3：协议扩展

先稳定现有 Modbus/S7/MC，再按现场需求选择 Omron FINS、Keyence KV、Allen-Bradley EtherNet/IP 或 MQTT/Sparkplug B。扩展协议应继续映射到 `IInduLinkClient`、`Tag`、`DataValue`、`QualityStatus` 和 `InduLinkDeviceHost`，不要一开始暴露过重的厂商对象模型。
