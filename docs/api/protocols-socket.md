# InduLink.Protocols.Socket 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../sdk-recipes.md#socket-收发) · [异常处理](troubleshooting.md)

引用 `InduLink.Protocols.Socket`。下面按声明类型列出 7 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [ISocketProtocolAdapter](#isocketprotocoladapter) · 2 项
- [SocketBridgeClient](#socketbridgeclient) · 1 项
- [TcpSocketServerHost](#tcpsocketserverhost) · 4 项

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

## TcpSocketServerHost

命名空间 `InduLink.Protocols.Socket`。

### TcpSocketServerHost 构造函数 · 4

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
public static class TcpSocketServerHostExample4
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

### Dispose · 5

释放服务器占用的资源，停止监听并关闭所有会话。

`void Dispose()` · [源码](../../InduLink.Protocols.Socket/Socket/SocketBridge.cs#L216)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpSocketServerHostExample5
{
    public static void DisposeTarget(
        InduLink.Protocols.Socket.TcpSocketServerHost target)
    {
        target.Dispose();
    }
}
```

</details>

### StartAsync · 6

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
public static class TcpSocketServerHostExample6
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

### StopAsync · 7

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
public static class TcpSocketServerHostExample7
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
