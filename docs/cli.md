# 命令行工具与项目 Skill

`InduLink.Cli` 是仓库内的命令行入口，复用 `InduLinkSdk`、`InduLinkDeviceHost` 和 `InduLinkTagGateway`，按 `devices.json` 与点位表中的业务名称访问设备。仓库同时提供项目级 DSH skill（`.dsh/skills/indulink`），让 DSH 里的 AI 知道何时以及如何安全地使用这个入口。

## 快速开始

在仓库根目录执行：

```powershell
dotnet build InduLink.Cli/InduLink.Cli.csproj -c Release
dotnet InduLink.Cli/bin/Release/net8.0/InduLink.Cli.dll --help
```

也可以使用 skill 自带的包装脚本（自动增量编译，stdout 只保留 CLI 输出，适合直接解析 JSON）：

```powershell
$cli = ".dsh/skills/indulink/scripts/indulink.ps1"
pwsh -NoProfile -File $cli devices --config Config/devices.json --json
```

## 命令

| 命令 | 用途 | 是否连接设备 |
| --- | --- | --- |
| `validate` | 离线校验 `devices.json`、协议设置和点位文件 | 否 |
| `devices` | 列出已启用设备及点位数 | 否 |
| `tags` | 列出指定设备的命名点位（`--device` 必填） | 否 |
| `status` | 启动宿主并查看连接状态（`--device` 可选） | 是 |
| `read` | 读取实时值（`--device` + `--tags A,B` 或 `--all`） | 是 |
| `write` | 写入单个点位（`--device`、`--tag`、`--value`、`--enable-writes`） | 是 |

常用选项：

| 选项 | 说明 |
| --- | --- |
| `--config <path>` | `devices.json` 路径；默认读取环境变量 `INDULINK_CONFIG`，再回退到当前目录 `Config/devices.json` |
| `--device <name>` | 设备名；`tags`/`read`/`write` 必填，`status` 可选 |
| `--tags <a,b,c>` | 读取的点位名称，逗号分隔；也可重复使用 `--tag <name>` |
| `--all` | 读取该设备点位表中的全部命名点位 |
| `--tag <name>` | 写入的点位名称 |
| `--value <text>` | 写入值；按点位类型自动转换（Bool、数值、字符串、Base64 等） |
| `--enable-writes` | 允许本次写入；点位还必须标记 `writable: true` |
| `--show-addresses` | 输出原始协议地址和详细通信错误；默认关闭 |
| `--json` / `--pretty` | 输出 JSON；错误时 stdout 也是 `{"error":"..."}`；`--pretty` 美化 |
| `--timeout-seconds <n>` | 整次命令超时秒数，默认 60，范围 1–3600 |

## 配置示例

配置格式与 SDK 的 `devices.json` 完全一致，见[架构与配置](architecture.md#配置驱动运行)。最小示例（Modbus TCP + 通用地址）：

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
        "deviceProfile": "generic-modbus",
        "connectTimeoutMilliseconds": 3000
      }
    }
  ]
}
```

`points/plc1.json`：

```json
{
  "tags": [
    { "name": "Speed", "address": "HR0", "type": "Int16", "writable": true },
    { "name": "Running", "address": "C0", "type": "Bool" }
  ]
}
```

说明：

- 协议键为 `modbus-tcp`、`modbus-rtu`、`siemens-s7`、`mitsubishi-mc`、`ads`、`opc-ua`、`mqtt`、`redis`；各协议 `settings` 字段不同，以[架构与配置](architecture.md)、[协议参考](protocols.md)和[控制台实战](protocol-console.md)为准。
- Modbus TCP 默认 `deviceProfile` 为 `inovance-easyplc`；通用寄存器使用 `generic-modbus`（也接受 `generic`、`modbus`）。
- 只有命名点位可用于 `read`/`write`/`--all`；`enabled: false` 的设备会被忽略。
- 只有命名点位可用于 `read`/`write`/`--all`；`enabled: false` 的设备不会启动，但 `read`/`write`/`status` 启动前会离线校验整份配置（包括禁用设备的点位文件）。
- `pointsFile` 必须位于配置目录内；地址、类型、长度和协议参数必须与现场设备一致。

## 使用示例

```powershell
$dll = "InduLink.Cli/bin/Release/net8.0/InduLink.Cli.dll"
dotnet $dll validate --config Config/devices.json --json
dotnet $dll devices --config Config/devices.json --json
dotnet $dll tags --config Config/devices.json --device plc1 --json
dotnet $dll status --config Config/devices.json --json
dotnet $dll read --config Config/devices.json --device plc1 --tags Speed,Running --json
dotnet $dll read --config Config/devices.json --device plc1 --all --json
dotnet $dll write --config Config/devices.json --device plc1 --tag Speed --value 42 --enable-writes --json
```

`read`/`write`/`status` 会启动 `devices.json` 中所有已启用设备并执行周期订阅；只操作一台设备时，优先使用只包含目标设备的配置文件。

### JSON 输出

读取成功：

```json
{"device":"plc1","results":[{"device":"plc1","tag":"Speed","dataType":"Int16","value":7,"quality":"Good","timestamp":"2026-01-01T00:00:00+00:00"}]}
```

写入成功：

```json
{"device":"plc1","tag":"Speed","status":"Succeeded","succeeded":true,"timestamp":"2026-01-01T00:00:00+00:00"}
```

写入结果不确定：

```json
{"device":"plc1","tag":"Speed","status":"Uncertain","succeeded":false,"errorMessage":"Device write outcome is uncertain; do not replay automatically.","timestamp":"2026-01-01T00:00:00+00:00"}
```

使用 `--json` 时，参数/配置/通信错误也输出到 stdout：`{"error":"..."}`。默认不输出原始地址和详细通信错误；`--show-addresses` 仅用于调试。

### 退出码

| 退出码 | 含义 |
| --- | --- |
| `0` | 成功（读取时所有点位质量为 `Good`；写入时为 `Succeeded`） |
| `1` | 参数、配置、通信或写入失败 |
| `2` | 读取完成，但至少一个点位质量不是 `Good` |
| `3` | 写入结果不确定；禁止自动重试，先核对设备 |
| `130` | 用户取消（Ctrl+C） |

## 安全边界

- 默认只读。写入必须同时满足：显式 `--enable-writes`、点位 `writable: true`、用户明确授权。
- 写入不自动重试；`Uncertain` 表示结果不确定，禁止盲目重发。
- `Succeeded` 只表示写入调用已返回，不等于机械动作完成或回读一致；需要确认时请再执行 `read` 或让用户核对设备。
- 不修改点位文件的 `writable`、地址、类型或协议参数来绕过限制。
- 不输出 `devices.json` 中 `settings` 的密码、密钥等凭据。
- `--show-addresses` 默认关闭；默认错误信息会隐藏内部地址。
- SDK 不替代 PLC 急停、硬件联锁和现场安全回路；真实设备写入必须由用户明确授权。

## 项目级 DSH Skill

仓库内提供 [`.dsh/skills/indulink/SKILL.md`](../.dsh/skills/indulink/SKILL.md)。DSH 会自动发现项目根 `.dsh/skills` 下的 skill，无需修改用户 profile；在 InduLink 仓库中工作时，AI 可以加载它，获得：

- 设备操作流程、CLI 用法、JSON 输出与退出码；
- 写入安全规则（默认只读、显式授权、不确定不重试、不泄露凭据）；
- 仓库架构、构建/测试命令、协议扩展步骤和可靠性检查清单。

Skill 附带：

- `references/device-cli.md`：CLI 完整操作参考；
- `references/development.md`：仓库开发参考；
- `scripts/indulink.ps1`：自动增量编译并调用 CLI 的包装脚本。

## 离线验证

CLI 自带基于 `InduLink.Simulation` 的 Modbus TCP 模拟器集成测试，不连接真实设备：

```powershell
dotnet test InduLink.Tests/InduLink.Tests.csproj -c Release --filter "TestCategory=Cli"
```

覆盖帮助与参数错误、离线校验、设备/点位列表、读取、写入开关、只读点位拒绝、非法值、负数值、离线坏质量与错误脱敏。测试通过只说明本机模拟场景通过，不代表真实 PLC 现场验收。
