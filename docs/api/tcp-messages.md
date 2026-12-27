# TCP 持续接收与双向发送

启动一次即可持续接收。窗体按钮事件返回后，InduLink 在后台等待数据。把服务端或客户端保存在窗体字段中，方便其他按钮发送、停止和释放。不要在启动按钮里用局部 `await using`，否则离开事件就会关闭连接。无需在 UI 中编写 `while (true)`。

## 两个窗口做第一次联调

1. 打开 [示例解决方案](../../samples/InduLink.Samples.sln)，分别运行 [TcpServerWinForms](../../samples/TcpServerWinForms) 和 [TcpClientWinForms](../../samples/TcpClientWinForms)。Windows 需要 .NET 8 桌面运行时。使用源码编译时安装 .NET 8 SDK。
2. 两端使用 127.0.0.1、9000、CRLF。先启动服务端，再连接客户端。回环地址只允许本机访问。若端口占用，两端改成同一个空闲端口。
3. 客户端以文本发送 TEST-001。服务端选择对应连接，回复 ACK-001。再启动第二个客户端，验证定向发送与广播的区别。用 HEX 输入 414243，文本应显示 ABC。
4. 客户端启用自动重连后，停止再启动服务端。重连成功会生成新会话，服务端需要重新选择目标。主动断开客户端后不会继续重连。

[窗体事件和关闭流程](../../samples/SharedTcpWinForms/MainForm.cs) · [服务端逻辑](../../samples/TcpServerWinForms/Protocol.cs) · [客户端逻辑](../../samples/TcpClientWinForms/Protocol.cs) · [逐方法签名与参数](protocols-socket.md)

## 可直接运行的完整程序

在仓库根目录运行以下 PowerShell 命令。将后面的整段 C# 覆盖到新项目 Program.cs，再执行 `dotnet run --project "$demo"`。

```powershell
$demo = Join-Path $env:TEMP ("TcpEvents-" + [guid]::NewGuid())
dotnet new console -f net8.0 -o $demo
dotnet add "$demo" reference ./InduLink.Protocols.Socket/InduLink.Protocols.Socket.csproj
```

下面用系统分配的端口自测，整次收发最多等待 10 秒。两个任务各取首条消息，便于观察顺序。实际持续接收时在 MessageReceived 中处理每一帧。

<!-- example: TcpEventsDemo InduLink.Protocols.Socket -->
```csharp
using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Protocols.Socket;

using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
var token = timeout.Token;
var request = new TaskCompletionSource<TcpMessageEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
var reply = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

await using var server = new TcpMessageServer(IPAddress.Loopback, 0);
server.MessageReceived += (_, message) => request.TrySetResult(message);
server.Error += (_, error) => request.TrySetException(error.Exception);
await server.StartAsync(token);

await using var client = new TcpMessageClient("127.0.0.1", server.LocalEndPoint!.Port);
client.MessageReceived += (_, message) => reply.TrySetResult(message.Text);
client.Error += (_, error) => reply.TrySetException(error.Exception);
await client.ConnectAsync(token);
await client.SendTextAsync("TEST-001", token);

// 只回复发来本条消息的连接，其他客户端不会收到。
var received = await request.Task.WaitAsync(token);
Console.WriteLine($"服务端收到 {received.Text}，HEX {received.Hex}");
await received.Session.SendTextAsync("ACK-001", token);
Console.WriteLine($"客户端收到 {await reply.Task.WaitAsync(token)}");

await client.DisconnectAsync();
await server.StopAsync();
```

## 连接、接收与停止

| 操作 | 调用与结果 |
| --- | --- |
| 启动监听 | `await server.StartAsync(token)` 成功后读取 LocalEndPoint。端口 0 可用于测试。IsRunning 表示后台任务运行，ClientCount 表示当前已连接数量，Sessions 是当时的快照。 |
| 发起连接 | `await client.ConnectAsync(token)` 首次失败由调用方处理。检查 IsConnected、IsReconnecting 和 Session。断线期间 Session 可能为空，检查后发送仍可能失败。 |
| 上线和下线 | Connected 和 Disconnected 的第二个参数是会话。用 Id 区分每次连接，用 RemoteEndPoint 显示对端。删除列表项时按 Id 删除，避免误删同地址的新连接。 |
| 收到消息 | MessageReceived 的第二个参数包含 Session、负载 Data、按配置解码的 Text 和十六进制 Hex。二进制协议使用 Data。不同会话可并发回调，回调应尽快返回。 |
| 异常 | Error 提供原始 Exception。监听或建连失败时 Session 可能为空。主动调用的异步方法也要 await 并处理异常。WinForms 更新控件用 BeginInvoke，关闭时检查窗体状态。 |
| 停止 | 客户端用 DisconnectAsync，服务端用 StopAsync。启动令牌只管启动，取消停止等待后后台清理可能仍在继续。关闭窗体时异步等待 DisposeAsync 完成，避免在回调中同步等待自身退出。 |

## 发送和应答

- `await client.SendTextAsync("ABC", token)` 按 Encoding 编码。`await client.SendHexAsync("414243", token)` 把十六进制转换为三个字节。`await client.SendAsync(new byte[] { 65, 66, 67 }, token)` 直接给出负载。三者都会使用配置的分帧器。
- 会话提供同名三种发送方法。回复原请求时保留消息的 Session。按列表选择发送可调用 `await server.SendAsync(session.Id, payload, token)`，其中 payload 是 byte[]。过期 Id 会报错，不会转发给重连后的新连接。
- `await server.BroadcastAsync(payload, token)` 向当前会话广播。没有客户端会抛异常。部分失败时其他连接可能已收到，禁止无条件重播。
- 本地写入完成只说明数据交给了网络栈。设备执行结果以业务应答为准。发送超时、取消或掉线时可能已经写出，库不会在重连后补发。涉及动作时先核实设备状态。
- 每个会话的 BytesReceived、BytesSent 统计线上字节，包含帧头、分隔符和心跳。LastReceivedUtc、LastSentUtc 是可空 UTC 时间。重新连接后按新会话统计。

## TcpMessageOptions 参数选择

在创建端点时把选项作为第三个参数传入。两端要约定相同的编码和分帧方式。

| 参数 | 默认值与调整依据 |
| --- | --- |
| Encoding | UTF-8。仅文本转换使用。二进制不需要转成字符串再发送。 |
| CreateFramer | 默认 CRLF，64 KiB 上限。每个连接创建独立分帧器，避免不同连接的半包混合。负载不要重复追加结束符，也不能包含未转义的结束符。 |
| ConnectTimeout、SendTimeout | 各 5 秒。分别约束建连和发送。等待设备业务应答的超时需要业务层单独设置。 |
| IdleTimeout | 默认关闭，安静的连接可以一直等待。启用后按接收字节判断空闲，只有发出数据不能证明对端在线。 |
| AutoReconnect、ReconnectDelay | 默认关闭，重试间隔 3 秒。用于首次连接成功后的意外掉线。首次失败需显式再次连接。 |
| HeartbeatInterval、HeartbeatPayload | 默认关闭。启用时同时指定周期和非空字节负载，按当前规则封帧。只在设备协议允许时使用。不会自动匹配 PONG，业务层需识别心跳回复。 |
| MaxClients | 服务端默认 100。根据现场并发连接数调整。 |

固定长度按字节计算，中文字符可能占多个字节。长度前缀需要双方约定字段宽度和字节序。示例窗体提供 LF、定长、2 或 4 字节大端长度和原始流等选项。设置 CreateFramer 为 null 时，每次读取返回任意一段字节，一次发送可能触发多次事件，多次发送也可能合在一起。此模式下不要逐段解码跨包中文。

原有 TcpSocketServerHost 和 SocketBridgeClient 继续可用。新旧监听器不要同时绑定同一地址和端口。示例使用明文 TCP，联调时使用隔离网络。
