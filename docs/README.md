# 文档总览

[八批通信示例与中文手册](api/device-guide/README.md) · [TCP Server 与 Client 持续收发、重连及双窗体联调](api/tcp-messages.md)

从 [十批开发手册](api/README.md) 按模块查找方法、重载、参数和代码。需要完整项目入口时看 [实战示例](api/practice.md)、[多设备 WinForms 窗体](api/winforms.md)。遇到异常先查 [症状与处理](api/troubleshooting.md)。

本目录按“使用、集成、维护”组织。协议和存储不再拆成大量单页，相关内容集中在主题文档中，便于搜索、复制和更新。

## 使用 SDK

| 需求 | 文档 |
| --- | --- |
| 从零建立项目、选择方法、复制完整程序 | [SDK 开发手册](sdk-recipes.md) · [方法速查](sdk-recipes.md#方法速查) |
| 区分单点、批量、写入确认与回读 | [读取](sdk-recipes.md#单点和批量读取) · [写入](sdk-recipes.md#写入与核对) |
| 管理多台设备，区分缓存与直接读取 | [设备宿主](sdk-recipes.md#设备宿主) |
| TCP 本机回环、粘包和拆包 | [Socket 收发](sdk-recipes.md#socket-收发) |
| 按业务码判断 MES 请求，查询历史记录 | [MES 请求](sdk-recipes.md#mes-请求) · [历史数据](sdk-recipes.md#历史数据) |
| 了解模块边界、命名空间、配置和运行时 | [架构与配置](architecture.md) |
| 复制 S7 单次读取、周期订阅、缓存过期和 WinForms 启停代码 | [只读采集手册](polling.md) |
| 复制单协议 Options + Client 示例 | [协议参考](protocols.md) |
| 从控制台接入 ADS，读取基础类型、字符串、时间和数组 | [ADS 控制台实战](protocols.md#ads-控制台实战) |
| 在未安装 TwinCAT 的机器上部署独立 ADS Router | [TwinCAT ADS](protocols.md#twincat-ads) |
| 从控制台接入 Modbus TCP/RTU、S7、MC、OPC UA、MQTT、Redis | [其他协议控制台实战](protocol-console.md) |
| 接入 SQL Server 或 MySQL 历史库 | [历史存储](storage.md) |
| 接入 MES、HTTP、MQTT Broker、WebSocket、FTP | [集成能力](integrations.md) |
| 在没有实体 PLC 时验证 S7 Demo | [Snap7Server 本地虚拟 PLC](snap7-server.md) |
| 启动 Modbus TCP / OPC UA 虚拟服务并编辑点位 | [本地虚拟协议服务](protocol-simulators.md) |
| 通过命令行或 DSH skill 查看/读写设备点位 | [命令行工具与项目 Skill](cli.md) |

## 维护项目

修改公共 API 后，在根目录执行 `powershell -NoProfile -File ./tools/Test-DocExamples.ps1`。[脚本](../tools/Test-DocExamples.ps1)只编译选定的完整示例，[覆盖范围](sdk-recipes.md#如何验证代码)不含全部行内片段和真实设备验证。

| 需求 | 文档 |
| --- | --- |
| 查看稳定性设计、协议审查和验证边界 | [工程记录](engineering-notes.md) |
| 查看构建、测试和 Demo | [根目录 README](../README.md) |
| 使用 S7 字符串触发记录器 | [S7TriggerRecorder 使用说明](../S7TriggerRecorder/使用说明.md) |

## 文档约定

- 根目录 README 只保留项目定位、快速开始和入口链接。
- `architecture.md` 记录当前设计，不记录易过期的 Git 提交号。
- `protocols.md` 和 `storage.md` 以可复制示例为主；示例地址、账号和密码都是占位值。
- `protocol-console.md` 提供其他协议的完整控制台入口、类型对照和排错，配合 `protocols.md` 的能力与配置说明使用。
- `engineering-notes.md` 区分“已完成”“待验证”和“后续建议”，避免把历史建议误读为当前功能。
- 代码、配置和现场观察优先于文档中的旧示例；当公开 API 变化时，先更新主题文档再更新入口。
