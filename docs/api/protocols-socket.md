# InduLink.Protocols.Socket 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../sdk-recipes.md#socket-收发) · [异常处理](troubleshooting.md)

引用 `InduLink.Protocols.Socket`。下面按声明类型列出 29 个公开方法和构造函数，重载分别展示。事件式端点的属性、事件、分帧和重连策略见[消息收发手册](tcp-messages.md)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [ISocketProtocolAdapter](#isocketprotocoladapter) · 2 项
- [SocketBridgeClient](#socketbridgeclient) · 1 项
- [TcpMessageClient](#tcpmessageclient) · 6 项
- [TcpMessageEndpoint](#tcpmessageendpoint) · 1 项
- [TcpMessageServer](#tcpmessageserver) · 5 项
- [TcpMessageSession](#tcpmessagesession) · 3 项
- [TcpSocketServerHost](#tcpsocketserverhost) · 4 项
- [SerialMessageClient](#serialmessageclient) · 7 项

## ISocketProtocolAdapter

命名空间 `InduLink.Protocols.Socket`。

### ReadAsync · 1

通过指定的传输层客户端从远程设备读取数据。

`Task<DataValue> ReadAsync(ITransportClient transportClient, ReadRequest request, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Socket/Socket/SocketBridge.cs#L26)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `transportClient` | `InduLink.Transport.ITransportClient` | 传输层客户端实例，用于发送和接收数据。 |
| `request` | `InduLink.Abstractions.ReadRequest` | 读取请求，包含地址等参数。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 取消令牌。 |

**返回**　包含读取结果的数据值。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await target.ReadAsync(transportClient, request, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ISocketProtocolAdapterExample1
{
    public static System.Threading.Tasks.Task<InduLink.Abstractions.DataValue> ReadAsync(
        InduLink.Protocols.Socket.ISocketProtocolAdapter target,
        InduLink.Transport.ITransportClient transportClient,
        InduLink.Abstractions.ReadRequest request,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAsync(transportClient, request, cancellationToken);
    }
}
```

</details>

### WriteAsync · 2

通过指定的传输层客户端向远程设备写入数据。

`Task WriteAsync(ITransportClient transportClient, WriteRequest request, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Socket/Socket/SocketBridge.cs#L34)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `transportClient` | `InduLink.Transport.ITransportClient` | 传输层客户端实例，用于发送和接收数据。 |
| `request` | `InduLink.Abstractions.WriteRequest` | 写入请求，包含地址和待写入的值。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 取消令牌。 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.WriteAsync(transportClient, request, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ISocketProtocolAdapterExample2
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Protocols.Socket.ISocketProtocolAdapter target,
        InduLink.Transport.ITransportClient transportClient,
        InduLink.Abstractions.WriteRequest request,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteAsync(transportClient, request, cancellationToken);
    }
}
```

</details>

## SocketBridgeClient

命名空间 `InduLink.Protocols.Socket`。

### SocketBridgeClient 构造函数 · 3

用给定参数构造 SocketBridgeClient，调用方负责管理实例的生命周期。

`SocketBridgeClient(SocketBridgeClientOptions options, ISocketProtocolAdapter adapter, IInduLinkLogger logger = null, IPollingScheduler pollingScheduler = null)` · [源码](../../InduLink.Protocols.Socket/Socket/SocketBridge.cs#L65)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Protocols.Socket.SocketBridgeClientOptions` | Socket 桥接客户端配置选项。 |
| `adapter` | `InduLink.Protocols.Socket.ISocketProtocolAdapter` | Socket 协议适配器，负责具体的协议解析。 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 可选的日志记录器实例。 |
| `pollingScheduler` | `InduLink.Abstractions.IPollingScheduler` | 可选的轮询调度器实例。 |

**返回**　返回新建的 `InduLink.Protocols.Socket.SocketBridgeClient` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new SocketBridgeClient(options, adapter, logger, pollingScheduler);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SocketBridgeClientExample3
{
    public static InduLink.Protocols.Socket.SocketBridgeClient CreateSocketBridgeClient(
        InduLink.Protocols.Socket.SocketBridgeClientOptions options,
        InduLink.Protocols.Socket.ISocketProtocolAdapter adapter,
        InduLink.Diagnostics.IInduLinkLogger logger,
        InduLink.Abstractions.IPollingScheduler pollingScheduler)
    {
        return new InduLink.Protocols.Socket.SocketBridgeClient(options, adapter, logger, pollingScheduler);
    }
}
```

</details>

## TcpMessageClient

命名空间 `InduLink.Protocols.Socket`。

### TcpMessageClient 构造函数 · 4

配置目标主机和端口。默认 UTF-8、CRLF 分帧，不自动重连。

`TcpMessageClient(string host, int port, TcpMessageOptions? options = null)` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageClient.cs#L18)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `host` | `string` | 目标主机名或 IP |
| `port` | `int` | 服务端口 |
| `options` | `InduLink.Protocols.Socket.TcpMessageOptions` | 可选编码、分帧、超时、重连及心跳设置 |

**返回**　返回新建的 `InduLink.Protocols.Socket.TcpMessageClient` 实例。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`。

**直接调用**　`var result = new TcpMessageClient(host, port, options);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageClientExample4
{
    public static InduLink.Protocols.Socket.TcpMessageClient CreateTcpMessageClient(
        string host,
        int port,
        InduLink.Protocols.Socket.TcpMessageOptions options)
    {
        return new InduLink.Protocols.Socket.TcpMessageClient(host, port, options);
    }
}
```

</details>

### ConnectAsync · 5

等待首次连接。初次失败直接抛出异常，成功后令牌不再控制后台任务。

`Task ConnectAsync(CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageClient.cs#L37)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

声明或方法体中可见的异常包括 `InvalidOperationException`。

**直接调用**　`await target.ConnectAsync(token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageClientExample5
{
    public static System.Threading.Tasks.Task ConnectAsync(
        InduLink.Protocols.Socket.TcpMessageClient target,
        System.Threading.CancellationToken token)
    {
        return target.ConnectAsync(token);
    }
}
```

</details>

### DisconnectAsync · 6

停止接收和重连，等待清理。取消令牌只取消等待。

`Task DisconnectAsync(CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageClient.cs#L45)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisconnectAsync(token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageClientExample6
{
    public static System.Threading.Tasks.Task DisconnectAsync(
        InduLink.Protocols.Socket.TcpMessageClient target,
        System.Threading.CancellationToken token)
    {
        return target.DisconnectAsync(token);
    }
}
```

</details>

### SendAsync · 7

发送一条二进制正文，未连接时直接失败。

`Task SendAsync(byte[] data, CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageClient.cs#L48)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `data` | `byte[]` | 正文原始字节，不需要附加帧头和结束符 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.SendAsync(data, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageClientExample7
{
    public static System.Threading.Tasks.Task SendAsync(
        InduLink.Protocols.Socket.TcpMessageClient target,
        byte[] data,
        System.Threading.CancellationToken token)
    {
        return target.SendAsync(data, token);
    }
}
```

</details>

### SendHexAsync · 8

将十六进制文本转成字节后发送，允许空格分隔。

`Task SendHexAsync(string hex, CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageClient.cs#L56)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `hex` | `string` | 十六进制字节串，允许空格分隔 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.SendHexAsync(hex, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageClientExample8
{
    public static System.Threading.Tasks.Task SendHexAsync(
        InduLink.Protocols.Socket.TcpMessageClient target,
        string hex,
        System.Threading.CancellationToken token)
    {
        return target.SendHexAsync(hex, token);
    }
}
```

</details>

### SendTextAsync · 9

按配置的编码发送一条文本正文。

`Task SendTextAsync(string text, CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageClient.cs#L52)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `text` | `string` | 输入文本 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.SendTextAsync(text, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageClientExample9
{
    public static System.Threading.Tasks.Task SendTextAsync(
        InduLink.Protocols.Socket.TcpMessageClient target,
        string text,
        System.Threading.CancellationToken token)
    {
        return target.SendTextAsync(text, token);
    }
}
```

</details>

## TcpMessageEndpoint

命名空间 `InduLink.Protocols.Socket`。

### DisposeAsync · 10

请求停止并等待所有会话退出，释放后不能再启动。

`ValueTask DisposeAsync()` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageEndpoint.cs#L120)

无需传入参数。

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisposeAsync();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageEndpointExample10
{
    public static System.Threading.Tasks.ValueTask DisposeAsync(
        InduLink.Protocols.Socket.TcpMessageEndpoint target)
    {
        return target.DisposeAsync();
    }
}
```

</details>

## TcpMessageServer

命名空间 `InduLink.Protocols.Socket`。

### TcpMessageServer 构造函数 · 11

监听指定本地地址。端口 0 由系统分配，启动后读取 LocalEndPoint。

`TcpMessageServer(IPAddress address, int port, TcpMessageOptions? options = null)` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageServer.cs#L22)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `System.Net.IPAddress` | 本机绑定的 IP 地址，回环示例用 IPAddress.Loopback |
| `port` | `int` | 服务端口 |
| `options` | `InduLink.Protocols.Socket.TcpMessageOptions` | 可选编码、分帧、超时、重连及心跳设置 |

**返回**　返回新建的 `InduLink.Protocols.Socket.TcpMessageServer` 实例。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`。

**直接调用**　`var result = new TcpMessageServer(address, port, options);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageServerExample11
{
    public static InduLink.Protocols.Socket.TcpMessageServer CreateTcpMessageServer(
        System.Net.IPAddress address,
        int port,
        InduLink.Protocols.Socket.TcpMessageOptions options)
    {
        return new InduLink.Protocols.Socket.TcpMessageServer(address, port, options);
    }
}
```

</details>

### BroadcastAsync · 12

向当前会话快照广播正文。任一失败时任务失败，其他设备可能已收到，不能整批重发。

`Task BroadcastAsync(byte[] data, CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageServer.cs#L56)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `data` | `byte[]` | 正文原始字节，不需要附加帧头和结束符 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

声明或方法体中可见的异常包括 `InvalidOperationException`。

**直接调用**　`await target.BroadcastAsync(data, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageServerExample12
{
    public static System.Threading.Tasks.Task BroadcastAsync(
        InduLink.Protocols.Socket.TcpMessageServer target,
        byte[] data,
        System.Threading.CancellationToken token)
    {
        return target.BroadcastAsync(data, token);
    }
}
```

</details>

### SendAsync · 13

向指定会话发送正文，会话已断开时失败，不会转发给重连后的设备。

`Task SendAsync(Guid session_id, byte[] data, CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageServer.cs#L48)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `session_id` | `System.Guid` | 目标会话的 Id，重连后请重新选择 |
| `data` | `byte[]` | 正文原始字节，不需要附加帧头和结束符 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `KeyNotFoundException`。

**直接调用**　`await target.SendAsync(session_id, data, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageServerExample13
{
    public static System.Threading.Tasks.Task SendAsync(
        InduLink.Protocols.Socket.TcpMessageServer target,
        System.Guid session_id,
        byte[] data,
        System.Threading.CancellationToken token)
    {
        return target.SendAsync(session_id, data, token);
    }
}
```

</details>

### StartAsync · 14

启动监听，重复启动不会创建第二个接受循环。

`Task StartAsync(CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageServer.cs#L42)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.StartAsync(token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageServerExample14
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Protocols.Socket.TcpMessageServer target,
        System.Threading.CancellationToken token)
    {
        return target.StartAsync(token);
    }
}
```

</details>

### StopAsync · 15

停止接入并等待会话结束。取消令牌只取消等待。

`Task StopAsync(CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageServer.cs#L45)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageServerExample15
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Protocols.Socket.TcpMessageServer target,
        System.Threading.CancellationToken token)
    {
        return target.StopAsync(token);
    }
}
```

</details>

## TcpMessageSession

命名空间 `InduLink.Protocols.Socket`。

### SendAsync · 16

发送一条正文，自动分帧。写入期间失败会终止本会话，不会重发。

`Task SendAsync(byte[] data, CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageSession.cs#L81)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `data` | `byte[]` | 正文原始字节，不需要附加帧头和结束符 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.SendAsync(data, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageSessionExample16
{
    public static System.Threading.Tasks.Task SendAsync(
        InduLink.Protocols.Socket.TcpMessageSession target,
        byte[] data,
        System.Threading.CancellationToken token)
    {
        return target.SendAsync(data, token);
    }
}
```

</details>

### SendHexAsync · 17

发送十六进制正文，允许空格分隔字节，例如 01 03 FF。

`Task SendHexAsync(string hex, CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageSession.cs#L95)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `hex` | `string` | 十六进制字节串，允许空格分隔 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.SendHexAsync(hex, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageSessionExample17
{
    public static System.Threading.Tasks.Task SendHexAsync(
        InduLink.Protocols.Socket.TcpMessageSession target,
        string hex,
        System.Threading.CancellationToken token)
    {
        return target.SendHexAsync(hex, token);
    }
}
```

</details>

### SendTextAsync · 18

按配置的编码发送文本，分隔符由分帧器添加。

`Task SendTextAsync(string text, CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/TcpMessageSession.cs#L89)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `text` | `string` | 输入文本 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.SendTextAsync(text, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpMessageSessionExample18
{
    public static System.Threading.Tasks.Task SendTextAsync(
        InduLink.Protocols.Socket.TcpMessageSession target,
        string text,
        System.Threading.CancellationToken token)
    {
        return target.SendTextAsync(text, token);
    }
}
```

</details>

## TcpSocketServerHost

命名空间 `InduLink.Protocols.Socket`。

### TcpSocketServerHost 构造函数 · 19

初始化 TcpSocketServerHost 的新实例。

`TcpSocketServerHost(IPAddress address, int port)` · [源码](../../InduLink.Protocols.Socket/Socket/SocketBridge.cs#L148)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `System.Net.IPAddress` | 本机绑定的 IP 地址，回环示例用 IPAddress.Loopback |
| `port` | `int` | 本机监听端口，避免与已有服务冲突 |

**返回**　返回新建的 `InduLink.Protocols.Socket.TcpSocketServerHost` 实例。

**直接调用**　`var result = new TcpSocketServerHost(address, port);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpSocketServerHostExample19
{
    public static InduLink.Protocols.Socket.TcpSocketServerHost CreateTcpSocketServerHost(
        System.Net.IPAddress address,
        int port)
    {
        return new InduLink.Protocols.Socket.TcpSocketServerHost(address, port);
    }
}
```

</details>

### Dispose · 20

释放服务器占用的资源，停止监听并关闭所有会话。

`void Dispose()` · [源码](../../InduLink.Protocols.Socket/Socket/SocketBridge.cs#L216)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpSocketServerHostExample20
{
    public static void DisposeTarget(
        InduLink.Protocols.Socket.TcpSocketServerHost target)
    {
        target.Dispose();
    }
}
```

</details>

### StartAsync · 21

启动 TCP 服务器，开始监听客户端连接。

`Task StartAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Socket/Socket/SocketBridge.cs#L198)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 取消令牌。 |

**返回**　表示异步操作的任务。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpSocketServerHostExample21
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Protocols.Socket.TcpSocketServerHost target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 22

停止 TCP 服务器，关闭所有客户端会话并停止监听。

`Task StopAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Socket/Socket/SocketBridge.cs#L208)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 取消令牌。 |

**返回**　表示异步操作的任务。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpSocketServerHostExample22
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Protocols.Socket.TcpSocketServerHost target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## SerialMessageClient

命名空间 `InduLink.Protocols.Socket`。

### SerialMessageClient 构造函数 · 23

用给定参数构造 SerialMessageClient，调用方负责管理实例的生命周期。

`SerialMessageClient(string port_name, int baud_rate = 9600, int data_bits = 8, Parity parity = Parity.None, StopBits stop_bits = StopBits.One)` · [源码](../../InduLink.Protocols.Socket/Socket/SerialMessageClient.cs#L50)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `port_name` | `string` | 串口名称，如 COM3 |
| `baud_rate` | `int` | 波特率，默认 9600，需与仪器一致 |
| `data_bits` | `int` | 每个字符的数据位数，默认 8 |
| `parity` | `System.IO.Ports.Parity` | 奇偶校验，默认 None |
| `stop_bits` | `System.IO.Ports.StopBits` | 停止位，默认 One |

**返回**　返回新建的 `InduLink.Protocols.Socket.SerialMessageClient` 实例。

**直接调用**　`var result = new SerialMessageClient(port_name, baud_rate, data_bits, parity, stop_bits);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SerialMessageClientExample23
{
    public static InduLink.Protocols.Socket.SerialMessageClient CreateSerialMessageClient(
        string port_name,
        int baud_rate,
        int data_bits,
        System.IO.Ports.Parity parity,
        System.IO.Ports.StopBits stop_bits)
    {
        return new InduLink.Protocols.Socket.SerialMessageClient(port_name, baud_rate, data_bits, parity, stop_bits);
    }
}
```

</details>

### CloseAsync · 24

停止接收和重开，等待当前读写退出后释放端口。

`Task CloseAsync()` · [源码](../../InduLink.Protocols.Socket/Socket/SerialMessageClient.cs#L234)

无需传入参数。

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.CloseAsync();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SerialMessageClientExample24
{
    public static System.Threading.Tasks.Task CloseAsync(
        InduLink.Protocols.Socket.SerialMessageClient target)
    {
        return target.CloseAsync();
    }
}
```

</details>

### DisposeAsync · 25

永久关闭此实例。

`ValueTask DisposeAsync()` · [源码](../../InduLink.Protocols.Socket/Socket/SerialMessageClient.cs#L244)

无需传入参数。

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisposeAsync();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SerialMessageClientExample25
{
    public static System.Threading.Tasks.ValueTask DisposeAsync(
        InduLink.Protocols.Socket.SerialMessageClient target)
    {
        return target.DisposeAsync();
    }
}
```

</details>

### OpenAsync · 26

打开并启动接收。首次打开失败向调用方抛出，token 仅控制启动。

`Task OpenAsync(CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/SerialMessageClient.cs#L83)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

声明或方法体中可见的异常包括 `InvalidOperationException`、`ArgumentException`、`ArgumentOutOfRangeException`。

**直接调用**　`await target.OpenAsync(token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SerialMessageClientExample26
{
    public static System.Threading.Tasks.Task OpenAsync(
        InduLink.Protocols.Socket.SerialMessageClient target,
        System.Threading.CancellationToken token)
    {
        return target.OpenAsync(token);
    }
}
```

</details>

### SendAsync · 27

串行发送。排队最多 2 秒，底层同步写开始后等待真实结果，不重发。

`Task SendAsync(byte[] data, CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/SerialMessageClient.cs#L215)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `data` | `byte[]` | 正文原始字节，不需要附加帧头和结束符 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `InvalidOperationException`、`TimeoutException`、`IOException`。

**直接调用**　`await target.SendAsync(data, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SerialMessageClientExample27
{
    public static System.Threading.Tasks.Task SendAsync(
        InduLink.Protocols.Socket.SerialMessageClient target,
        byte[] data,
        System.Threading.CancellationToken token)
    {
        return target.SendAsync(data, token);
    }
}
```

</details>

### SendHexAsync · 28

发送偶数位无空格十六进制负载。

`Task SendHexAsync(string hex, CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/SerialMessageClient.cs#L211)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `hex` | `string` | 十六进制字节串，允许空格分隔 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.SendHexAsync(hex, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SerialMessageClientExample28
{
    public static System.Threading.Tasks.Task SendHexAsync(
        InduLink.Protocols.Socket.SerialMessageClient target,
        string hex,
        System.Threading.CancellationToken token)
    {
        return target.SendHexAsync(hex, token);
    }
}
```

</details>

### SendTextAsync · 29

使用指定编码发送文本，自动封帧。

`Task SendTextAsync(string text, CancellationToken token = default)` · [源码](../../InduLink.Protocols.Socket/Socket/SerialMessageClient.cs#L207)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `text` | `string` | 输入文本 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.SendTextAsync(text, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SerialMessageClientExample29
{
    public static System.Threading.Tasks.Task SendTextAsync(
        InduLink.Protocols.Socket.SerialMessageClient target,
        string text,
        System.Threading.CancellationToken token)
    {
        return target.SendTextAsync(text, token);
    }
}
```

</details>
