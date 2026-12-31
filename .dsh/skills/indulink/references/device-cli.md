# InduLink.Cli 设备操作参考

`InduLink.Cli` 复用 `InduLinkSdk`、`InduLinkDeviceHost` 和 `InduLinkTagGateway`，按 `devices.json` 和点位表中的业务名称访问设备。默认只读，写入需要显式开关和点位 `writable: true`。

## 入口

- 包装脚本（自动增量编译，stdout 只有 CLI 输出）：
  `pwsh -NoProfile -File .dsh/skills/indulink/scripts/indulink.ps1 <命令> [选项]`
- 直接运行（先编译）：
  `dotnet build InduLink.Cli/InduLink.Cli.csproj -c Release`
  `dotnet InduLink.Cli/bin/Release/net8.0/InduLink.Cli.dll <命令> [选项]`

## 配置文件

优先级：`--config <path>` > 环境变量 `INDULINK_CONFIG` > 当前目录 `Config/devices.json`。
`pointsFile` 必须位于配置目录内（相对路径按配置目录解析）。
`enabled: false` 的设备不会被启动；`devices` 会跳过它，`tags` 会提示设备未启用。`read`/`write`/`status` 启动前会离线校验整份配置（包括禁用设备的点位文件）。

最小 `devices.json` 示例（Modbus TCP + 通用地址）：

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

点位文件 `points/plc1.json`：

```json
{
  "tags": [
    { "name": "Speed", "address": "HR0", "type": "Int16", "writable": true },
    { "name": "Running", "address": "C0", "type": "Bool" }
  ]
}
```

注意：

- 协议键为 `modbus-tcp`、`modbus-rtu`、`siemens-s7`、`mitsubishi-mc`、`ads`、`opc-ua`、`mqtt`、`redis`；各协议 `settings` 字段不同，以 `docs/architecture.md`、`docs/protocols.md` 和 `docs/protocol-console.md` 为准。
- Modbus TCP 默认 `deviceProfile` 是 `inovance-easyplc`；通用寄存器用 `generic-modbus`（也接受 `generic`、`modbus`）。
- 只有命名点位可用于 `read`/`write`/`--all`；未命名点位会被忽略。
- 地址、类型、长度和协议 `settings` 必须与现场设备一致，禁止猜测或编造。

## 命令与选项

| 命令 | 必填参数 | 说明 |
| --- | --- | --- |
| `validate` | 无 | 离线校验配置；输出 `valid` 和 `errors`；不连接设备 |
| `devices` | 无 | 列出已启用设备：名称、协议、deviceId、点位数、pointsFile；不连接设备 |
| `tags` | `--device` | 列出命名点位：名称、类型、长度、writable；默认不输出地址；不连接设备 |
| `status` | 无（可选 `--device`） | 启动宿主并输出连接状态：state、isConnected、hasSubscription、lastError、lastSuccessUtc、consecutiveFailures、reconnectAttempts、lastReceivedUtc、tagCount |
| `read` | `--device` + (`--tags A,B` 或 `--all`) | 按名称读取实时值；输出 results（tag、value、dataType、quality、timestamp、errorMessage，可选 address） |
| `write` | `--device`、`--tag`、`--value`、`--enable-writes` | 写入单个点位；输出 device、tag、status、succeeded、errorMessage、timestamp |

通用选项：

| 选项 | 说明 |
| --- | --- |
| `--config <path>` | `devices.json` 路径；默认 `INDULINK_CONFIG` 或 `Config/devices.json` |
| `--json` | 输出 JSON；出错时 stdout 也是 JSON |
| `--pretty` | 美化 JSON |
| `--show-addresses` | 在 tags/read 中显示原始地址；在 status/read/write 中显示详细通信错误 |
| `--timeout-seconds <n>` | 整次命令超时秒数，默认 60，范围 1–3600 |
| `--help` / `-h` | 显示帮助 |
| `--version` | 显示版本 |

`read` 的 `--tags` 用逗号分隔；也可以用重复的 `--tag <name>`。`write` 只接受一个点位。
`--value` 以文本传入，由点位类型自动转换：Bool 接受 `true`/`false`/`1`/`0`；数值使用不变区域格式（如 `12.5`）；ByteArray 使用 Base64；字符串按原样写入。

## JSON 输出示例

读取成功（退出码 0）：

```json
{"device":"plc1","results":[{"device":"plc1","tag":"Speed","dataType":"Int16","value":7,"quality":"Good","timestamp":"2026-01-01T00:00:00+00:00"}]}
```

读取失败（退出码 2，`errorMessage` 默认脱敏）：

```json
{"device":"plc1","results":[{"device":"plc1","tag":"Speed","dataType":"Int16","quality":"Bad","timestamp":"2026-01-01T00:00:00+00:00","errorMessage":"Device read failed."}]}
```

写入成功（退出码 0）：

```json
{"device":"plc1","tag":"Speed","status":"Succeeded","succeeded":true,"timestamp":"2026-01-01T00:00:00+00:00"}
```

写入结果不确定（退出码 3）：

```json
{"device":"plc1","tag":"Speed","status":"Uncertain","succeeded":false,"errorMessage":"Device write outcome is uncertain; do not replay automatically.","timestamp":"2026-01-01T00:00:00+00:00"}
```

命令级错误（退出码 1）：

```json
{"error":"写入未启用：只有用户明确要求写入并确认点位与数值后，才可加 --enable-writes 重试。"}
```

## 退出码

| 退出码 | 含义 |
| --- | --- |
| `0` | 命令成功（读取时所有点位质量为 `Good`；写入时为 `Succeeded`） |
| `1` | 参数、配置、通信或写入失败（含点位不可写、类型转换失败） |
| `2` | 读取完成，但至少一个点位质量不是 `Good` |
| `3` | 写入结果不确定；禁止自动重试，先核对设备 |
| `130` | 用户取消（Ctrl+C） |

## 安全边界

- 默认只读；`write` 必须同时满足：显式 `--enable-writes`、点位 `writable: true`、用户明确授权。
- `write` 不自动重试；遇到 `Uncertain` 必须停止并让用户核对设备。
- `Succeeded` 只表示写入调用已返回，不等于机械动作完成或回读一致；需要确认时先 `read` 或让用户核对设备。
- 不修改配置中的 `writable`、地址、类型或协议参数来绕过限制。
- 不读取或输出 `settings` 中的密码、密钥等凭据。
- `--show-addresses` 仅用于调试，默认关闭；默认错误信息会隐藏内部地址。
- 设备宿主启动不代表首轮数据就绪；读取必须检查 `quality`。

## 离线验证

CLI 自带 Modbus TCP 模拟器集成测试，不连接真实设备：

```powershell
dotnet test InduLink.Tests/InduLink.Tests.csproj -c Release --filter "TestCategory=Cli"
```

测试覆盖：帮助与参数错误、离线校验、设备/点位列表、读取、写入开关、只读点位拒绝、非法值、负数值、离线坏质量与错误脱敏。
