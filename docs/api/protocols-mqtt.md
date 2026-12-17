# InduLink.Protocols.Mqtt 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../protocol-console.md#mqtt) · [异常处理](troubleshooting.md)

引用 `InduLink.Protocols.Mqtt`。下面按声明类型列出 24 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [IMqttBrokerService](#imqttbrokerservice) · 4 项
- [MqttBrokerClientEventArgs](#mqttbrokerclienteventargs) · 1 项
- [MqttBrokerClientSession](#mqttbrokerclientsession) · 1 项
- [MqttBrokerMessageReceivedEventArgs](#mqttbrokermessagereceivedeventargs) · 1 项
- [MqttBrokerService](#mqttbrokerservice) · 6 项
- [MqttClient](#mqttclient) · 9 项
- [MqttConnectionChangedEventArgs](#mqttconnectionchangedeventargs) · 1 项
- [MqttMessageReceivedEventArgs](#mqttmessagereceivedeventargs) · 1 项

## IMqttBrokerService

命名空间 `InduLink.Protocols.Mqtt`。

### GetClientsAsync · 1

列出 Broker 当前连接的客户端会话。

`Task<IReadOnlyList<MqttBrokerClientSession>> GetClientsAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttBrokerService.cs#L110)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Protocols.Mqtt.MqttBrokerClientSession>`。

**直接调用**　`var result = await target.GetClientsAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IMqttBrokerServiceExample1
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Protocols.Mqtt.MqttBrokerClientSession>> GetClientsAsync(
        InduLink.Protocols.Mqtt.IMqttBrokerService target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetClientsAsync(cancellationToken);
    }
}
```

</details>

### PublishAsync · 2

向指定主题发布负载，确认服务质量及保留选项。

`Task PublishAsync(string topic, byte[] payload, int qualityOfService, bool retain, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttBrokerService.cs#L109)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `topic` | `string` | 完整发布主题 |
| `payload` | `byte[]` | 本次传输的负载 |
| `qualityOfService` | `int` | MQTT 服务质量等级 |
| `retain` | `bool` | 是否在 Broker 保留消息 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.PublishAsync(topic, payload, qualityOfService, retain, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IMqttBrokerServiceExample2
{
    public static System.Threading.Tasks.Task PublishAsync(
        InduLink.Protocols.Mqtt.IMqttBrokerService target,
        string topic,
        byte[] payload,
        int qualityOfService,
        bool retain,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.PublishAsync(topic, payload, qualityOfService, retain, cancellationToken);
    }
}
```

</details>

### StartAsync · 3

启动服务或后台处理，停止前不要重复启动。

`Task StartAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttBrokerService.cs#L107)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IMqttBrokerServiceExample3
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Protocols.Mqtt.IMqttBrokerService target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 4

请求停止并等待本次清理完成。

`Task StopAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttBrokerService.cs#L108)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IMqttBrokerServiceExample4
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Protocols.Mqtt.IMqttBrokerService target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## MqttBrokerClientEventArgs

命名空间 `InduLink.Protocols.Mqtt`。

### MqttBrokerClientEventArgs 构造函数 · 5

创建 MqttBrokerClientEventArgs 实例，按下表提供初始化数据。

`MqttBrokerClientEventArgs(MqttBrokerClientSession session, string reason)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttBrokerService.cs#L66)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `session` | `InduLink.Protocols.Mqtt.MqttBrokerClientSession` | 当前会话 |
| `reason` | `string` | 事件原因 |

**返回**　返回新建的 `InduLink.Protocols.Mqtt.MqttBrokerClientEventArgs` 实例。

**直接调用**　`var result = new MqttBrokerClientEventArgs(session, reason);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttBrokerClientEventArgsExample5
{
    public static InduLink.Protocols.Mqtt.MqttBrokerClientEventArgs CreateMqttBrokerClientEventArgs(
        InduLink.Protocols.Mqtt.MqttBrokerClientSession session,
        string reason)
    {
        return new InduLink.Protocols.Mqtt.MqttBrokerClientEventArgs(session, reason);
    }
}
```

</details>

## MqttBrokerClientSession

命名空间 `InduLink.Protocols.Mqtt`。

### MqttBrokerClientSession 构造函数 · 6

创建 MqttBrokerClientSession 实例，按下表提供初始化数据。

`MqttBrokerClientSession(string clientId, string username, string endpoint, DateTimeOffset connectedUtc, string protocolVersion)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttBrokerService.cs#L48)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `clientId` | `string` | MQTT 客户端唯一标识 |
| `username` | `string` | 登录用户标识，勿记录密码 |
| `endpoint` | `string` | 服务相对端点 |
| `connectedUtc` | `System.DateTimeOffset` | 本次连接的 UTC 时间 |
| `protocolVersion` | `string` | 双方协商的协议版本 |

**返回**　返回新建的 `InduLink.Protocols.Mqtt.MqttBrokerClientSession` 实例。

**直接调用**　`var result = new MqttBrokerClientSession(clientId, username, endpoint, connectedUtc, protocolVersion);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttBrokerClientSessionExample6
{
    public static InduLink.Protocols.Mqtt.MqttBrokerClientSession CreateMqttBrokerClientSession(
        string clientId,
        string username,
        string endpoint,
        System.DateTimeOffset connectedUtc,
        string protocolVersion)
    {
        return new InduLink.Protocols.Mqtt.MqttBrokerClientSession(
            clientId,
            username,
            endpoint,
            connectedUtc,
            protocolVersion);
    }
}
```

</details>

## MqttBrokerMessageReceivedEventArgs

命名空间 `InduLink.Protocols.Mqtt`。

### MqttBrokerMessageReceivedEventArgs 构造函数 · 7

创建 MqttBrokerMessageReceivedEventArgs 实例，按下表提供初始化数据。

`MqttBrokerMessageReceivedEventArgs(string clientId, string topic, byte[] payload, int qualityOfService, bool retain)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttBrokerService.cs#L80)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `clientId` | `string` | MQTT 客户端唯一标识 |
| `topic` | `string` | 完整发布主题 |
| `payload` | `byte[]` | 本次传输的负载 |
| `qualityOfService` | `int` | MQTT 服务质量等级 |
| `retain` | `bool` | 是否在 Broker 保留消息 |

**返回**　返回新建的 `InduLink.Protocols.Mqtt.MqttBrokerMessageReceivedEventArgs` 实例。

**直接调用**　`var result = new MqttBrokerMessageReceivedEventArgs(clientId, topic, payload, qualityOfService, retain);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttBrokerMessageReceivedEventArgsExample7
{
    public static InduLink.Protocols.Mqtt.MqttBrokerMessageReceivedEventArgs CreateMqttBrokerMessageReceivedEventArgs(
        string clientId,
        string topic,
        byte[] payload,
        int qualityOfService,
        bool retain)
    {
        return new InduLink.Protocols.Mqtt.MqttBrokerMessageReceivedEventArgs(
            clientId,
            topic,
            payload,
            qualityOfService,
            retain);
    }
}
```

</details>

## MqttBrokerService

命名空间 `InduLink.Protocols.Mqtt`。

### MqttBrokerService 构造函数 · 8

创建 MqttBrokerService 实例，按下表提供初始化数据。

`MqttBrokerService(MqttBrokerOptions options, IInduLinkLogger logger = null)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttBrokerService.cs#L128)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Protocols.Mqtt.MqttBrokerOptions` | 本次操作的配置，见参数类型定义 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回新建的 `InduLink.Protocols.Mqtt.MqttBrokerService` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new MqttBrokerService(options, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttBrokerServiceExample8
{
    public static InduLink.Protocols.Mqtt.MqttBrokerService CreateMqttBrokerService(
        InduLink.Protocols.Mqtt.MqttBrokerOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return new InduLink.Protocols.Mqtt.MqttBrokerService(options, logger);
    }
}
```

</details>

### Dispose · 9

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttBrokerService.cs#L587)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttBrokerServiceExample9
{
    public static void DisposeTarget(
        InduLink.Protocols.Mqtt.MqttBrokerService target)
    {
        target.Dispose();
    }
}
```

</details>

### GetClientsAsync · 10

列出 Broker 当前连接的客户端会话。

`Task<IReadOnlyList<MqttBrokerClientSession>> GetClientsAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttBrokerService.cs#L238)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Protocols.Mqtt.MqttBrokerClientSession>`。

**直接调用**　`var result = await target.GetClientsAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttBrokerServiceExample10
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Protocols.Mqtt.MqttBrokerClientSession>> GetClientsAsync(
        InduLink.Protocols.Mqtt.MqttBrokerService target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetClientsAsync(cancellationToken);
    }
}
```

</details>

### PublishAsync · 11

向指定主题发布负载，确认服务质量及保留选项。

`Task PublishAsync(string topic, byte[] payload, int qualityOfService, bool retain, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttBrokerService.cs#L213)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `topic` | `string` | 完整发布主题 |
| `payload` | `byte[]` | 本次传输的负载 |
| `qualityOfService` | `int` | MQTT 服务质量等级 |
| `retain` | `bool` | 是否在 Broker 保留消息 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentException`、`ArgumentOutOfRangeException`、`InvalidOperationException`。

**直接调用**　`await target.PublishAsync(topic, payload, qualityOfService, retain, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttBrokerServiceExample11
{
    public static System.Threading.Tasks.Task PublishAsync(
        InduLink.Protocols.Mqtt.MqttBrokerService target,
        string topic,
        byte[] payload,
        int qualityOfService,
        bool retain,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.PublishAsync(topic, payload, qualityOfService, retain, cancellationToken);
    }
}
```

</details>

### StartAsync · 12

启动服务或后台处理，停止前不要重复启动。

`Task StartAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttBrokerService.cs#L144)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttBrokerServiceExample12
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Protocols.Mqtt.MqttBrokerService target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 13

请求停止并等待本次清理完成。

`Task StopAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttBrokerService.cs#L193)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttBrokerServiceExample13
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Protocols.Mqtt.MqttBrokerService target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## MqttClient

命名空间 `InduLink.Protocols.Mqtt`。

### MqttClient 构造函数 · 14

用给定参数构造 MqttClient，调用方负责管理实例的生命周期。

`MqttClient(MqttClientOptions options, IInduLinkLogger logger = null, IPollingScheduler pollingScheduler = null)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttClient.cs#L102)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Protocols.Mqtt.MqttClientOptions` | 本次操作的配置，见参数类型定义 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |
| `pollingScheduler` | `InduLink.Abstractions.IPollingScheduler` | 调度订阅的轮询器 |

**返回**　返回新建的 `InduLink.Protocols.Mqtt.MqttClient` 实例。

**直接调用**　`var result = new MqttClient(options, logger, pollingScheduler);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttClientExample14
{
    public static InduLink.Protocols.Mqtt.MqttClient CreateMqttClient(
        InduLink.Protocols.Mqtt.MqttClientOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger,
        InduLink.Abstractions.IPollingScheduler pollingScheduler)
    {
        return new InduLink.Protocols.Mqtt.MqttClient(options, logger, pollingScheduler);
    }
}
```

</details>

### GetAsync · 15

按主题取得接收到的消息载荷及接收时间，首次消息尚未到达时可能需要等待。

`Task<KeyValueValue> GetAsync(string key, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttClient.cs#L153)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `key` | `string` | 键名或主题 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Abstractions.KeyValueValue`。

**注意**　主题名区分大小写。检查消息时间和 Retain 来源，不能把旧消息视为当前工位触发。

**直接调用**　`var result = await target.GetAsync(key, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttClientExample15
{
    public static System.Threading.Tasks.Task<InduLink.Abstractions.KeyValueValue> GetAsync(
        InduLink.Protocols.Mqtt.MqttClient target,
        string key,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetAsync(key, cancellationToken);
    }
}
```

</details>

### GetManyAsync · 16

按键集合取得多项结果，逐项判断缺失值。

`Task<IReadOnlyList<KeyValueValue>> GetManyAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttClient.cs#L164)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `keys` | `System.Collections.Generic.IReadOnlyCollection<string>` | 键集合 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.KeyValueValue>`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = await target.GetManyAsync(keys, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttClientExample16
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.KeyValueValue>> GetManyAsync(
        InduLink.Protocols.Mqtt.MqttClient target,
        System.Collections.Generic.IReadOnlyCollection<string> keys,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetManyAsync(keys, cancellationToken);
    }
}
```

</details>

### SetAsync · 17

把指定字节数组作为 MQTT 消息发布到主题。

`Task SetAsync(string key, byte[] value, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttClient.cs#L185)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `key` | `string` | 键名或主题 |
| `value` | `byte[]` | 与声明类型匹配的值 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await target.SetAsync(key, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttClientExample17
{
    public static System.Threading.Tasks.Task SetAsync(
        InduLink.Protocols.Mqtt.MqttClient target,
        string key,
        byte[] value,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SetAsync(key, value, cancellationToken);
    }
}
```

</details>

### SetManyAsync · 18

发布多组主题和载荷。中途异常时先确认已经发布的消息。

`Task SetManyAsync(IReadOnlyCollection<KeyValueWrite> entries, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttClient.cs#L193)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `entries` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.KeyValueWrite>` | 键值集合 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`。

**直接调用**　`await target.SetManyAsync(entries, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttClientExample18
{
    public static System.Threading.Tasks.Task SetManyAsync(
        InduLink.Protocols.Mqtt.MqttClient target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.KeyValueWrite> entries,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SetManyAsync(entries, cancellationToken);
    }
}
```

</details>

### SubscribeTopicAsync · 19

向 Broker 注册主题过滤器，等待后续推送。

`Task SubscribeTopicAsync(string topicFilter, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttClient.cs#L129)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `topicFilter` | `string` | 订阅主题过滤器 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　保存订阅标识或流实例，在停止时取消订阅并释放。回调不要直接写界面。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`await target.SubscribeTopicAsync(topicFilter, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttClientExample19
{
    public static System.Threading.Tasks.Task SubscribeTopicAsync(
        InduLink.Protocols.Mqtt.MqttClient target,
        string topicFilter,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SubscribeTopicAsync(topicFilter, cancellationToken);
    }
}
```

</details>

### UnsubscribeTopicAsync · 20

撤销指定主题过滤器的订阅。

`Task UnsubscribeTopicAsync(string topicFilter, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttClient.cs#L140)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `topicFilter` | `string` | 订阅主题过滤器 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`await target.UnsubscribeTopicAsync(topicFilter, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttClientExample20
{
    public static System.Threading.Tasks.Task UnsubscribeTopicAsync(
        InduLink.Protocols.Mqtt.MqttClient target,
        string topicFilter,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.UnsubscribeTopicAsync(topicFilter, cancellationToken);
    }
}
```

</details>

### UseHostReconnect · 21

将重连职责交给设备宿主，避免重复重连。

`void UseHostReconnect()` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttClient.cs#L116)

无需传入参数。

**返回**　同步执行，无返回值。

**直接调用**　`target.UseHostReconnect();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttClientExample21
{
    public static void UseHostReconnect(
        InduLink.Protocols.Mqtt.MqttClient target)
    {
        target.UseHostReconnect();
    }
}
```

</details>

### PublishTextAsync · 24

向指定主题发布 UTF-8 文本。沿用客户端 QoS 与保留设置，失败时不做业务重发。

`Task PublishTextAsync(string topic, string text, CancellationToken token = default)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttClient.Messages.cs#L16)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `topic` | `string` | 完整发布主题 |
| `text` | `string` | 输入文本 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.PublishTextAsync(topic, text, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttClientExample24
{
    public static System.Threading.Tasks.Task PublishTextAsync(
        InduLink.Protocols.Mqtt.MqttClient target,
        string topic,
        string text,
        System.Threading.CancellationToken token)
    {
        return target.PublishTextAsync(topic, text, token);
    }
}
```

</details>

## MqttConnectionChangedEventArgs

命名空间 `InduLink.Protocols.Mqtt`。

### MqttConnectionChangedEventArgs 构造函数 · 22

创建 MqttConnectionChangedEventArgs 实例，按下表提供初始化数据。

`MqttConnectionChangedEventArgs(bool isConnected, string reason, Exception exception)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttClient.cs#L74)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `isConnected` | `bool` | 标记 isConnected 是否成立，依据实际能力或当前状态提供 |
| `reason` | `string` | 事件原因 |
| `exception` | `System.Exception` | 原始异常 |

**返回**　返回新建的 `InduLink.Protocols.Mqtt.MqttConnectionChangedEventArgs` 实例。

**直接调用**　`var result = new MqttConnectionChangedEventArgs(isConnected, reason, exception);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttConnectionChangedEventArgsExample22
{
    public static InduLink.Protocols.Mqtt.MqttConnectionChangedEventArgs CreateMqttConnectionChangedEventArgs(
        bool isConnected,
        string reason,
        System.Exception exception)
    {
        return new InduLink.Protocols.Mqtt.MqttConnectionChangedEventArgs(isConnected, reason, exception);
    }
}
```

</details>

## MqttMessageReceivedEventArgs

命名空间 `InduLink.Protocols.Mqtt`。

### MqttMessageReceivedEventArgs 构造函数 · 23

创建 MqttMessageReceivedEventArgs 实例，按下表提供初始化数据。

`MqttMessageReceivedEventArgs(string topic, byte[] payload, int qualityOfService, bool retain)` · [源码](../../InduLink.Protocols.Mqtt/Mqtt/MqttClient.cs#L56)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `topic` | `string` | 完整发布主题 |
| `payload` | `byte[]` | 本次传输的负载 |
| `qualityOfService` | `int` | MQTT 服务质量等级 |
| `retain` | `bool` | 是否在 Broker 保留消息 |

**返回**　返回新建的 `InduLink.Protocols.Mqtt.MqttMessageReceivedEventArgs` 实例。

**直接调用**　`var result = new MqttMessageReceivedEventArgs(topic, payload, qualityOfService, retain);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MqttMessageReceivedEventArgsExample23
{
    public static InduLink.Protocols.Mqtt.MqttMessageReceivedEventArgs CreateMqttMessageReceivedEventArgs(
        string topic,
        byte[] payload,
        int qualityOfService,
        bool retain)
    {
        return new InduLink.Protocols.Mqtt.MqttMessageReceivedEventArgs(topic, payload, qualityOfService, retain);
    }
}
```

</details>
