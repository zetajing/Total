# 集成能力

本页集中说明 SDK 的开放式 MES HTTP JSON、MQTT Broker、工业 Web 网关、WebSocket 和 FTP/FTPS。MES 与新工业 Web 网关是两套独立能力：MES 继续使用原有 `8080/8081` 配置，工业 Web 网关默认使用 `8088`，可以同时运行。

## MES HTTP JSON

完整命令行程序见 [MES 请求与业务码判断](sdk-recipes.md#mes-请求)。下面的片段只演示发送。

MES 不内置 FACHECK、FATRACK、FANUM 或其他固定业务流程，只提供开放式 JSON 发送和接收。

发送端：

```csharp
using (var mes = new MesHttpClient(new MesHttpClientOptions
{
    BaseUrl = "http://127.0.0.1:8080/api/",
    TimeoutMilliseconds = 5000,
    MaxRetries = 0
}))
{
    var response = await mes.SendJsonAsync(
        "events/upload",
        "{\"deviceNo\":\"001\",\"value\":12}",
        CancellationToken.None);
}
```

`SendJsonAsync` 只接受 BaseUrl 下的安全相对端点，根节点必须是 JSON 对象；验证后正文仍按调用方原始空格和字段顺序进行 UTF-8 POST，不重新序列化。`Content-Type` 和 `Accept` 为 `application/json`。2xx/3xx/4xx 原样返回；默认不重试，只有显式配置时才对 5xx、网络错误和超时进行有界重试，避免重复执行非幂等 POST。

调用方可设置 `ReturnServerErrorResponse = true`，在重试用尽后读取最后一次 5xx 的 HTTP 状态码和原始正文。可以用 `response.ReadBusinessResult("code")` 提取业务码和提示，结合 HTTP 状态及现场约定的成功码判断结果。

WPF Demo 的 MES 页支持填写相对端点和 JSON 正文。发送后可查看 HTTP 状态和原始回包。需要查看业务结果时，可根据服务端约定配置 `businessCodeField` 和 `businessSuccessCode`。

`MesJsonReceiver` 通过 `HttpListener` 接收任意相对路径的 POST JSON 对象，默认只监听本机。非本机监听必须使用 HTTPS 并配置 Authorization 请求头完整值。

可选的 `AllowedOrigins` 列表为空时不限制 Origin；配置后，带 Origin 的请求必须命中白名单。不带 Origin 的请求仍需通过 Authorization 检查。

接收器支持正文上限、处理超时和自定义 JSON 响应。`MaxConcurrentRequests` 默认 32；超过上限快速返回 JSON `429`。已超时但未真正退出的处理器继续受跟踪并占用容量，避免慢处理器造成无界任务累积。

## 安全默认值

- MQTT Broker 默认监听 `127.0.0.1:1883`，Web 网关默认监听 `http://127.0.0.1:8088/`，都不会自动启动。
- WebAPI 和 Tag WebSocket 必须使用 `X-Industrial-Api-Key`。
- 非本机 MQTT 监听必须启用 TLS；非本机 Web 监听必须使用 HTTPS/WSS、API Key 和非空 Origin 白名单。
- 对外访问只接受 `devices.json` 点表中的命名 Tag。原始地址读取默认关闭，不提供原始地址写入接口。
- 远程写入必须同时满足 `enableRemoteWrites=true` 和目标 Tag 的 `writable=true`；旧点表缺少 `writable` 时按 `false` 处理。
- MQTT、WebAPI、FTP 的密码或 API Key 不写入普通 JSON。Demo 使用 Windows DPAPI CurrentUser 保护密钥，配置只保存密钥名称。

## network-services.json

Demo 输出目录使用 `Config/network-services.json`：

```json
{
  "version": 1,
  "mqttBroker": {
    "autoStart": false,
    "bindAddress": "127.0.0.1",
    "port": 1883,
    "useTls": false,
    "tlsPort": 8883,
    "username": "industrial",
    "passwordSecretName": "mqtt.broker.password"
  },
  "webGateway": {
    "autoStart": false,
    "listenPrefix": "http://127.0.0.1:8088/",
    "apiKeySecretName": "web.api-key",
    "enableRemoteWrites": false,
    "allowRawAddressReads": false,
    "exposeRawAddresses": false,
    "allowedOrigins": []
  },
  "ftp": {
    "host": "127.0.0.1",
    "port": 21,
    "username": "industrial",
    "passwordSecretName": "ftp.password",
    "useTls": true,
    "allowInsecureFtp": false,
    "passiveMode": true,
    "remoteRoot": "/"
  }
}
```

DPAPI 文件位于应用状态目录的 `network-secrets` 子目录，只能由同一 Windows 用户上下文解密。迁移到另一用户或机器后，应在界面重新录入密钥。日志和请求审计不会记录密码、API Key、认证头或请求正文。

点表可按 JSON 或 CSV 设置远程写权限：

```json
{
  "name": "SetPoint",
  "address": "DB1.DBW2",
  "dataType": "int16",
  "length": 1,
  "writable": true
}
```

CSV 使用 `writable` 列，值为 `true` 或 `false`。

## MQTT 客户端与 Broker

MQTT 客户端支持连接超时、KeepAlive、遗嘱、持久/清理会话、TLS 证书校验、通配 Topic 消息事件，以及带指数退避和订阅恢复的自动重连。内嵌 Broker 默认禁用匿名连接，并支持账号密码、发布/订阅 ACL、客户端会话和服务端发布。

工业 Tag 网关固定使用以下 Topic：

| Topic | 用途 |
| --- | --- |
| `industrial/v1/devices/{device}/tags/{tag}` | 保留的 Tag 快照和变化值 |
| `industrial/v1/devices/{device}/state` | 保留的设备状态 |
| `industrial/v1/requests/{clientId}/read` | 批量读取命令 |
| `industrial/v1/requests/{clientId}/write` | 批量写入命令 |
| `industrial/v1/responses/{clientId}/{correlationId}` | 逐请求响应 |
| `industrial/v1/gateway/heartbeat` | 网关心跳 |

设备名、Tag 名、客户端 ID 和关联 ID 作为 Topic 段时会 URL 编码。客户端只能发布到与自己 MQTT ClientId 相同的 request Topic，也只能订阅自己的 response Topic、设备快照和心跳。

读取命令示例：

```json
{
  "correlationId": "read-001",
  "items": [
    { "device": "s7plc", "tag": "Temperature" },
    { "device": "s7plc", "tag": "Running" }
  ]
}
```

写入命令在 item 中增加 `value`。认证成功不代表拥有任意 PLC 写权限，网关仍逐项执行全局写开关和 `writable` 检查。

### MQTT 队列与写入去重

命令、点位变化和设备状态各有独立的有界队列。`MaxPendingWorkItems` 默认每类 256，包含执行中的任务。命令和点位各有 `MaxConcurrentCommands` 个消费者（默认 4 个），状态按顺序单独发送。队列满时拒收新任务并记录警告。停机时取消执行中的任务，未执行的任务不会带到下次启动。

在 `MqttTagGatewayOptions` 中将 `EnableCommandDeduplication` 设为 `true` 可启用写入去重。默认关闭。启用后每次新写入都要提供唯一的 `correlationId`，重试同一笔写入时保持编号、点位顺序和值不变。

| 情况 | 返回结果 |
| --- | --- |
| 同一客户端重复提交相同编号、相同内容 | 等待执行中的写入或复用原响应，包括原有逐项状态 |
| 同一编号但内容不同 | `correlation_conflict`，不执行 |
| 缺少请求编号 | `missing_correlation_id`，不执行 |
| 缓存已满且没有过期项 | `command_cache_full`，拒绝新写入，仍可查询已有结果 |
| 底层写入抛出异常，结果无法确认 | `write_uncertain`，先核实设备状态 |

`MaxCachedCommands` 默认 10000，包含执行中的写入。`CommandCacheDuration` 默认从写入完成起计 5 分钟。缓存仅属于当前桥接实例，过期、重建实例或进程重启后可能再次执行。重要业务应在接收端持久化业务编号和执行结果。读取命令不参与去重。

## HTTP/HTTPS 与 WebAPI

`InduLink.Web.Http.IHttpApiClient` 支持 GET、POST、PUT、PATCH、DELETE 及其他 `HttpMethod`，可发送 JSON、文本或二进制，支持自定义 Header、取消、超时和响应大小上限。

工业 Web 网关提供：

| 方法和路径 | 功能 |
| --- | --- |
| `GET /api/v1/health` | 网关健康状态 |
| `GET /api/v1/devices` | 已配置设备 |
| `GET /api/v1/devices/{device}/tags` | 指定设备的命名 Tag |
| `POST /api/v1/read` | 批量读取 Tag |
| `POST /api/v1/write` | 批量写入可写 Tag |
| `POST /api/v1/read-address` | 原始地址读取，默认禁用 |
| `GET /ws/v1/tags` | Tag WebSocket 升级入口 |

请求必须携带：

```text
X-Industrial-Api-Key: <DPAPI 中配置的 API Key>
Content-Type: application/json
```

读取正文：

```json
{
  "correlationId": "http-read-001",
  "items": [
    { "device": "s7plc", "tag": "Temperature" }
  ]
}
```

响应逐项包含设备、Tag、数据类型、值、质量、UTC 时间和错误信息。网关区分无效请求、未认证、无权限、请求过大、并发过多和内部错误，对应 400、401、403、413、429 和 500。

## WebSocket

独立 WebSocket 客户端和服务端支持文本、二进制、消息分片重组、串行发送、消息大小限制、关闭握手和客户端自动重连。Tag WebSocket 建立后可发送：

```json
{
  "type": "subscribe",
  "correlationId": "sub-001",
  "items": [
    { "device": "s7plc", "tag": "Temperature" }
  ]
}
```

网关先校验整批订阅。新增点位在快照成功发送后生效。校验失败、读取抛出异常或
发送快照失败时，不保留新增订阅。等待首帧期间，每个新增点位只暂存最新变化。
客户端不应依赖这个通道保存每次变化。服务停止时会直接终止尚未结束的会话。

服务器先返回 `snapshot`，随后只在值、质量或状态改变时发送 `change`；还支持 `unsubscribe` 和 `ping`，并定期发送应用层 `heartbeat`。单会话订阅数量、消息大小、会话数量和慢客户端积压均有上限。

浏览器原生 WebSocket API 不能设置自定义 `X-Industrial-Api-Key` Header，因此当前入口面向 WPF、服务程序等原生客户端。v1 不把 API Key 放入 URL，避免密钥进入浏览历史和代理日志。

## 远程 HTTPS

SDK 和 Demo 不会自动执行管理员命令。监听非本机前缀时，管理员需显式配置 URL ACL、证书绑定和防火墙：

```powershell
netsh http add urlacl url=https://+:8088/ user="DOMAIN\\InduLinkUser"
netsh http add sslcert ipport=0.0.0.0:8088 certhash=<证书指纹> appid="{11111111-2222-3333-4444-555555555555}"
```

用户、地址、端口、证书和 AppId 必须按部署环境替换；`allowedOrigins` 应明确列出允许的 Web Origin，不要在生产环境使用 `*`。

## FTP/FTPS

`InduLink.FileTransfer.Ftp.IFtpFileClient` 基于 FluentFTP，支持连接/断开、健康检查、能力探测、目录浏览/创建、上传/下载/删除/重命名、断点续传、进度、取消和服务端校验和。默认采用“临时文件上传、校验、远端改名”的原子上传流程。

普通下载先写入目标目录中的随机 `.part` 文件，传输及可用的校验完成后再替换目标。取消、校验失败或提交失败时会尝试清理临时文件。
`Overwrite=false` 在提交时仍生效。需为临时文件预留磁盘空间，进程被强制终止可能留下临时文件。
`Resume=true` 直接续写目标文件，失败后保留部分数据供下次续传。若服务器不支持校验，仍会提交下载结果，此时 `WasVerified=false`。

客户端默认使用显式 FTPS 和被动模式。[FtpClientOptions](../InduLink.FileTransfer.Ftp/Ftp/FtpClientOptions.cs) 通过 `SecurityMode` 选择连接模式。明文 FTP 必须同时设置 `SecurityMode = FtpSecurityMode.Plain` 和 `AllowInsecureFtp = true`。`RootPath` 是客户端可见根目录，路径规范化会拒绝原始或多重 URL 编码的 `..` 越界。见[显式 FTPS 目录查询](api/practice.md#09-httpwebsocket-与-ftp)。

项目不内嵌 FTP Server，也不远程管理 IIS FTP 或 FileZilla；SFTP 属于 SSH 文件传输，v1 不支持。真实 FTP/FTPS 集成测试默认跳过，可设置 `INDUSTRIAL_FTP_TEST_HOST` 后再配置端口、账号、密码、安全级别、根目录和证书指纹执行。

## 常用网络方法速查

| 对象和调用 | 返回与处理 |
| --- | --- |
| [HttpApiClient](../InduLink.Web/Http/HttpApiClient.cs) 的 SendAsync(request, token) | 等待得到 HttpApiResponse。请求的 Method、Uri、Headers、Content 和 ContentType 按服务端约定填写，限制响应大小。 |
| [WebSocket 客户端](../InduLink.Web/WebSockets/InduLinkWebSocketClient.cs) 的 ConnectAsync、SendTextAsync、SendBinaryAsync、CloseAsync | 等待连接完成后发送 string 或 byte[]，各方法最后传取消令牌。结束时关闭并释放。 |
| [WebSocket 服务端](../InduLink.Web/WebSockets/InduLinkWebSocketServer.cs) 的 SendTextAsync(sessionId, text, token) | 按会话发送，重连后核对新会话。BroadcastTextAsync(text, token) 会面向多个连接。 |
| [FTP 客户端](../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.cs) 的 CheckHealthAsync(token)、ProbeCapabilitiesAsync(token) | 分别返回 FtpClientHealth 和 FtpServerCapabilities。连接成功后再核对服务端可用功能。 |
| [UploadFileAsync](../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.Transfers.cs) | 依次传本地路径、远端路径、FtpUploadOptions、进度对象、取消令牌，等待 FtpTransferResult。 |
| DownloadFileAsync | 依次传远端路径、本地路径、FtpDownloadOptions、进度对象、取消令牌。检查 WasVerified 后再按业务要求接收文件。 |

## v1 边界

本阶段不包含嵌入式 FTP Server、SFTP、Swagger、静态网站托管或 Windows Service。SDK 服务接口保持独立，后续可以承载到 Windows Service，而不改变现有 MES HTTP JSON 行为。
