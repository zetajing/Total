# InduLink.Gateway 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../integrations.md) · [异常处理](troubleshooting.md)

引用 `InduLink.Gateway`。下面按声明类型列出 15 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [IInduLinkWebGateway](#iindulinkwebgateway) · 2 项
- [IMqttTagGatewayBridge](#imqtttaggatewaybridge) · 2 项
- [InduLinkWebGateway](#indulinkwebgateway) · 4 项
- [InduLinkWebGatewayOptions](#indulinkwebgatewayoptions) · 1 项
- [MqttTagGatewayBridge](#mqtttaggatewaybridge) · 6 项

## IInduLinkWebGateway

命名空间 `InduLink.Web.Gateway`。

### StartAsync · 1

启动服务或后台处理，停止前不要重复启动。

`Task StartAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Gateway/Web/IInduLinkWebGateway.cs#L15)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkWebGatewayExample1
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Web.Gateway.IInduLinkWebGateway target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 2

请求停止并等待本次清理完成。

`Task StopAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Gateway/Web/IInduLinkWebGateway.cs#L16)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkWebGatewayExample2
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Web.Gateway.IInduLinkWebGateway target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## IMqttTagGatewayBridge

命名空间 `InduLink.Protocols.Mqtt`。

### StartAsync · 3

启动服务或后台处理，停止前不要重复启动。

`Task StartAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Gateway/Mqtt/MqttTagGatewayBridge.cs#L34)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IMqttTagGatewayBridgeExample3
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Protocols.Mqtt.IMqttTagGatewayBridge target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 4

请求停止并等待本次清理完成。

`Task StopAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Gateway/Mqtt/MqttTagGatewayBridge.cs#L35)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IMqttTagGatewayBridgeExample4
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Protocols.Mqtt.IMqttTagGatewayBridge target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## InduLinkWebGateway

命名空间 `InduLink.Web.Gateway`。

### InduLinkWebGateway 构造函数 · 5

创建 InduLinkWebGateway 实例，按下表提供初始化数据。

`InduLinkWebGateway(IInduLinkTagGateway tagGateway, InduLinkWebGatewayOptions options, IInduLinkLogger logger = null)` · [源码](../../InduLink.Gateway/Web/InduLinkWebGateway.cs#L43)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tagGateway` | `InduLink.Runtime.IInduLinkTagGateway` | 设备点表访问入口 |
| `options` | `InduLink.Web.Gateway.InduLinkWebGatewayOptions` | 本次操作的配置，见参数类型定义 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回新建的 `InduLink.Web.Gateway.InduLinkWebGateway` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new InduLinkWebGateway(tagGateway, options, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebGatewayExample5
{
    public static InduLink.Web.Gateway.InduLinkWebGateway CreateInduLinkWebGateway(
        InduLink.Runtime.IInduLinkTagGateway tagGateway,
        InduLink.Web.Gateway.InduLinkWebGatewayOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return new InduLink.Web.Gateway.InduLinkWebGateway(tagGateway, options, logger);
    }
}
```

</details>

### Dispose · 6

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Gateway/Web/InduLinkWebGateway.cs#L780)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebGatewayExample6
{
    public static void DisposeTarget(
        InduLink.Web.Gateway.InduLinkWebGateway target)
    {
        target.Dispose();
    }
}
```

</details>

### StartAsync · 7

启动服务或后台处理，停止前不要重复启动。

`Task StartAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Gateway/Web/InduLinkWebGateway.cs#L68)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebGatewayExample7
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Web.Gateway.InduLinkWebGateway target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 8

请求停止并等待本次清理完成。

`Task StopAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Gateway/Web/InduLinkWebGateway.cs#L94)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebGatewayExample8
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Web.Gateway.InduLinkWebGateway target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## InduLinkWebGatewayOptions

命名空间 `InduLink.Web.Gateway`。

### InduLinkWebGatewayOptions 构造函数 · 9

创建 InduLinkWebGatewayOptions 实例，按下表提供初始化数据。

`InduLinkWebGatewayOptions()` · [源码](../../InduLink.Gateway/Web/InduLinkWebGatewayOptions.cs#L9)

无需传入参数。

**返回**　返回新建的 `InduLink.Web.Gateway.InduLinkWebGatewayOptions` 实例。

**直接调用**　`var result = new InduLinkWebGatewayOptions();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebGatewayOptionsExample9
{
    public static InduLink.Web.Gateway.InduLinkWebGatewayOptions CreateInduLinkWebGatewayOptions()
    {
        return new InduLink.Web.Gateway.InduLinkWebGatewayOptions();
    }
}
```

</details>

## MqttTagGatewayBridge

命名空间 `InduLink.Protocols.Mqtt`。

### MqttTagGatewayBridge 构造函数 · 10

创建 MqttTagGatewayBridge 实例，按下表提供初始化数据。

`MqttTagGatewayBridge(IMqttBrokerService broker, IInduLinkTagGateway gateway, MqttTagGatewayOptions options = null, IInduLinkLogger logger = null)` · [源码](../../InduLink.Gateway/Mqtt/MqttTagGatewayBridge.cs#L56)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `broker` | `InduLink.Protocols.Mqtt.IMqttBrokerService` | MQTT 消息代理实例 |
| `gateway` | `InduLink.Runtime.IInduLinkTagGateway` | 网关实例 |
| `options` | `InduLink.Protocols.Mqtt.MqttTagGatewayOptions` | 本次操作的配置，见参数类型定义 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回新建的 `InduLink.Protocols.Mqtt.MqttTagGatewayBridge` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new MqttTagGatewayBridge(broker, gateway, options, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttTagGatewayBridgeExample10
{
    public static InduLink.Protocols.Mqtt.MqttTagGatewayBridge CreateMqttTagGatewayBridge(
        InduLink.Protocols.Mqtt.IMqttBrokerService broker,
        InduLink.Runtime.IInduLinkTagGateway gateway,
        InduLink.Protocols.Mqtt.MqttTagGatewayOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return new InduLink.Protocols.Mqtt.MqttTagGatewayBridge(broker, gateway, options, logger);
    }
}
```

</details>

### Dispose · 11

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Gateway/Mqtt/MqttTagGatewayBridge.cs#L511)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttTagGatewayBridgeExample11
{
    public static void DisposeTarget(
        InduLink.Protocols.Mqtt.MqttTagGatewayBridge target)
    {
        target.Dispose();
    }
}
```

</details>

### IsClientPublishAllowed · 12

检查客户端是否允许向此主题发布。

`static bool IsClientPublishAllowed(string rootTopic, string clientId, string topic)` · [源码](../../InduLink.Gateway/Mqtt/MqttTagGatewayBridge.cs#L162)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `rootTopic` | `string` | 网关使用的主题前缀 |
| `clientId` | `string` | MQTT 客户端唯一标识 |
| `topic` | `string` | 完整发布主题 |

**返回**　返回 `bool`。

**直接调用**　`var result = MqttTagGatewayBridge.IsClientPublishAllowed(rootTopic, clientId, topic);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttTagGatewayBridgeExample12
{
    public static bool IsClientPublishAllowed(
        string rootTopic,
        string clientId,
        string topic)
    {
        return InduLink.Protocols.Mqtt.MqttTagGatewayBridge.IsClientPublishAllowed(rootTopic, clientId, topic);
    }
}
```

</details>

### IsClientSubscriptionAllowed · 13

检查客户端是否允许订阅该主题过滤器。

`static bool IsClientSubscriptionAllowed(string rootTopic, string clientId, string topicFilter)` · [源码](../../InduLink.Gateway/Mqtt/MqttTagGatewayBridge.cs#L170)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `rootTopic` | `string` | 网关使用的主题前缀 |
| `clientId` | `string` | MQTT 客户端唯一标识 |
| `topicFilter` | `string` | 订阅主题过滤器 |

**返回**　返回 `bool`。

**直接调用**　`var result = MqttTagGatewayBridge.IsClientSubscriptionAllowed(rootTopic, clientId, topicFilter);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttTagGatewayBridgeExample13
{
    public static bool IsClientSubscriptionAllowed(
        string rootTopic,
        string clientId,
        string topicFilter)
    {
        return InduLink.Protocols.Mqtt.MqttTagGatewayBridge.IsClientSubscriptionAllowed(
            rootTopic,
            clientId,
            topicFilter);
    }
}
```

</details>

### StartAsync · 14

启动服务或后台处理，停止前不要重复启动。

`Task StartAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Gateway/Mqtt/MqttTagGatewayBridge.cs#L78)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

声明或方法体中可见的异常包括 `InvalidOperationException`。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttTagGatewayBridgeExample14
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Protocols.Mqtt.MqttTagGatewayBridge target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 15

请求停止并等待本次清理完成。

`Task StopAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Gateway/Mqtt/MqttTagGatewayBridge.cs#L118)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttTagGatewayBridgeExample15
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Protocols.Mqtt.MqttTagGatewayBridge target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>
