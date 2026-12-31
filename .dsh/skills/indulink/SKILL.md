---
name: indulink
description: 在 InduLink（.NET 8 工业通信 SDK）仓库中开发、构建、测试或扩展协议，以及通过 InduLink.Cli 查看、读取或写入 devices.json 配置的 PLC/设备点位时使用。包含架构边界、验证命令、CLI 用法、JSON 输出、退出码与写入安全规则。
---

# InduLink 项目技能

InduLink 是面向工业现场的 .NET 8 通信 SDK，统一封装 Modbus TCP/RTU、Siemens S7、Mitsubishi MC、TwinCAT ADS、OPC UA、MQTT、Redis、Socket、MES HTTP、Web、FTP 以及 SQL Server/MySQL 历史存储。

## 先选路线

- 查看或操作 `devices.json` 配置的设备点位：使用下面的 CLI，并先读“写入安全规则”。
- 修改代码、加协议、查架构或跑测试：先读 `references/development.md`。
- 需要完整 CLI 选项、JSON 字段、配置示例和退出码：读 `references/device-cli.md`。

## 设备操作 CLI

在仓库根目录运行。包装脚本会自动增量编译，并保证 stdout 只有 CLI 输出（JSON 可直接解析）：

```powershell
$cli = ".dsh/skills/indulink/scripts/indulink.ps1"
pwsh -NoProfile -File $cli devices --config Config/devices.json --json
```

也可以先编译再直接调用：

```powershell
dotnet build InduLink.Cli/InduLink.Cli.csproj -c Release
dotnet InduLink.Cli/bin/Release/net8.0/InduLink.Cli.dll <命令> [选项]
```

配置文件优先级：`--config <path>` > 环境变量 `INDULINK_CONFIG` > 当前目录 `Config/devices.json`。找不到配置时先询问用户，不要猜测设备名、地址或点位；点位必须已在点位文件中定义并命名。

| 命令 | 用途 | 连接设备 |
| --- | --- | --- |
| `validate` | 离线校验 `devices.json`、协议设置和点位文件 | 否 |
| `devices` | 列出已启用设备及点位数 | 否 |
| `tags` | 列出指定设备点位（`--device` 必填） | 否 |
| `status` | 查看连接状态（`--device` 可选） | 是 |
| `read` | 读取点位（`--device` + `--tags A,B` 或 `--all`） | 是 |
| `write` | 写入单个点位（`--device` + `--tag` + `--value` + `--enable-writes`） | 是 |

读取流程：

1. 用 `validate` 或 `devices` 确认配置和设备名。
2. 用 `tags --device <name>` 确认点位名、类型和 `writable`。
3. 用 `read --device <name> --tags A,B --json` 读取；只有 `quality == "Good"` 的值才能当成有效数据。

```powershell
pwsh -NoProfile -File $cli tags --config Config/devices.json --device plc1 --json
pwsh -NoProfile -File $cli read --config Config/devices.json --device plc1 --tags Speed,Running --json
pwsh -NoProfile -File $cli status --config Config/devices.json --json
```

`read`、`write`、`status` 会启动配置中所有已启用设备并执行周期订阅；只操作一台设备时，优先使用只包含目标设备的配置文件。
`read`、`write`、`status` 启动前会离线校验整份配置（包括禁用设备的点位文件）；禁用设备不会启动。

### 写入安全规则（必须遵守）

1. **默认只读。** 只有用户明确要求写某个设备、点位和数值时才写入，并且只写用户指定的点位和值。
2. 写入前用 `tags` 确认点位 `writable: true`，必要时先 `read` 当前值；不要修改点位文件的 `writable`、地址或类型来绕过限制。
3. 写入必须显式加 `--enable-writes`；不要把它当成默认参数，也不要替用户擅自加上。
4. 写入返回 `status: "Uncertain"`（退出码 3）表示结果不确定：**禁止自动重试或重发**，立即告知用户先核对设备实际值。
5. 不写急停、联锁、复位、脉冲、启动/停止等安全或动作命令点，除非用户明确说明是测试点位并授权。
6. 不要输出或记录 `devices.json` 中 `settings` 的密码、密钥等凭据；只输出 CLI 的 tags/read/status 结果。
7. 默认不暴露原始协议地址；仅在调试地址映射时使用 `--show-addresses`。
8. `Succeeded` 只表示写入调用已返回，不等于机械动作完成或回读一致；需要确认时先 `read` 或让用户核对设备。

写入示例（仅在用户明确授权后）：

```powershell
pwsh -NoProfile -File $cli write --config Config/devices.json --device plc1 --tag Setpoint --value 12 --enable-writes --json
```

### 结果与退出码

- `--json`：stdout 只输出一个 JSON 对象；错误也是 `{"error":"..."}`；`--pretty` 可美化。
- 退出码：`0` 成功；`1` 参数、配置、通信或写入失败；`2` 读取完成但至少一个点位不是 `Good`；`3` 写入结果不确定（禁止重试）；`130` 用户取消。
- 读取结果为 `Bad` 时 `value` 可能缺失，不能当成 `0` 或 `false`；以 `quality` 和 `errorMessage` 为准。

## 仓库开发

- 目标框架 .NET 8；模块边界和配置模型见 `docs/architecture.md`；完整方法示例见 `docs/sdk-recipes.md` 和 `docs/api/README.md`。
- 协议程序集之间互不引用，也不引用聚合 `InduLink`；新增协议按 `InduLinkProtocolProvider<T>` 实现并注册到 `InduLinkSdk.CreateDefault`，同步补测试和文档。
- 构建与测试（仓库根目录）：

```powershell
dotnet build Total.sln -c Release
dotnet test InduLink.Tests/InduLink.Tests.csproj -c Release
dotnet test InduLink.Demo.Tests/InduLink.Demo.Tests.csproj -c Release
dotnet test InduLink.Tests/InduLink.Tests.csproj -c Release --filter "TestCategory=Cli"
```

- 遵守用户编码规范和仓库现有风格：中文注释、4 空格缩进、局部变量 snake_case、私有字段 `_snake_case`、公共成员 PascalCase；不做无关重构和格式化。
- 修改协议、写入、重连、取消或存储逻辑时，按 `docs/engineering-notes.md` 与 `docs/reliability-regressions.md` 检查超时、取消、断线重连、写入不确定不重试、旧连接回调隔离和资源释放。
- 本地模拟和测试通过不等于现场验收；不要编造设备地址、点位或测试结果。写入改动需补模拟器测试；真实现场写入需用户授权。
- 修改前检查 `git status`；只提交本次任务相关文件，不覆盖用户本地修改；验证后按用户要求提交和推送。

## 参考

- `references/device-cli.md`：CLI 全部选项、JSON 字段、配置示例、退出码与安全说明。
- `references/development.md`：仓库结构、构建测试、协议扩展、常见坑和文档索引。
- 仓库文档：`docs/cli.md`、`docs/architecture.md`、`docs/sdk-recipes.md`、`docs/engineering-notes.md`。
