# InduLink.Protocols.OpcUa 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../protocol-console.md#opc-ua) · [异常处理](troubleshooting.md)

引用 `InduLink.Protocols.OpcUa`。下面按声明类型列出 4 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [OpcUaClient](#opcuaclient) · 4 项

## OpcUaClient

命名空间 `InduLink.Protocols.OpcUa`。

### OpcUaClient 构造函数 · 1

用给定参数构造 OpcUaClient，调用方负责管理实例的生命周期。

`OpcUaClient(OpcUaClientOptions options, IInduLinkLogger logger = null, IPollingScheduler pollingScheduler = null)` · [源码](../../InduLink.Protocols.OpcUa/OpcUa/OpcUaClient.cs#L50)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Protocols.OpcUa.OpcUaClientOptions` | 本次操作的配置，见参数类型定义 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |
| `pollingScheduler` | `InduLink.Abstractions.IPollingScheduler` | 调度订阅的轮询器 |

**返回**　返回新建的 `InduLink.Protocols.OpcUa.OpcUaClient` 实例。

声明或方法体中可见的异常包括 `ArgumentException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new OpcUaClient(options, logger, pollingScheduler);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class OpcUaClientExample1
{
    public static InduLink.Protocols.OpcUa.OpcUaClient CreateOpcUaClient(
        InduLink.Protocols.OpcUa.OpcUaClientOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger,
        InduLink.Abstractions.IPollingScheduler pollingScheduler)
    {
        return new InduLink.Protocols.OpcUa.OpcUaClient(options, logger, pollingScheduler);
    }
}
```

</details>

### ParseNodeId · 2

解析 OPC UA 节点标识，核对命名空间索引和标识类型。

`static NodeId ParseNodeId(string address)` · [源码](../../InduLink.Protocols.OpcUa/OpcUa/OpcUaClient.Values.cs#L75)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回 `Opc.Ua.NodeId`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `InduLinkAddressParseException`。

**直接调用**　`var result = OpcUaClient.ParseNodeId(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class OpcUaClientExample2
{
    public static Opc.Ua.NodeId ParseNodeId(
        string address)
    {
        return InduLink.Protocols.OpcUa.OpcUaClient.ParseNodeId(address);
    }
}
```

</details>

### SubscribeNativeAsync · 3

直接使用协议原生订阅，保存返回的标识。

`Task<string> SubscribeNativeAsync(SubscriptionRequest request, EventHandler<SubscriptionEvent> handler, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.OpcUa/OpcUa/OpcUaClient.Subscriptions.cs#L21)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.SubscriptionRequest` | 包含目标和操作参数的请求 |
| `handler` | `System.EventHandler<InduLink.Abstractions.SubscriptionEvent>` | 接收事件的回调，避免阻塞工作线程 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `string`。

**注意**　保存订阅标识或流实例，在停止时取消订阅并释放。回调不要直接写界面。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`、`InvalidOperationException`。

**直接调用**　`var result = await target.SubscribeNativeAsync(request, handler, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class OpcUaClientExample3
{
    public static System.Threading.Tasks.Task<string> SubscribeNativeAsync(
        InduLink.Protocols.OpcUa.OpcUaClient target,
        InduLink.Abstractions.SubscriptionRequest request,
        System.EventHandler<InduLink.Abstractions.SubscriptionEvent> handler,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SubscribeNativeAsync(request, handler, cancellationToken);
    }
}
```

</details>

### TryUnsubscribeNativeAsync · 4

尝试移除原生订阅，检查返回值确定是否处理。

`Task<bool> TryUnsubscribeNativeAsync(string subscriptionId, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.OpcUa/OpcUa/OpcUaClient.Subscriptions.cs#L71)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `subscriptionId` | `string` | 注册时返回的订阅标识 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `bool`。

**直接调用**　`var result = await target.TryUnsubscribeNativeAsync(subscriptionId, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class OpcUaClientExample4
{
    public static System.Threading.Tasks.Task<bool> TryUnsubscribeNativeAsync(
        InduLink.Protocols.OpcUa.OpcUaClient target,
        string subscriptionId,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.TryUnsubscribeNativeAsync(subscriptionId, cancellationToken);
    }
}
```

</details>
