# InduLink.Core 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../sdk-recipes.md#单点和批量读取) · [异常处理](troubleshooting.md)

引用 `InduLink.Core`。下面按声明类型列出 183 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [BatchPlanDiagnostics](#batchplandiagnostics) · 3 项
- [IInduLinkProtocolProvider](#iindulinkprotocolprovider) · 3 项
- [InduLinkClientBase](#indulinkclientbase) · 12 项
- [InduLinkClientPlatformExtensions](#indulinkclientplatformextensions) · 4 项
- [InduLinkClientQuickExtensions](#indulinkclientquickextensions) · 61 项
- [InduLinkConnectionTestResult](#indulinkconnectiontestresult) · 2 项
- [InduLinkDeviceConfig](#indulinkdeviceconfig) · 1 项
- [InduLinkDiagnosticsExtensions](#indulinkdiagnosticsextensions) · 1 项
- [InduLinkProtocolProvider](#indulinkprotocolprovider) · 3 项
- [InduLinkProtocolRegistry](#indulinkprotocolregistry) · 3 项
- [InduLinkResult](#indulinkresult) · 2 项
- [InduLinkTag](#indulinktag) · 3 项
- [InduLinkTagReadResult](#indulinktagreadresult) · 29 项
- [InduLinkWrite](#indulinkwrite) · 1 项
- [PollingScheduler](#pollingscheduler) · 5 项
- [ProtocolAddressComparer](#protocoladdresscomparer) · 2 项
- [ReadGroup](#readgroup) · 15 项
- [Tag](#tag) · 21 项
- [WriteOutcome](#writeoutcome) · 1 项
- [WriteSequence](#writesequence) · 1 项
- [DeviceStatusExtensions](#devicestatusextensions) · 1 项
- [VariableMonitor](#variablemonitor) · 2 项
- [VariableMonitorExtensions](#variablemonitorextensions) · 6 项

## BatchPlanDiagnostics

命名空间 `InduLink.Runtime.Diagnostics`。

### FormatExecutedGroup · 1

记录实际执行的请求分组信息。

`static string FormatExecutedGroup(string source, string deviceId, ProtocolKind protocolKind, BatchOperationKind operationKind, int requestCount, string area, int? startOffset, int? length, long elapsedMilliseconds, string[] addresses)` · [源码](../../InduLink.Core/Diagnostics/BatchPlanDiagnostics.cs#L62)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `source` | `string` | 数据来源 |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `protocolKind` | `InduLink.Abstractions.ProtocolKind` | 协议种类 |
| `operationKind` | `InduLink.Abstractions.BatchOperationKind` | 读取或写入等操作类别 |
| `requestCount` | `int` | 本组请求数 |
| `area` | `string` | 设备存储区 |
| `startOffset` | `int?` | 范围起始偏移 |
| `length` | `int?` | 按协议和类型指定长度，注意字节与元素的区别 |
| `elapsedMilliseconds` | `long` | 本次耗时，毫秒 |
| `addresses` | `string[]` | 同类型地址列表 |

**返回**　返回 `string`。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`。

**直接调用**　`var result = BatchPlanDiagnostics.FormatExecutedGroup(source, deviceId, protocolKind, operationKind, requestCount, area, startOffset, length, elapsedMilliseconds, addresses);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BatchPlanDiagnosticsExample1
{
    public static string FormatExecutedGroup(
        string source,
        string deviceId,
        InduLink.Abstractions.ProtocolKind protocolKind,
        InduLink.Abstractions.BatchOperationKind operationKind,
        int requestCount,
        string area,
        int? startOffset,
        int? length,
        long elapsedMilliseconds,
        string[] addresses)
    {
        return InduLink.Runtime.Diagnostics.BatchPlanDiagnostics.FormatExecutedGroup(
            source,
            deviceId,
            protocolKind,
            operationKind,
            requestCount,
            area,
            startOffset,
            length,
            elapsedMilliseconds,
            addresses);
    }
}
```

</details>

### FormatGroup · 2

格式化某一请求组的范围和数量。

`static string FormatGroup(string source, string deviceId, BatchSplitPlan plan, BatchRequestGroup group)` · [源码](../../InduLink.Core/Diagnostics/BatchPlanDiagnostics.cs#L34)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `source` | `string` | 数据来源 |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `plan` | `InduLink.Abstractions.BatchSplitPlan` | 已计算的分组计划 |
| `group` | `InduLink.Abstractions.BatchRequestGroup` | 批处理中的一组请求 |

**返回**　返回 `string`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = BatchPlanDiagnostics.FormatGroup(source, deviceId, plan, group);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BatchPlanDiagnosticsExample2
{
    public static string FormatGroup(
        string source,
        string deviceId,
        InduLink.Abstractions.BatchSplitPlan plan,
        InduLink.Abstractions.BatchRequestGroup group)
    {
        return InduLink.Runtime.Diagnostics.BatchPlanDiagnostics.FormatGroup(source, deviceId, plan, group);
    }
}
```

</details>

### FormatSummary · 3

汇总分组计划供诊断。

`static string FormatSummary(string source, string deviceId, BatchSplitPlan plan, long? elapsedMilliseconds = null)` · [源码](../../InduLink.Core/Diagnostics/BatchPlanDiagnostics.cs#L14)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `source` | `string` | 数据来源 |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `plan` | `InduLink.Abstractions.BatchSplitPlan` | 已计算的分组计划 |
| `elapsedMilliseconds` | `long?` | 本次耗时，毫秒 |

**返回**　返回 `string`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = BatchPlanDiagnostics.FormatSummary(source, deviceId, plan, elapsedMilliseconds);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BatchPlanDiagnosticsExample3
{
    public static string FormatSummary(
        string source,
        string deviceId,
        InduLink.Abstractions.BatchSplitPlan plan,
        long? elapsedMilliseconds)
    {
        return InduLink.Runtime.Diagnostics.BatchPlanDiagnostics.FormatSummary(
            source,
            deviceId,
            plan,
            elapsedMilliseconds);
    }
}
```

</details>

## IInduLinkProtocolProvider

命名空间 `InduLink.Runtime.Configuration`。

### CreateClient · 4

使用设备配置构造通信客户端，调用方负责连接和释放。

`IInduLinkClient CreateClient(InduLinkDeviceConfig device, IInduLinkLogger logger)` · [源码](../../InduLink.Core/Configuration/ProtocolRegistry.cs#L19)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `device` | `InduLink.Runtime.Configuration.InduLinkDeviceConfig` | 设备定义 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回 `InduLink.Abstractions.IInduLinkClient`。

**直接调用**　`var result = target.CreateClient(device, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkProtocolProviderExample4
{
    public static InduLink.Abstractions.IInduLinkClient CreateClient(
        InduLink.Runtime.Configuration.IInduLinkProtocolProvider target,
        InduLink.Runtime.Configuration.InduLinkDeviceConfig device,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return target.CreateClient(device, logger);
    }
}
```

</details>

### CreateDefaultSettings · 5

生成协议的默认配置，使用前核对设备特有参数。

`IProtocolSettings CreateDefaultSettings()` · [源码](../../InduLink.Core/Configuration/ProtocolRegistry.cs#L17)

无需传入参数。

**返回**　返回 `InduLink.Runtime.Configuration.IProtocolSettings`。

**直接调用**　`var result = target.CreateDefaultSettings();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkProtocolProviderExample5
{
    public static InduLink.Runtime.Configuration.IProtocolSettings CreateDefaultSettings(
        InduLink.Runtime.Configuration.IInduLinkProtocolProvider target)
    {
        return target.CreateDefaultSettings();
    }
}
```

</details>

### Validate · 6

检查配置并收集校验结果，不能据此判断设备在线。

`IReadOnlyList<string> Validate(IProtocolSettings settings)` · [源码](../../InduLink.Core/Configuration/ProtocolRegistry.cs#L18)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `settings` | `InduLink.Runtime.Configuration.IProtocolSettings` | 与所选协议匹配的参数 |

**返回**　返回 `System.Collections.Generic.IReadOnlyList<string>`。

**直接调用**　`var result = target.Validate(settings);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkProtocolProviderExample6
{
    public static System.Collections.Generic.IReadOnlyList<string> Validate(
        InduLink.Runtime.Configuration.IInduLinkProtocolProvider target,
        InduLink.Runtime.Configuration.IProtocolSettings settings)
    {
        return target.Validate(settings);
    }
}
```

</details>

## InduLinkClientBase

命名空间 `InduLink.Runtime`。

### ConnectAsync · 7

建立连接。等待成功后再发起读写。

`Task ConnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Core/Internal/InduLinkClientBase.cs#L53)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.ConnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientBaseExample7
{
    public static System.Threading.Tasks.Task ConnectAsync(
        InduLink.Runtime.InduLinkClientBase target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ConnectAsync(cancellationToken);
    }
}
```

</details>

### DisconnectAsync · 8

主动断开连接，停止使用原会话的数据。

`Task DisconnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Core/Internal/InduLinkClientBase.cs#L78)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisconnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientBaseExample8
{
    public static System.Threading.Tasks.Task DisconnectAsync(
        InduLink.Runtime.InduLinkClientBase target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DisconnectAsync(cancellationToken);
    }
}
```

</details>

### Dispose · 9

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Core/Internal/InduLinkClientBase.Diagnostics.cs#L138)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientBaseExample9
{
    public static void DisposeTarget(
        InduLink.Runtime.InduLinkClientBase target)
    {
        target.Dispose();
    }
}
```

</details>

### DisposeAsync · 10

异步释放资源，退出前等待完成。

`ValueTask DisposeAsync()` · [源码](../../InduLink.Core/Internal/InduLinkClientBase.Diagnostics.cs#L143)

无需传入参数。

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

声明或方法体中可见的异常包括 `TimeoutException`。

**直接调用**　`await target.DisposeAsync();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientBaseExample10
{
    public static System.Threading.Tasks.ValueTask DisposeAsync(
        InduLink.Runtime.InduLinkClientBase target)
    {
        return target.DisposeAsync();
    }
}
```

</details>

### GetDiagnosticSnapshot · 11

取得诊断计数及最近一次操作信息。

`InduLinkDiagnosticSnapshot GetDiagnosticSnapshot()` · [源码](../../InduLink.Core/Internal/InduLinkClientBase.Diagnostics.cs#L69)

无需传入参数。

**返回**　返回 `InduLink.Diagnostics.InduLinkDiagnosticSnapshot`。

**直接调用**　`var result = target.GetDiagnosticSnapshot();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientBaseExample11
{
    public static InduLink.Diagnostics.InduLinkDiagnosticSnapshot GetDiagnosticSnapshot(
        InduLink.Runtime.InduLinkClientBase target)
    {
        return target.GetDiagnosticSnapshot();
    }
}
```

</details>

### GetHealth · 12

取得连接状态与最近操作信息，不产生新的设备采样。

`HealthSnapshot GetHealth()` · [源码](../../InduLink.Core/Internal/InduLinkClientBase.cs#L152)

无需传入参数。

**返回**　返回 `InduLink.Abstractions.HealthSnapshot`。

**直接调用**　`var result = target.GetHealth();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientBaseExample12
{
    public static InduLink.Abstractions.HealthSnapshot GetHealth(
        InduLink.Runtime.InduLinkClientBase target)
    {
        return target.GetHealth();
    }
}
```

</details>

### ReadAsync · 13

按请求读取设备数据。

`Task<DataValue> ReadAsync(ReadRequest request, CancellationToken cancellationToken)` · [源码](../../InduLink.Core/Internal/InduLinkClientBase.Operations.cs#L18)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.ReadRequest` | 包含目标和操作参数的请求 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Abstractions.DataValue`。先检查 Quality 和 ErrorMessage，再读取 Value。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await target.ReadAsync(request, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientBaseExample13
{
    public static System.Threading.Tasks.Task<InduLink.Abstractions.DataValue> ReadAsync(
        InduLink.Runtime.InduLinkClientBase target,
        InduLink.Abstractions.ReadRequest request,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAsync(request, cancellationToken);
    }
}
```

</details>

### ReadManyAsync · 14

批量读取所选点位，按点核对返回值。

`Task<BatchReadResult> ReadManyAsync(IReadOnlyCollection<ReadRequest> requests, CancellationToken cancellationToken)` · [源码](../../InduLink.Core/Internal/InduLinkClientBase.Operations.cs#L29)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `requests` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest>` | 本批请求，保留业务顺序 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Abstractions.BatchReadResult`。逐项检查 Values 中每个结果的质量。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await target.ReadManyAsync(requests, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientBaseExample14
{
    public static System.Threading.Tasks.Task<InduLink.Abstractions.BatchReadResult> ReadManyAsync(
        InduLink.Runtime.InduLinkClientBase target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest> requests,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadManyAsync(requests, cancellationToken);
    }
}
```

</details>

### SubscribeAsync · 15

注册订阅并保存订阅标识，后续由回调接收数据。

`Task<string> SubscribeAsync(SubscriptionRequest request, EventHandler<SubscriptionEvent> handler, CancellationToken cancellationToken)` · [源码](../../InduLink.Core/Internal/InduLinkClientBase.cs#L93)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.SubscriptionRequest` | 包含目标和操作参数的请求 |
| `handler` | `System.EventHandler<InduLink.Abstractions.SubscriptionEvent>` | 接收事件的回调，避免阻塞工作线程 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `string`。

**注意**　保存订阅标识或流实例，在停止时取消订阅并释放。回调不要直接写界面。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = await target.SubscribeAsync(request, handler, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientBaseExample15
{
    public static System.Threading.Tasks.Task<string> SubscribeAsync(
        InduLink.Runtime.InduLinkClientBase target,
        InduLink.Abstractions.SubscriptionRequest request,
        System.EventHandler<InduLink.Abstractions.SubscriptionEvent> handler,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SubscribeAsync(request, handler, cancellationToken);
    }
}
```

</details>

### UnsubscribeAsync · 16

按注册时保存的标识撤销订阅。

`Task UnsubscribeAsync(string subscriptionId, CancellationToken cancellationToken)` · [源码](../../InduLink.Core/Internal/InduLinkClientBase.cs#L104)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `subscriptionId` | `string` | 注册时返回的订阅标识 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.UnsubscribeAsync(subscriptionId, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientBaseExample16
{
    public static System.Threading.Tasks.Task UnsubscribeAsync(
        InduLink.Runtime.InduLinkClientBase target,
        string subscriptionId,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.UnsubscribeAsync(subscriptionId, cancellationToken);
    }
}
```

</details>

### WriteAsync · 17

按目标点的数据类型提交写入。

`Task WriteAsync(WriteRequest request, CancellationToken cancellationToken)` · [源码](../../InduLink.Core/Internal/InduLinkClientBase.Operations.cs#L121)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.WriteRequest` | 包含目标和操作参数的请求 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.WriteAsync(request, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientBaseExample17
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Runtime.InduLinkClientBase target,
        InduLink.Abstractions.WriteRequest request,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteAsync(request, cancellationToken);
    }
}
```

</details>

### WriteManyAsync · 18

批量提交写入，拆包后可能部分成功。

`Task WriteManyAsync(IReadOnlyCollection<WriteRequest> requests, CancellationToken cancellationToken)` · [源码](../../InduLink.Core/Internal/InduLinkClientBase.Operations.cs#L131)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `requests` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.WriteRequest>` | 本批请求，保留业务顺序 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.WriteManyAsync(requests, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientBaseExample18
{
    public static System.Threading.Tasks.Task WriteManyAsync(
        InduLink.Runtime.InduLinkClientBase target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.WriteRequest> requests,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteManyAsync(requests, cancellationToken);
    }
}
```

</details>

## InduLinkClientPlatformExtensions

命名空间 `InduLink.Runtime`。

### GetCapabilities · 19

查询当前客户端的协议能力与推荐轮询周期。

`static ProtocolCapabilities GetCapabilities(this IInduLinkClient client)` · [源码](../../InduLink.Core/InduLinkClientPlatformExtensions.cs#L16)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |

**返回**　返回 `InduLink.Abstractions.ProtocolCapabilities`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = client.GetCapabilities();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientPlatformExtensionsExample19
{
    public static InduLink.Abstractions.ProtocolCapabilities GetCapabilities(
        InduLink.Abstractions.IInduLinkClient client)
    {
        return InduLink.Runtime.InduLinkClientPlatformExtensions.GetCapabilities(client);
    }
}
```

</details>

### HasOptimizedBatchRead · 20

检查是否支持协议层合并读取。

`static bool HasOptimizedBatchRead(this IInduLinkClient client)` · [源码](../../InduLink.Core/InduLinkClientPlatformExtensions.cs#L25)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |

**返回**　返回 `bool`。

**直接调用**　`var result = client.HasOptimizedBatchRead();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientPlatformExtensionsExample20
{
    public static bool HasOptimizedBatchRead(
        InduLink.Abstractions.IInduLinkClient client)
    {
        return InduLink.Runtime.InduLinkClientPlatformExtensions.HasOptimizedBatchRead(client);
    }
}
```

</details>

### HasOptimizedBatchWrite · 21

检查是否提供协议级批量写入优化。

`static bool HasOptimizedBatchWrite(this IInduLinkClient client)` · [源码](../../InduLink.Core/InduLinkClientPlatformExtensions.cs#L31)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |

**返回**　返回 `bool`。

**直接调用**　`var result = client.HasOptimizedBatchWrite();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientPlatformExtensionsExample21
{
    public static bool HasOptimizedBatchWrite(
        InduLink.Abstractions.IInduLinkClient client)
    {
        return InduLink.Runtime.InduLinkClientPlatformExtensions.HasOptimizedBatchWrite(client);
    }
}
```

</details>

### IsRecommendedPollingInterval · 22

检查给定周期是否达到推荐的最小间隔。

`static bool IsRecommendedPollingInterval(this IInduLinkClient client, TimeSpan interval)` · [源码](../../InduLink.Core/InduLinkClientPlatformExtensions.cs#L37)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `interval` | `System.TimeSpan` | 时间间隔，需符合协议下限 |

**返回**　返回 `bool`。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`。

**直接调用**　`var result = client.IsRecommendedPollingInterval(interval);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientPlatformExtensionsExample22
{
    public static bool IsRecommendedPollingInterval(
        InduLink.Abstractions.IInduLinkClient client,
        System.TimeSpan interval)
    {
        return InduLink.Runtime.InduLinkClientPlatformExtensions.IsRecommendedPollingInterval(client, interval);
    }
}
```

</details>

## InduLinkClientQuickExtensions

命名空间 `InduLink.Runtime`。

### ConnectAsync · 23

使用默认取消令牌异步连接到远程工业设备。

`static Task ConnectAsync(this IInduLinkClient client)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L19)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 要执行连接操作的 IInduLinkClient 实例。 |

**返回**　表示异步连接操作的任务。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await client.ConnectAsync();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample23
{
    public static System.Threading.Tasks.Task ConnectAsync(
        InduLink.Abstractions.IInduLinkClient client)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ConnectAsync(client);
    }
}
```

</details>

### CreateReadGroup · 24

为当前设备建立可重复读取的点位组，不改变连接状态。

`static ReadGroup CreateReadGroup(this IInduLinkClient client)` · [源码](../../InduLink.Core/ReadGroup.cs#L12)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |

**返回**　返回 `InduLink.Runtime.ReadGroup`。

**直接调用**　`var result = client.CreateReadGroup();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample24
{
    public static InduLink.Runtime.ReadGroup CreateReadGroup(
        InduLink.Abstractions.IInduLinkClient client)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.CreateReadGroup(client);
    }
}
```

</details>

### DisconnectAsync · 25

使用默认取消令牌异步断开与远程工业设备的连接。

`static Task DisconnectAsync(this IInduLinkClient client)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L30)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 要执行断开连接操作的 IInduLinkClient 实例。 |

**返回**　表示异步断开连接操作的任务。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await client.DisconnectAsync();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample25
{
    public static System.Threading.Tasks.Task DisconnectAsync(
        InduLink.Abstractions.IInduLinkClient client)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.DisconnectAsync(client);
    }
}
```

</details>

### ReadAsync · 26

按请求读取设备数据。

`static Task<T> ReadAsync<T>(this IInduLinkClient client, InduLinkTag<T> tag, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L313)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `tag` | `InduLink.Runtime.InduLinkTag<T>` | 包含地址、类型及长度的点位 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `T`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = await client.ReadAsync<T>(tag, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample26
{
    public static System.Threading.Tasks.Task<T> ReadAsync<T>(
        InduLink.Abstractions.IInduLinkClient client,
        InduLink.Runtime.InduLinkTag<T> tag,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadAsync<T>(client, tag, cancellationToken);
    }
}
```

</details>

### ReadAsync · 27

从指定地址异步读取一个值，数据类型由泛型参数自动推断。

`static Task<T> ReadAsync<T>(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L294)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要读取的地址字符串。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　返回表示读取结果的任务，包含类型 的值。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await client.ReadAsync<T>(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample27
{
    public static System.Threading.Tasks.Task<T> ReadAsync<T>(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadAsync<T>(client, address, cancellationToken);
    }
}
```

</details>

### ReadAsync · 28

从指定地址异步读取一个指定长度的值，适用于字符串和字节数组等变长类型。

`static Task<T> ReadAsync<T>(this IInduLinkClient client, string address, ushort length, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L308)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要读取的地址字符串。 |
| `length` | `ushort` | 读取长度。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　返回表示读取结果的任务，包含类型 的值。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await client.ReadAsync<T>(address, length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample28
{
    public static System.Threading.Tasks.Task<T> ReadAsync<T>(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        ushort length,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadAsync<T>(
            client,
            address,
            length,
            cancellationToken);
    }
}
```

</details>

### ReadBoolAsync · 29

从指定地址异步读取一个布尔值。

`static Task<bool> ReadBoolAsync(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L105)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要读取的地址字符串，格式取决于底层协议（如 "M100"、"D100.0" 等）。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　返回表示读取结果的任务，包含布尔类型的值。

**注意**　S7 单个位示例 `bool running = await client.ReadBoolAsync("DB1.DBX0.0", cancellationToken);`。false 可以是有效值，异常不能当作 false。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`、`InduLinkDataConversionException`。

**直接调用**　`var result = await client.ReadBoolAsync(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample29
{
    public static System.Threading.Tasks.Task<bool> ReadBoolAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadBoolAsync(client, address, cancellationToken);
    }
}
```

</details>

### ReadByteArrayAsync · 30

从指定地址异步读取一个字节数组。

`static Task<byte[]> ReadByteArrayAsync(this IInduLinkClient client, string address, ushort length, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L281)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要读取的地址字符串，格式取决于底层协议。 |
| `length` | `ushort` | 数组元素数量，需匹配目标数组范围 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　返回表示读取结果的任务，包含字节数组。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`、`InduLinkDataConversionException`。

**直接调用**　`var result = await client.ReadByteArrayAsync(address, length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample30
{
    public static System.Threading.Tasks.Task<byte[]> ReadByteArrayAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        ushort length,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadByteArrayAsync(
            client,
            address,
            length,
            cancellationToken);
    }
}
```

</details>

### ReadDateAsync · 31

读取 TwinCAT DATE。

`static Task<DateTimeOffset> ReadDateAsync(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L135)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.DateTimeOffset`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await client.ReadDateAsync(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample31
{
    public static System.Threading.Tasks.Task<System.DateTimeOffset> ReadDateAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadDateAsync(client, address, cancellationToken);
    }
}
```

</details>

### ReadDateTimeAsync · 32

读取 TwinCAT DT/DATE_AND_TIME。

`static Task<DateTimeOffset> ReadDateTimeAsync(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L141)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.DateTimeOffset`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await client.ReadDateTimeAsync(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample32
{
    public static System.Threading.Tasks.Task<System.DateTimeOffset> ReadDateTimeAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadDateTimeAsync(client, address, cancellationToken);
    }
}
```

</details>

### ReadDoubleAsync · 33

从指定地址异步读取一个双精度浮点数。

`static Task<double> ReadDoubleAsync(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L249)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要读取的地址字符串，格式取决于底层协议。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　返回表示读取结果的任务，包含 Double 类型的值。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`、`InduLinkDataConversionException`。

**直接调用**　`var result = await client.ReadDoubleAsync(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample33
{
    public static System.Threading.Tasks.Task<double> ReadDoubleAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadDoubleAsync(client, address, cancellationToken);
    }
}
```

</details>

### ReadFloatAsync · 34

从指定地址异步读取一个单精度浮点数。

`static Task<float> ReadFloatAsync(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L234)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要读取的地址字符串，格式取决于底层协议。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　返回表示读取结果的任务，包含 Single 类型的值。

**注意**　已连接的 S7 客户端读取 REAL 示例为 `float value = await client.ReadFloatAsync("DB1.DBD8", cancellationToken);`。若地址实际存储 DINT，请改用 ReadInt32Async。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`、`InduLinkDataConversionException`。

**直接调用**　`var result = await client.ReadFloatAsync(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample34
{
    public static System.Threading.Tasks.Task<float> ReadFloatAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadFloatAsync(client, address, cancellationToken);
    }
}
```

</details>

### ReadInt16Async · 35

从指定地址异步读取一个 16 位有符号整数。

`static Task<short> ReadInt16Async(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L174)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要读取的地址字符串，格式取决于底层协议。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　返回表示读取结果的任务，包含 Int16 类型的值。

**注意**　S7 的 INT 例子 `short count = await client.ReadInt16Async("DB1.DBW2", cancellationToken);`。无符号 UINT 对应 ReadUInt16Async。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`、`InduLinkDataConversionException`。

**直接调用**　`var result = await client.ReadInt16Async(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample35
{
    public static System.Threading.Tasks.Task<short> ReadInt16Async(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadInt16Async(client, address, cancellationToken);
    }
}
```

</details>

### ReadInt32Async · 36

从指定地址异步读取一个 32 位有符号整数。

`static Task<int> ReadInt32Async(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L204)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要读取的地址字符串，格式取决于底层协议。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　返回表示读取结果的任务，包含 Int32 类型的值。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`、`InduLinkDataConversionException`。

**直接调用**　`var result = await client.ReadInt32Async(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample36
{
    public static System.Threading.Tasks.Task<int> ReadInt32Async(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadInt32Async(client, address, cancellationToken);
    }
}
```

</details>

### ReadInt64Async · 37

读取 TwinCAT LINT。

`static Task<long> ReadInt64Async(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L117)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `long`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await client.ReadInt64Async(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample37
{
    public static System.Threading.Tasks.Task<long> ReadInt64Async(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadInt64Async(client, address, cancellationToken);
    }
}
```

</details>

### ReadLTimeAsync · 38

读取 TwinCAT LTIME。

`static Task<TimeSpan> ReadLTimeAsync(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L153)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.TimeSpan`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await client.ReadLTimeAsync(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample38
{
    public static System.Threading.Tasks.Task<System.TimeSpan> ReadLTimeAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadLTimeAsync(client, address, cancellationToken);
    }
}
```

</details>

### ReadManyAsync · 39

批量读取所选点位，按点核对返回值。

`static Task<InduLinkTagReadResult> ReadManyAsync(this IInduLinkClient client, IReadOnlyCollection<InduLinkTag> tags, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L419)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `tags` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Runtime.InduLinkTag>` | 点位集合，顺序与结果对应 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Runtime.InduLinkTagReadResult`。

**注意**　读取完成后按名称使用 TryGetByName 或遍历 Values。多报文不保证对应同一 PLC 扫描周期。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`。

**直接调用**　`var result = await client.ReadManyAsync(tags, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample39
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.InduLinkTagReadResult> ReadManyAsync(
        InduLink.Abstractions.IInduLinkClient client,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Runtime.InduLinkTag> tags,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadManyAsync(client, tags, cancellationToken);
    }
}
```

</details>

### ReadManyAsync · 40

批量读取所选点位，按点核对返回值。

`static Task<InduLinkTagReadResult> ReadManyAsync(this IInduLinkClient client, params InduLinkTag[] tags)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L366)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `tags` | `InduLink.Runtime.InduLinkTag[]` | 点位集合，顺序与结果对应 |

**返回**　等待后得到 `InduLink.Runtime.InduLinkTagReadResult`。

**注意**　读取完成后按名称使用 TryGetByName 或遍历 Values。多报文不保证对应同一 PLC 扫描周期。

**直接调用**　`var result = await client.ReadManyAsync(tags);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample40
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.InduLinkTagReadResult> ReadManyAsync(
        InduLink.Abstractions.IInduLinkClient client,
        InduLink.Runtime.InduLinkTag[] tags)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadManyAsync(client, tags);
    }
}
```

</details>

### ReadManyAsync · 41

批量读取所选点位，按点核对返回值。

`static Task<IReadOnlyDictionary<string, T>> ReadManyAsync<T>(this IInduLinkClient client, IReadOnlyCollection<string> addresses, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L376)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `addresses` | `System.Collections.Generic.IReadOnlyCollection<string>` | 同类型地址列表 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyDictionary<string, T>`。

**注意**　输入同类型地址，结果按协议地址规则索引。任一点坏质量可能使整批抛出，需局部成功时改用点位数组重载。

**直接调用**　`var result = await client.ReadManyAsync<T>(addresses, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample41
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyDictionary<string, T>> ReadManyAsync<T>(
        InduLink.Abstractions.IInduLinkClient client,
        System.Collections.Generic.IReadOnlyCollection<string> addresses,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadManyAsync<T>(client, addresses, cancellationToken);
    }
}
```

</details>

### ReadManyAsync · 42

批量读取所选点位，按点核对返回值。

`static Task<IReadOnlyDictionary<string, T>> ReadManyAsync<T>(this IInduLinkClient client, IReadOnlyCollection<string> addresses, ushort length, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L384)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `addresses` | `System.Collections.Generic.IReadOnlyCollection<string>` | 同类型地址列表 |
| `length` | `ushort` | 按协议和类型指定长度，注意字节与元素的区别 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyDictionary<string, T>`。

**注意**　输入同类型地址，结果按协议地址规则索引。任一点坏质量可能使整批抛出，需局部成功时改用点位数组重载。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`。

**直接调用**　`var result = await client.ReadManyAsync<T>(addresses, length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample42
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyDictionary<string, T>> ReadManyAsync<T>(
        InduLink.Abstractions.IInduLinkClient client,
        System.Collections.Generic.IReadOnlyCollection<string> addresses,
        ushort length,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadManyAsync<T>(
            client,
            addresses,
            length,
            cancellationToken);
    }
}
```

</details>

### ReadManyAsync · 43

批量读取所选点位，按点核对返回值。

`static Task<IReadOnlyDictionary<string, T>> ReadManyAsync<T>(this IInduLinkClient client, params string[] addresses)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L371)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `addresses` | `string[]` | 同类型地址列表 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyDictionary<string, T>`。

**注意**　输入同类型地址，结果按协议地址规则索引。任一点坏质量可能使整批抛出，需局部成功时改用点位数组重载。

**直接调用**　`var result = await client.ReadManyAsync<T>(addresses);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample43
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyDictionary<string, T>> ReadManyAsync<T>(
        InduLink.Abstractions.IInduLinkClient client,
        string[] addresses)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadManyAsync<T>(client, addresses);
    }
}
```

</details>

### ReadSByteAsync · 44

读取 TwinCAT SINT。

`static Task<sbyte> ReadSByteAsync(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L111)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `sbyte`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await client.ReadSByteAsync(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample44
{
    public static System.Threading.Tasks.Task<sbyte> ReadSByteAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadSByteAsync(client, address, cancellationToken);
    }
}
```

</details>

### ReadStringAsync · 45

从指定地址异步读取一个字符串。

`static Task<string> ReadStringAsync(this IInduLinkClient client, string address, ushort length, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L265)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要读取的地址字符串，格式取决于底层协议。 |
| `length` | `ushort` | 要读取的字符串长度（字符数）。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　返回表示读取结果的任务，包含 String 类型的值。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`、`InduLinkDataConversionException`。

**直接调用**　`var result = await client.ReadStringAsync(address, length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample45
{
    public static System.Threading.Tasks.Task<string> ReadStringAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        ushort length,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadStringAsync(
            client,
            address,
            length,
            cancellationToken);
    }
}
```

</details>

### ReadTimeAsync · 46

读取 TwinCAT TIME。

`static Task<TimeSpan> ReadTimeAsync(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L129)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.TimeSpan`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await client.ReadTimeAsync(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample46
{
    public static System.Threading.Tasks.Task<System.TimeSpan> ReadTimeAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadTimeAsync(client, address, cancellationToken);
    }
}
```

</details>

### ReadTimeOfDayAsync · 47

读取 TwinCAT TOD/TIME_OF_DAY。

`static Task<TimeSpan> ReadTimeOfDayAsync(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L147)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.TimeSpan`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await client.ReadTimeOfDayAsync(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample47
{
    public static System.Threading.Tasks.Task<System.TimeSpan> ReadTimeOfDayAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadTimeOfDayAsync(client, address, cancellationToken);
    }
}
```

</details>

### ReadUInt16Async · 48

从指定地址异步读取一个 16 位无符号整数。

`static Task<ushort> ReadUInt16Async(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L189)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要读取的地址字符串，格式取决于底层协议。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　返回表示读取结果的任务，包含 UInt16 类型的值。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`、`InduLinkDataConversionException`。

**直接调用**　`var result = await client.ReadUInt16Async(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample48
{
    public static System.Threading.Tasks.Task<ushort> ReadUInt16Async(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadUInt16Async(client, address, cancellationToken);
    }
}
```

</details>

### ReadUInt32Async · 49

从指定地址异步读取一个 32 位无符号整数。

`static Task<uint> ReadUInt32Async(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L219)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要读取的地址字符串，格式取决于底层协议。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　返回表示读取结果的任务，包含 UInt32 类型的值。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`、`InduLinkDataConversionException`。

**直接调用**　`var result = await client.ReadUInt32Async(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample49
{
    public static System.Threading.Tasks.Task<uint> ReadUInt32Async(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadUInt32Async(client, address, cancellationToken);
    }
}
```

</details>

### ReadUInt64Async · 50

读取 TwinCAT ULINT。

`static Task<ulong> ReadUInt64Async(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L123)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `ulong`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await client.ReadUInt64Async(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample50
{
    public static System.Threading.Tasks.Task<ulong> ReadUInt64Async(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadUInt64Async(client, address, cancellationToken);
    }
}
```

</details>

### ReadValueAsync · 51

从指定地址异步读取指定数据类型和长度的值，并自动转换为泛型类型 。

`static Task<T> ReadValueAsync<T>(this IInduLinkClient client, string address, DataType dataType, ushort length = 1, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L453)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要读取的地址字符串，格式取决于底层协议。 |
| `dataType` | `InduLink.Abstractions.DataType` | 要读取的数据类型，如 Bool、Int32 等。 |
| `length` | `ushort` | 读取的数据长度。对于基本类型通常为 1；对于字符串和字节数组，表示字符数/字节数。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　返回表示读取结果的任务，包含类型 的值。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`、`InduLinkDataConversionException`。

**直接调用**　`var result = await client.ReadValueAsync<T>(address, dataType, length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample51
{
    public static System.Threading.Tasks.Task<T> ReadValueAsync<T>(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        InduLink.Abstractions.DataType dataType,
        ushort length,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadValueAsync<T>(
            client,
            address,
            dataType,
            length,
            cancellationToken);
    }
}
```

</details>

### ReadWStringAsync · 52

按字符数读取 TwinCAT WSTRING。

`static Task<string> ReadWStringAsync(this IInduLinkClient client, string address, ushort length, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L159)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `length` | `ushort` | 按协议和类型指定长度，注意字节与元素的区别 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `string`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await client.ReadWStringAsync(address, length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample52
{
    public static System.Threading.Tasks.Task<string> ReadWStringAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        ushort length,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.ReadWStringAsync(
            client,
            address,
            length,
            cancellationToken);
    }
}
```

</details>

### TryReadAsync · 53

尝试按指定类型读取，失败时查看结果的 ErrorMessage 和 Exception。

`static Task<InduLinkResult<T>> TryReadAsync<T>(this IInduLinkClient client, InduLinkTag<T> tag, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L330)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `tag` | `InduLink.Runtime.InduLinkTag<T>` | 包含地址、类型及长度的点位 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Runtime.InduLinkResult<T>`。只在 IsSuccess 为 true 时读取 Value。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = await client.TryReadAsync<T>(tag, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample53
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.InduLinkResult<T>> TryReadAsync<T>(
        InduLink.Abstractions.IInduLinkClient client,
        InduLink.Runtime.InduLinkTag<T> tag,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.TryReadAsync<T>(client, tag, cancellationToken);
    }
}
```

</details>

### TryReadAsync · 54

尝试按指定类型读取，失败时查看结果的 ErrorMessage 和 Exception。

`static Task<InduLinkResult<T>> TryReadAsync<T>(this IInduLinkClient client, string address, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L320)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Runtime.InduLinkResult<T>`。只在 IsSuccess 为 true 时读取 Value。

**直接调用**　`var result = await client.TryReadAsync<T>(address, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample54
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.InduLinkResult<T>> TryReadAsync<T>(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.TryReadAsync<T>(client, address, cancellationToken);
    }
}
```

</details>

### TryReadAsync · 55

尝试按指定类型读取，失败时查看结果的 ErrorMessage 和 Exception。

`static Task<InduLinkResult<T>> TryReadAsync<T>(this IInduLinkClient client, string address, ushort length, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L325)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `length` | `ushort` | 按协议和类型指定长度，注意字节与元素的区别 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Runtime.InduLinkResult<T>`。只在 IsSuccess 为 true 时读取 Value。

**直接调用**　`var result = await client.TryReadAsync<T>(address, length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample55
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.InduLinkResult<T>> TryReadAsync<T>(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        ushort length,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.TryReadAsync<T>(
            client,
            address,
            length,
            cancellationToken);
    }
}
```

</details>

### TryReadValueAsync · 56

按协议类型和长度读取并转换，先检查 IsSuccess。

`static Task<InduLinkResult<T>> TryReadValueAsync<T>(this IInduLinkClient client, string address, DataType dataType, ushort length = 1, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L337)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `dataType` | `InduLink.Abstractions.DataType` | 协议数据类型，核对位宽和符号 |
| `length` | `ushort` | 按协议和类型指定长度，注意字节与元素的区别 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Runtime.InduLinkResult<T>`。只在 IsSuccess 为 true 时读取 Value。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = await client.TryReadValueAsync<T>(address, dataType, length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample56
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.InduLinkResult<T>> TryReadValueAsync<T>(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        InduLink.Abstractions.DataType dataType,
        ushort length,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.TryReadValueAsync<T>(
            client,
            address,
            dataType,
            length,
            cancellationToken);
    }
}
```

</details>

### UseAsync · 57

连接并执行委托，结束时断开和释放传入客户端。不要传共享实例。

`static Task UseAsync<TClient>(this TClient client, Func<TClient, Task> operation, CancellationToken cancellationToken = default) where TClient : IInduLinkClient` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L35)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `TClient` | 使用的通信客户端 |
| `operation` | `System.Func<TClient, System.Threading.Tasks.Task>` | 本次操作或执行委托 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　委托内等待所有通信结束。此方法退出后客户端会被释放。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await client.UseAsync<TClient>(operation, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample57
{
    public static System.Threading.Tasks.Task UseAsync<TClient>(
        TClient client,
        System.Func<TClient, System.Threading.Tasks.Task> operation,
        System.Threading.CancellationToken cancellationToken)
        where TClient : InduLink.Abstractions.IInduLinkClient
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.UseAsync<TClient>(
            client,
            operation,
            cancellationToken);
    }
}
```

</details>

### UseAsync · 58

连接并执行委托，结束时断开和释放传入客户端。不要传共享实例。

`static Task<TResult> UseAsync<TClient, TResult>(this TClient client, Func<TClient, Task<TResult>> operation, CancellationToken cancellationToken = default) where TClient : IInduLinkClient` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L65)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `TClient` | 使用的通信客户端 |
| `operation` | `System.Func<TClient, System.Threading.Tasks.Task<TResult>>` | 本次操作或执行委托 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `TResult`。

**注意**　委托内等待所有通信结束。此方法退出后客户端会被释放。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = await client.UseAsync<TClient, TResult>(operation, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample58
{
    public static System.Threading.Tasks.Task<TResult> UseAsync<TClient, TResult>(
        TClient client,
        System.Func<TClient, System.Threading.Tasks.Task<TResult>> operation,
        System.Threading.CancellationToken cancellationToken)
        where TClient : InduLink.Abstractions.IInduLinkClient
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.UseAsync<TClient, TResult>(
            client,
            operation,
            cancellationToken);
    }
}
```

</details>

### WriteAsync · 59

向指定地址异步写入一个布尔值。

`static Task WriteAsync(this IInduLinkClient client, string address, bool value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.cs#L480)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要写入的地址字符串。 |
| `value` | `bool` | 要写入的布尔值。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　表示异步写入操作的任务。

**注意**　根据 value 的静态类型选择重载。写 INT 用 short，REAL 用 float。超时后先核对，禁止自动重复发送。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`await client.WriteAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample59
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        bool value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteAsync(client, address, value, cancellationToken);
    }
}
```

</details>

### WriteAsync · 60

向指定地址异步写入一个字节数组，写入长度由数组长度自动推断。

`static Task WriteAsync(this IInduLinkClient client, string address, byte[] value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L125)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要写入的地址字符串。 |
| `value` | `byte[]` | 要写入的字节数组。如果为 null，则写入空数组。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　表示异步写入操作的任务。

**注意**　根据 value 的静态类型选择重载。写 INT 用 short，REAL 用 float。超时后先核对，禁止自动重复发送。

**直接调用**　`await client.WriteAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample60
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        byte[] value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteAsync(client, address, value, cancellationToken);
    }
}
```

</details>

### WriteAsync · 61

向指定地址异步写入一个双精度浮点数。

`static Task WriteAsync(this IInduLinkClient client, string address, double value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L98)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要写入的地址字符串。 |
| `value` | `double` | 要写入的 Double 值。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　表示异步写入操作的任务。

**注意**　根据 value 的静态类型选择重载。写 INT 用 short，REAL 用 float。超时后先核对，禁止自动重复发送。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`await client.WriteAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample61
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        double value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteAsync(client, address, value, cancellationToken);
    }
}
```

</details>

### WriteAsync · 62

向指定地址异步写入一个单精度浮点数。

`static Task WriteAsync(this IInduLinkClient client, string address, float value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L83)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要写入的地址字符串。 |
| `value` | `float` | 要写入的 Single 值。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　表示异步写入操作的任务。

**注意**　根据 value 的静态类型选择重载。写 INT 用 short，REAL 用 float。超时后先核对，禁止自动重复发送。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`await client.WriteAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample62
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        float value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteAsync(client, address, value, cancellationToken);
    }
}
```

</details>

### WriteAsync · 63

向指定地址异步写入一个 32 位有符号整数。

`static Task WriteAsync(this IInduLinkClient client, string address, int value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L53)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要写入的地址字符串。 |
| `value` | `int` | 要写入的 Int32 值。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　表示异步写入操作的任务。

**注意**　根据 value 的静态类型选择重载。写 INT 用 short，REAL 用 float。超时后先核对，禁止自动重复发送。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`await client.WriteAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample63
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        int value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteAsync(client, address, value, cancellationToken);
    }
}
```

</details>

### WriteAsync · 64

写入 TwinCAT LINT。

`static Task WriteAsync(this IInduLinkClient client, string address, long value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L378)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `value` | `long` | 与声明类型匹配的值 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　根据 value 的静态类型选择重载。写 INT 用 short，REAL 用 float。超时后先核对，禁止自动重复发送。

**直接调用**　`await client.WriteAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample64
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        long value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteAsync(client, address, value, cancellationToken);
    }
}
```

</details>

### WriteAsync · 65

写入 TwinCAT SINT。

`static Task WriteAsync(this IInduLinkClient client, string address, sbyte value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L372)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `value` | `sbyte` | 与声明类型匹配的值 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　根据 value 的静态类型选择重载。写 INT 用 short，REAL 用 float。超时后先核对，禁止自动重复发送。

**直接调用**　`await client.WriteAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample65
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        sbyte value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteAsync(client, address, value, cancellationToken);
    }
}
```

</details>

### WriteAsync · 66

向指定地址异步写入一个 16 位有符号整数。

`static Task WriteAsync(this IInduLinkClient client, string address, short value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L23)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要写入的地址字符串。 |
| `value` | `short` | 要写入的 Int16 值。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　表示异步写入操作的任务。

**注意**　根据 value 的静态类型选择重载。写 INT 用 short，REAL 用 float。超时后先核对，禁止自动重复发送。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`await client.WriteAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample66
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        short value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteAsync(client, address, value, cancellationToken);
    }
}
```

</details>

### WriteAsync · 67

向指定地址异步写入一个字符串，写入长度由字符串长度自动推断。

`static Task WriteAsync(this IInduLinkClient client, string address, string value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L111)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要写入的地址字符串。 |
| `value` | `string` | 要写入的字符串值。如果为 null，则写入空字符串。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　表示异步写入操作的任务。

**注意**　根据 value 的静态类型选择重载。写 INT 用 short，REAL 用 float。超时后先核对，禁止自动重复发送。

**直接调用**　`await client.WriteAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample67
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        string value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteAsync(client, address, value, cancellationToken);
    }
}
```

</details>

### WriteAsync · 68

写入 TwinCAT TIME。

`static Task WriteAsync(this IInduLinkClient client, string address, TimeSpan value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L390)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `value` | `System.TimeSpan` | 与声明类型匹配的值 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　根据 value 的静态类型选择重载。写 INT 用 short，REAL 用 float。超时后先核对，禁止自动重复发送。

**直接调用**　`await client.WriteAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample68
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.TimeSpan value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteAsync(client, address, value, cancellationToken);
    }
}
```

</details>

### WriteAsync · 69

向指定地址异步写入一个 32 位无符号整数。

`static Task WriteAsync(this IInduLinkClient client, string address, uint value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L68)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要写入的地址字符串。 |
| `value` | `uint` | 要写入的 UInt32 值。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　表示异步写入操作的任务。

**注意**　根据 value 的静态类型选择重载。写 INT 用 short，REAL 用 float。超时后先核对，禁止自动重复发送。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`await client.WriteAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample69
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        uint value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteAsync(client, address, value, cancellationToken);
    }
}
```

</details>

### WriteAsync · 70

写入 TwinCAT ULINT。

`static Task WriteAsync(this IInduLinkClient client, string address, ulong value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L384)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `value` | `ulong` | 与声明类型匹配的值 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　根据 value 的静态类型选择重载。写 INT 用 short，REAL 用 float。超时后先核对，禁止自动重复发送。

**直接调用**　`await client.WriteAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample70
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        ulong value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteAsync(client, address, value, cancellationToken);
    }
}
```

</details>

### WriteAsync · 71

向指定地址异步写入一个 16 位无符号整数。

`static Task WriteAsync(this IInduLinkClient client, string address, ushort value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L38)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要写入的地址字符串。 |
| `value` | `ushort` | 要写入的 UInt16 值。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　表示异步写入操作的任务。

**注意**　根据 value 的静态类型选择重载。写 INT 用 short，REAL 用 float。超时后先核对，禁止自动重复发送。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`await client.WriteAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample71
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        ushort value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteAsync(client, address, value, cancellationToken);
    }
}
```

</details>

### WriteAsync · 72

按目标点的数据类型提交写入。

`static Task WriteAsync<T>(this IInduLinkClient client, InduLinkTag<T> tag, T value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L131)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `tag` | `InduLink.Runtime.InduLinkTag<T>` | 包含地址、类型及长度的点位 |
| `value` | `T` | 与声明类型匹配的值 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　根据 value 的静态类型选择重载。写 INT 用 short，REAL 用 float。超时后先核对，禁止自动重复发送。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await client.WriteAsync<T>(tag, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample72
{
    public static System.Threading.Tasks.Task WriteAsync<T>(
        InduLink.Abstractions.IInduLinkClient client,
        InduLink.Runtime.InduLinkTag<T> tag,
        T value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteAsync<T>(client, tag, value, cancellationToken);
    }
}
```

</details>

### WriteByteArrayAsync · 73

向指定地址异步写入一个字节数组。

`static Task WriteByteArrayAsync(this IInduLinkClient client, string address, byte[] value, ushort length, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L211)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要写入的地址字符串。 |
| `value` | `byte[]` | 要写入的字节数组。如果为 null，则写入空数组。 |
| `length` | `ushort` | 数组元素数量，需匹配目标数组范围 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　表示异步写入操作的任务。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`await client.WriteByteArrayAsync(address, value, length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample73
{
    public static System.Threading.Tasks.Task WriteByteArrayAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        byte[] value,
        ushort length,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteByteArrayAsync(
            client,
            address,
            value,
            length,
            cancellationToken);
    }
}
```

</details>

### WriteDateAsync · 74

写入 TwinCAT DATE。

`static Task WriteDateAsync(this IInduLinkClient client, string address, DateTimeOffset value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L396)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `value` | `System.DateTimeOffset` | 与声明类型匹配的值 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await client.WriteDateAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample74
{
    public static System.Threading.Tasks.Task WriteDateAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.DateTimeOffset value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteDateAsync(
            client,
            address,
            value,
            cancellationToken);
    }
}
```

</details>

### WriteDateTimeAsync · 75

写入 TwinCAT DT/DATE_AND_TIME。

`static Task WriteDateTimeAsync(this IInduLinkClient client, string address, DateTimeOffset value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L402)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `value` | `System.DateTimeOffset` | 与声明类型匹配的值 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await client.WriteDateTimeAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample75
{
    public static System.Threading.Tasks.Task WriteDateTimeAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.DateTimeOffset value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteDateTimeAsync(
            client,
            address,
            value,
            cancellationToken);
    }
}
```

</details>

### WriteLTimeAsync · 76

写入 TwinCAT LTIME。

`static Task WriteLTimeAsync(this IInduLinkClient client, string address, TimeSpan value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L414)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `value` | `System.TimeSpan` | 与声明类型匹配的值 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await client.WriteLTimeAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample76
{
    public static System.Threading.Tasks.Task WriteLTimeAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.TimeSpan value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteLTimeAsync(
            client,
            address,
            value,
            cancellationToken);
    }
}
```

</details>

### WriteManyAsync · 77

批量提交写入，拆包后可能部分成功。

`static Task WriteManyAsync(this IInduLinkClient client, IReadOnlyCollection<InduLinkWrite> writes, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L166)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `writes` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Runtime.InduLinkWrite>` | 写入项集合 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`。

**直接调用**　`await client.WriteManyAsync(writes, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample77
{
    public static System.Threading.Tasks.Task WriteManyAsync(
        InduLink.Abstractions.IInduLinkClient client,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Runtime.InduLinkWrite> writes,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteManyAsync(client, writes, cancellationToken);
    }
}
```

</details>

### WriteManyAsync · 78

批量提交写入，拆包后可能部分成功。

`static Task WriteManyAsync(this IInduLinkClient client, params InduLinkWrite[] writes)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L138)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `writes` | `InduLink.Runtime.InduLinkWrite[]` | 写入项集合 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await client.WriteManyAsync(writes);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample78
{
    public static System.Threading.Tasks.Task WriteManyAsync(
        InduLink.Abstractions.IInduLinkClient client,
        InduLink.Runtime.InduLinkWrite[] writes)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteManyAsync(client, writes);
    }
}
```

</details>

### WriteManyAsync · 79

批量提交写入，拆包后可能部分成功。

`static Task WriteManyAsync<T>(this IInduLinkClient client, IReadOnlyDictionary<string, T> values, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L143)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `values` | `System.Collections.Generic.IReadOnlyDictionary<string, T>` | 多个值或结果，核对顺序和类型 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`。

**直接调用**　`await client.WriteManyAsync<T>(values, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample79
{
    public static System.Threading.Tasks.Task WriteManyAsync<T>(
        InduLink.Abstractions.IInduLinkClient client,
        System.Collections.Generic.IReadOnlyDictionary<string, T> values,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteManyAsync<T>(client, values, cancellationToken);
    }
}
```

</details>

### WriteStringAsync · 80

向指定地址异步写入一个字符串。

`static Task WriteStringAsync(this IInduLinkClient client, string address, string value, ushort length, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L195)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要写入的地址字符串。 |
| `value` | `string` | 要写入的字符串值。如果为 null，则写入空字符串。 |
| `length` | `ushort` | 要写入的字符串长度（字符数）。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　表示异步写入操作的任务。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`await client.WriteStringAsync(address, value, length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample80
{
    public static System.Threading.Tasks.Task WriteStringAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        string value,
        ushort length,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteStringAsync(
            client,
            address,
            value,
            length,
            cancellationToken);
    }
}
```

</details>

### WriteTimeOfDayAsync · 81

写入 TwinCAT TOD/TIME_OF_DAY。

`static Task WriteTimeOfDayAsync(this IInduLinkClient client, string address, TimeSpan value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L408)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `value` | `System.TimeSpan` | 与声明类型匹配的值 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await client.WriteTimeOfDayAsync(address, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample81
{
    public static System.Threading.Tasks.Task WriteTimeOfDayAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        System.TimeSpan value,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteTimeOfDayAsync(
            client,
            address,
            value,
            cancellationToken);
    }
}
```

</details>

### WriteValueAsync · 82

向指定地址异步写入一个指定数据类型和长度的值。

`static Task WriteValueAsync(this IInduLinkClient client, string address, DataType dataType, object value, ushort length = 1, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L228)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 工业客户端实例。 |
| `address` | `string` | 要写入的地址字符串。 |
| `dataType` | `InduLink.Abstractions.DataType` | 要写入的数据类型，如 Bool、Int32 等。 |
| `value` | `object` | 要写入的值对象。 |
| `length` | `ushort` | 写入的数据长度。对于基本类型通常为 1；对于字符串和字节数组，表示字符数/字节数。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消异步操作的取消令牌。 |

**返回**　表示异步写入操作的任务。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`await client.WriteValueAsync(address, dataType, value, length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample82
{
    public static System.Threading.Tasks.Task WriteValueAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        InduLink.Abstractions.DataType dataType,
        object value,
        ushort length,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteValueAsync(
            client,
            address,
            dataType,
            value,
            length,
            cancellationToken);
    }
}
```

</details>

### WriteWStringAsync · 83

按字符数写入 TwinCAT WSTRING。

`static Task WriteWStringAsync(this IInduLinkClient client, string address, string value, ushort length, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkClientQuickExtensions.Write.cs#L420)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `value` | `string` | 与声明类型匹配的值 |
| `length` | `ushort` | 按协议和类型指定长度，注意字节与元素的区别 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await client.WriteWStringAsync(address, value, length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkClientQuickExtensionsExample83
{
    public static System.Threading.Tasks.Task WriteWStringAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        string value,
        ushort length,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkClientQuickExtensions.WriteWStringAsync(
            client,
            address,
            value,
            length,
            cancellationToken);
    }
}
```

</details>

## InduLinkConnectionTestResult

命名空间 `InduLink.Runtime`。

### InduLinkConnectionTestResult 构造函数 · 84

创建连接诊断结果。

`InduLinkConnectionTestResult(string deviceId, ProtocolKind protocol, bool isSuccess, long elapsedMilliseconds, HealthSnapshot health, string errorMessage, Exception exception)` · [源码](../../InduLink.Core/InduLinkDiagnostics.cs#L13)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `protocol` | `InduLink.Abstractions.ProtocolKind` | 协议标识 |
| `isSuccess` | `bool` | 标记 isSuccess 是否成立，依据实际能力或当前状态提供 |
| `elapsedMilliseconds` | `long` | 本次耗时，毫秒 |
| `health` | `InduLink.Abstractions.HealthSnapshot` | 当次连接健康快照 |
| `errorMessage` | `string` | 失败原因，勿包含凭据 |
| `exception` | `System.Exception` | 原始异常 |

**返回**　返回新建的 `InduLink.Runtime.InduLinkConnectionTestResult` 实例。

**直接调用**　`var result = new InduLinkConnectionTestResult(deviceId, protocol, isSuccess, elapsedMilliseconds, health, errorMessage, exception);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConnectionTestResultExample84
{
    public static InduLink.Runtime.InduLinkConnectionTestResult CreateInduLinkConnectionTestResult(
        string deviceId,
        InduLink.Abstractions.ProtocolKind protocol,
        bool isSuccess,
        long elapsedMilliseconds,
        InduLink.Abstractions.HealthSnapshot health,
        string errorMessage,
        System.Exception exception)
    {
        return new InduLink.Runtime.InduLinkConnectionTestResult(
            deviceId,
            protocol,
            isSuccess,
            elapsedMilliseconds,
            health,
            errorMessage,
            exception);
    }
}
```

</details>

### ToString · 85

返回适合日志和界面显示的诊断摘要。

`string ToString()` · [源码](../../InduLink.Core/InduLinkDiagnostics.cs#L47)

无需传入参数。

**返回**　返回 `string`。

**直接调用**　`var result = target.ToString();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConnectionTestResultExample85
{
    public static string GetText(
        InduLink.Runtime.InduLinkConnectionTestResult target)
    {
        return target.ToString();
    }
}
```

</details>

## InduLinkDeviceConfig

命名空间 `InduLink.Runtime.Configuration`。

### ResolvePointsFile · 86

从配置目录解析点位文件路径。

`string ResolvePointsFile(string configDirectory)` · [源码](../../InduLink.Core/Configuration/InduLinkDeviceConfig.cs#L31)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `configDirectory` | `string` | 解析相对点表路径的基准目录 |

**返回**　返回 `string`。

声明或方法体中可见的异常包括 `ArgumentException`、`InvalidOperationException`。

**直接调用**　`var result = target.ResolvePointsFile(configDirectory);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDeviceConfigExample86
{
    public static string ResolvePointsFile(
        InduLink.Runtime.Configuration.InduLinkDeviceConfig target,
        string configDirectory)
    {
        return target.ResolvePointsFile(configDirectory);
    }
}
```

</details>

## InduLinkDiagnosticsExtensions

命名空间 `InduLink.Runtime`。

### TestAsync · 87

检查连接和健康信息。仅在原先未连接时尝试连接并在结束时断开，不执行点位读取。

`static Task<InduLinkConnectionTestResult> TestAsync(this IInduLinkClient client, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Core/InduLinkDiagnostics.cs#L59)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Runtime.InduLinkConnectionTestResult`。

**注意**　检查 IsSuccess 和 Exception。自检前已连接时复用现有会话。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = await client.TestAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDiagnosticsExtensionsExample87
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.InduLinkConnectionTestResult> TestAsync(
        InduLink.Abstractions.IInduLinkClient client,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Runtime.InduLinkDiagnosticsExtensions.TestAsync(client, cancellationToken);
    }
}
```

</details>

## InduLinkProtocolProvider

命名空间 `InduLink.Runtime.Configuration`。

### CreateClient · 88

使用设备配置构造通信客户端，调用方负责连接和释放。

`IInduLinkClient CreateClient(InduLinkDeviceConfig device, IInduLinkLogger logger)` · [源码](../../InduLink.Core/Configuration/ProtocolRegistry.cs#L40)

类型约束 `where TSettings : class, IProtocolSettings, new()`。

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `device` | `InduLink.Runtime.Configuration.InduLinkDeviceConfig` | 设备定义 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回 `InduLink.Abstractions.IInduLinkClient`。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`。

**直接调用**　`var result = target.CreateClient(device, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkProtocolProviderExample88
{
    public static InduLink.Abstractions.IInduLinkClient CreateClient<TSettings>(
        InduLink.Runtime.Configuration.InduLinkProtocolProvider<TSettings> target,
        InduLink.Runtime.Configuration.InduLinkDeviceConfig device,
        InduLink.Diagnostics.IInduLinkLogger logger)
        where TSettings : class, InduLink.Runtime.Configuration.IProtocolSettings, new()
    {
        return target.CreateClient(device, logger);
    }
}
```

</details>

### CreateDefaultSettings · 89

生成协议的默认配置，使用前核对设备特有参数。

`IProtocolSettings CreateDefaultSettings()` · [源码](../../InduLink.Core/Configuration/ProtocolRegistry.cs#L28)

类型约束 `where TSettings : class, IProtocolSettings, new()`。

无需传入参数。

**返回**　返回 `InduLink.Runtime.Configuration.IProtocolSettings`。

**直接调用**　`var result = target.CreateDefaultSettings();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkProtocolProviderExample89
{
    public static InduLink.Runtime.Configuration.IProtocolSettings CreateDefaultSettings<TSettings>(
        InduLink.Runtime.Configuration.InduLinkProtocolProvider<TSettings> target)
        where TSettings : class, InduLink.Runtime.Configuration.IProtocolSettings, new()
    {
        return target.CreateDefaultSettings();
    }
}
```

</details>

### Validate · 90

检查配置并收集校验结果，不能据此判断设备在线。

`IReadOnlyList<string> Validate(IProtocolSettings settings)` · [源码](../../InduLink.Core/Configuration/ProtocolRegistry.cs#L33)

类型约束 `where TSettings : class, IProtocolSettings, new()`。

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `settings` | `InduLink.Runtime.Configuration.IProtocolSettings` | 与所选协议匹配的参数 |

**返回**　返回 `System.Collections.Generic.IReadOnlyList<string>`。

**直接调用**　`var result = target.Validate(settings);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkProtocolProviderExample90
{
    public static System.Collections.Generic.IReadOnlyList<string> Validate<TSettings>(
        InduLink.Runtime.Configuration.InduLinkProtocolProvider<TSettings> target,
        InduLink.Runtime.Configuration.IProtocolSettings settings)
        where TSettings : class, InduLink.Runtime.Configuration.IProtocolSettings, new()
    {
        return target.Validate(settings);
    }
}
```

</details>

## InduLinkProtocolRegistry

命名空间 `InduLink.Runtime.Configuration`。

### Get · 91

按名称取得目标，缺失时检查名称及配置。

`IInduLinkProtocolProvider Get(string protocol)` · [源码](../../InduLink.Core/Configuration/ProtocolRegistry.cs#L119)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `protocol` | `string` | 协议标识 |

**返回**　返回 `InduLink.Runtime.Configuration.IInduLinkProtocolProvider`。

声明或方法体中可见的异常包括 `KeyNotFoundException`。

**直接调用**　`var result = target.Get(protocol);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkProtocolRegistryExample91
{
    public static InduLink.Runtime.Configuration.IInduLinkProtocolProvider Get(
        InduLink.Runtime.Configuration.InduLinkProtocolRegistry target,
        string protocol)
    {
        return target.Get(protocol);
    }
}
```

</details>

### Register · 92

将协议提供程序加入当前注册表。

`InduLinkProtocolRegistry Register(IInduLinkProtocolProvider provider)` · [源码](../../InduLink.Core/Configuration/ProtocolRegistry.cs#L91)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `provider` | `InduLink.Runtime.Configuration.IInduLinkProtocolProvider` | 协议注册项 |

**返回**　返回 `InduLink.Runtime.Configuration.InduLinkProtocolRegistry`。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`、`InvalidOperationException`。

**直接调用**　`var result = target.Register(provider);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkProtocolRegistryExample92
{
    public static InduLink.Runtime.Configuration.InduLinkProtocolRegistry Register(
        InduLink.Runtime.Configuration.InduLinkProtocolRegistry target,
        InduLink.Runtime.Configuration.IInduLinkProtocolProvider provider)
    {
        return target.Register(provider);
    }
}
```

</details>

### TryGet · 93

按名称查找，成功时使用输出对象。

`bool TryGet(string protocol, out IInduLinkProtocolProvider provider)` · [源码](../../InduLink.Core/Configuration/ProtocolRegistry.cs#L113)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `protocol` | `string` | 协议标识 |
| `provider` | `out InduLink.Runtime.Configuration.IInduLinkProtocolProvider` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.TryGet(protocol, out provider);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkProtocolRegistryExample93
{
    public static bool TryGet(
        InduLink.Runtime.Configuration.InduLinkProtocolRegistry target,
        string protocol,
        out InduLink.Runtime.Configuration.IInduLinkProtocolProvider provider)
    {
        return target.TryGet(protocol, out provider);
    }
}
```

</details>

## InduLinkResult

命名空间 `InduLink.Runtime`。

### Failure · 94

创建失败结果。

`static InduLinkResult<T> Failure(string errorMessage, DataValue dataValue = null, Exception exception = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L113)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `errorMessage` | `string` | 失败原因，勿包含凭据 |
| `dataValue` | `InduLink.Abstractions.DataValue` | 含时间、质量与错误的原始结果 |
| `exception` | `System.Exception` | 原始异常 |

**返回**　返回 `InduLink.Runtime.InduLinkResult<T>`。只在 IsSuccess 为 true 时读取 Value。

**直接调用**　`var result = InduLinkResult<T>.Failure(errorMessage, dataValue, exception);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkResultExample94
{
    public static InduLink.Runtime.InduLinkResult<T> Failure<T>(
        string errorMessage,
        InduLink.Abstractions.DataValue dataValue,
        System.Exception exception)
    {
        return InduLink.Runtime.InduLinkResult<T>.Failure(errorMessage, dataValue, exception);
    }
}
```

</details>

### Success · 95

创建成功结果。

`static InduLinkResult<T> Success(T value, DataValue dataValue)` · [源码](../../InduLink.Core/InduLinkTags.cs#L107)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `value` | `T` | 与声明类型匹配的值 |
| `dataValue` | `InduLink.Abstractions.DataValue` | 含时间、质量与错误的原始结果 |

**返回**　返回 `InduLink.Runtime.InduLinkResult<T>`。只在 IsSuccess 为 true 时读取 Value。

**直接调用**　`var result = InduLinkResult<T>.Success(value, dataValue);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkResultExample95
{
    public static InduLink.Runtime.InduLinkResult<T> Success<T>(
        T value,
        InduLink.Abstractions.DataValue dataValue)
    {
        return InduLink.Runtime.InduLinkResult<T>.Success(value, dataValue);
    }
}
```

</details>

## InduLinkTag

命名空间 `InduLink.Runtime`。

### InduLinkTag 构造函数 · 96

创建一个非泛型点位定义。

`InduLinkTag(string address, DataType dataType, ushort length = 1, string name = null, bool writable = false)` · [源码](../../InduLink.Core/InduLinkTags.cs#L12)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `dataType` | `InduLink.Abstractions.DataType` | 协议数据类型，核对位宽和符号 |
| `length` | `ushort` | 按协议和类型指定长度，注意字节与元素的区别 |
| `name` | `string` | 当前集合内的名称 |
| `writable` | `bool` | 是否允许写入 |

**返回**　返回新建的 `InduLink.Runtime.InduLinkTag` 实例。

声明或方法体中可见的异常包括 `ArgumentException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new InduLinkTag(address, dataType, length, name, writable);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagExample96
{
    public static InduLink.Runtime.InduLinkTag CreateInduLinkTag(
        string address,
        InduLink.Abstractions.DataType dataType,
        ushort length,
        string name,
        bool writable)
    {
        return new InduLink.Runtime.InduLinkTag(address, dataType, length, name, writable);
    }
}
```

</details>

### InduLinkTag 构造函数 · 97

创建一个强类型点位定义。

`InduLinkTag<T>(string address, DataType dataType, ushort length = 1, string name = null, bool writable = false)` · [源码](../../InduLink.Core/InduLinkTags.cs#L50)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `dataType` | `InduLink.Abstractions.DataType` | 协议数据类型，核对位宽和符号 |
| `length` | `ushort` | 按协议和类型指定长度，注意字节与元素的区别 |
| `name` | `string` | 当前集合内的名称 |
| `writable` | `bool` | 是否允许写入 |

**返回**　返回新建的 `InduLink.Runtime.InduLinkTag<T>` 实例。

**直接调用**　`var result = new InduLinkTag<T>(address, dataType, length, name, writable);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagExample97
{
    public static InduLink.Runtime.InduLinkTag<T> CreateInduLinkTag<T>(
        string address,
        InduLink.Abstractions.DataType dataType,
        ushort length,
        string name,
        bool writable)
    {
        return new InduLink.Runtime.InduLinkTag<T>(address, dataType, length, name, writable);
    }
}
```

</details>

### WithValue · 98

将点位和值组合成可用于批量写入的请求。

`InduLinkWrite WithValue(T value)` · [源码](../../InduLink.Core/InduLinkTags.cs#L56)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `value` | `T` | 与声明类型匹配的值 |

**返回**　返回 `InduLink.Runtime.InduLinkWrite`。

**直接调用**　`var result = target.WithValue(value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagExample98
{
    public static InduLink.Runtime.InduLinkWrite WithValue<T>(
        InduLink.Runtime.InduLinkTag<T> target,
        T value)
    {
        return target.WithValue(value);
    }
}
```

</details>

## InduLinkTagReadResult

命名空间 `InduLink.Runtime`。

### InduLinkTagReadResult 构造函数 · 99

创建批量读取结果；点位与值必须按索引一一对应。

`InduLinkTagReadResult(IReadOnlyList<InduLinkTag> tags, IReadOnlyList<DataValue> values, StringComparer addressComparer = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L127)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tags` | `System.Collections.Generic.IReadOnlyList<InduLink.Runtime.InduLinkTag>` | 点位集合，顺序与结果对应 |
| `values` | `System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.DataValue>` | 多个值或结果，核对顺序和类型 |
| `addressComparer` | `System.StringComparer` | 按协议选择的地址比较规则 |

**返回**　返回新建的 `InduLink.Runtime.InduLinkTagReadResult` 实例。

**注意**　先区分找不到、质量异常和数值本身为零。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`。

**直接调用**　`var result = new InduLinkTagReadResult(tags, values, addressComparer);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample99
{
    public static InduLink.Runtime.InduLinkTagReadResult CreateInduLinkTagReadResult(
        System.Collections.Generic.IReadOnlyList<InduLink.Runtime.InduLinkTag> tags,
        System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.DataValue> values,
        System.StringComparer addressComparer)
    {
        return new InduLink.Runtime.InduLinkTagReadResult(tags, values, addressComparer);
    }
}
```

</details>

### Get · 100

按强类型点位取得并转换值。

`T Get<T>(InduLinkTag<T> tag)` · [源码](../../InduLink.Core/InduLinkTags.cs#L160)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tag` | `InduLink.Runtime.InduLinkTag<T>` | 包含地址、类型及长度的点位 |

**返回**　返回 `T`。

**注意**　先区分找不到、质量异常和数值本身为零。

声明或方法体中可见的异常包括 `ArgumentNullException`、`KeyNotFoundException`。

**直接调用**　`var result = target.Get<T>(tag);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample100
{
    public static T Get<T>(
        InduLink.Runtime.InduLinkTagReadResult target,
        InduLink.Runtime.InduLinkTag<T> tag)
    {
        return target.Get<T>(tag);
    }
}
```

</details>

### Get · 101

按地址取得并转换值。

`T Get<T>(string address)` · [源码](../../InduLink.Core/InduLinkTags.cs#L177)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回 `T`。

**注意**　先区分找不到、质量异常和数值本身为零。

声明或方法体中可见的异常包括 `ArgumentException`、`KeyNotFoundException`。

**直接调用**　`var result = target.Get<T>(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample101
{
    public static T Get<T>(
        InduLink.Runtime.InduLinkTagReadResult target,
        string address)
    {
        return target.Get<T>(address);
    }
}
```

</details>

### GetBool · 102

从本轮结果取值，缺失、坏质量或转换失败会抛出异常。不会重新访问设备。

`bool GetBool(string name)` · [源码](../../InduLink.Core/ReadGroup.cs#L103)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `bool`。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.GetBool(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample102
{
    public static bool GetBool(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name)
    {
        return target.GetBool(name);
    }
}
```

</details>

### GetByName · 103

按业务名称取得值，名称不区分大小写；缺失、重名、坏质量或转换失败时抛出异常。

`T GetByName<T>(string tagName)` · [源码](../../InduLink.Core/InduLinkTags.cs#L191)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tagName` | `string` | 点表名称，区别于物理地址 |

**返回**　返回 `T`。

**注意**　先区分找不到、质量异常和数值本身为零。

声明或方法体中可见的异常包括 `ArgumentException`、`KeyNotFoundException`、`InvalidOperationException`。

**直接调用**　`var result = target.GetByName<T>(tagName);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample103
{
    public static T GetByName<T>(
        InduLink.Runtime.InduLinkTagReadResult target,
        string tagName)
    {
        return target.GetByName<T>(tagName);
    }
}
```

</details>

### GetByte · 104

从本轮结果取值，缺失、坏质量或转换失败会抛出异常。不会重新访问设备。

`byte GetByte(string name)` · [源码](../../InduLink.Core/ReadGroup.cs#L148)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `byte`。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.GetByte(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample104
{
    public static byte GetByte(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name)
    {
        return target.GetByte(name);
    }
}
```

</details>

### GetBytes · 105

从本轮结果取值，缺失、坏质量或转换失败会抛出异常。不会重新访问设备。

`byte[] GetBytes(string name)` · [源码](../../InduLink.Core/ReadGroup.cs#L158)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `byte[]`。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.GetBytes(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample105
{
    public static byte[] GetBytes(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name)
    {
        return target.GetBytes(name);
    }
}
```

</details>

### GetDouble · 106

从本轮结果取值，缺失、坏质量或转换失败会抛出异常。不会重新访问设备。

`double GetDouble(string name)` · [源码](../../InduLink.Core/ReadGroup.cs#L143)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `double`。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.GetDouble(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample106
{
    public static double GetDouble(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name)
    {
        return target.GetDouble(name);
    }
}
```

</details>

### GetFloat · 107

从本轮结果取值，缺失、坏质量或转换失败会抛出异常。不会重新访问设备。

`float GetFloat(string name)` · [源码](../../InduLink.Core/ReadGroup.cs#L138)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `float`。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.GetFloat(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample107
{
    public static float GetFloat(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name)
    {
        return target.GetFloat(name);
    }
}
```

</details>

### GetInt16 · 108

从本轮结果取值，缺失、坏质量或转换失败会抛出异常。不会重新访问设备。

`short GetInt16(string name)` · [源码](../../InduLink.Core/ReadGroup.cs#L108)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `short`。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.GetInt16(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample108
{
    public static short GetInt16(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name)
    {
        return target.GetInt16(name);
    }
}
```

</details>

### GetInt32 · 109

从本轮结果取值，缺失、坏质量或转换失败会抛出异常。不会重新访问设备。

`int GetInt32(string name)` · [源码](../../InduLink.Core/ReadGroup.cs#L118)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `int`。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.GetInt32(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample109
{
    public static int GetInt32(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name)
    {
        return target.GetInt32(name);
    }
}
```

</details>

### GetInt64 · 110

从本轮结果取值，缺失、坏质量或转换失败会抛出异常。不会重新访问设备。

`long GetInt64(string name)` · [源码](../../InduLink.Core/ReadGroup.cs#L128)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `long`。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.GetInt64(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample110
{
    public static long GetInt64(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name)
    {
        return target.GetInt64(name);
    }
}
```

</details>

### GetString · 111

从本轮结果取值，缺失、坏质量或转换失败会抛出异常。不会重新访问设备。

`string GetString(string name)` · [源码](../../InduLink.Core/ReadGroup.cs#L153)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `string`。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.GetString(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample111
{
    public static string GetString(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name)
    {
        return target.GetString(name);
    }
}
```

</details>

### GetUInt16 · 112

从本轮结果取值，缺失、坏质量或转换失败会抛出异常。不会重新访问设备。

`ushort GetUInt16(string name)` · [源码](../../InduLink.Core/ReadGroup.cs#L113)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `ushort`。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.GetUInt16(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample112
{
    public static ushort GetUInt16(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name)
    {
        return target.GetUInt16(name);
    }
}
```

</details>

### GetUInt32 · 113

从本轮结果取值，缺失、坏质量或转换失败会抛出异常。不会重新访问设备。

`uint GetUInt32(string name)` · [源码](../../InduLink.Core/ReadGroup.cs#L123)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `uint`。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.GetUInt32(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample113
{
    public static uint GetUInt32(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name)
    {
        return target.GetUInt32(name);
    }
}
```

</details>

### GetUInt64 · 114

从本轮结果取值，缺失、坏质量或转换失败会抛出异常。不会重新访问设备。

`ulong GetUInt64(string name)` · [源码](../../InduLink.Core/ReadGroup.cs#L133)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `ulong`。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.GetUInt64(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample114
{
    public static ulong GetUInt64(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name)
    {
        return target.GetUInt64(name);
    }
}
```

</details>

### TryGetBool · 115

尝试取得本轮结果，名称缺失、坏质量或转换失败时返回 false。不会重新访问设备。

`bool TryGetBool(string name, out bool value)` · [源码](../../InduLink.Core/ReadGroup.cs#L105)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `out bool` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.TryGetBool(name, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample115
{
    public static bool TryGetBool(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name,
        out bool value)
    {
        return target.TryGetBool(name, out value);
    }
}
```

</details>

### TryGetByName · 116

尝试按业务名称取得值；名称缺失、重名、坏质量或无法转换时返回 false。 原始质量、时间戳和错误信息仍可从 Values 查看。

`bool TryGetByName<T>(string tagName, out T value)` · [源码](../../InduLink.Core/InduLinkTags.cs#L205)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tagName` | `string` | 点表名称，区别于物理地址 |
| `value` | `out T` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.TryGetByName<T>(tagName, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample116
{
    public static bool TryGetByName<T>(
        InduLink.Runtime.InduLinkTagReadResult target,
        string tagName,
        out T value)
    {
        return target.TryGetByName<T>(tagName, out value);
    }
}
```

</details>

### TryGetByte · 117

尝试取得本轮结果，名称缺失、坏质量或转换失败时返回 false。不会重新访问设备。

`bool TryGetByte(string name, out byte value)` · [源码](../../InduLink.Core/ReadGroup.cs#L150)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `out byte` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.TryGetByte(name, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample117
{
    public static bool TryGetByte(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name,
        out byte value)
    {
        return target.TryGetByte(name, out value);
    }
}
```

</details>

### TryGetBytes · 118

尝试取得本轮结果，名称缺失、坏质量或转换失败时返回 false。不会重新访问设备。

`bool TryGetBytes(string name, out byte[] value)` · [源码](../../InduLink.Core/ReadGroup.cs#L160)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `out byte[]` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.TryGetBytes(name, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample118
{
    public static bool TryGetBytes(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name,
        out byte[] value)
    {
        return target.TryGetBytes(name, out value);
    }
}
```

</details>

### TryGetDouble · 119

尝试取得本轮结果，名称缺失、坏质量或转换失败时返回 false。不会重新访问设备。

`bool TryGetDouble(string name, out double value)` · [源码](../../InduLink.Core/ReadGroup.cs#L145)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `out double` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.TryGetDouble(name, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample119
{
    public static bool TryGetDouble(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name,
        out double value)
    {
        return target.TryGetDouble(name, out value);
    }
}
```

</details>

### TryGetFloat · 120

尝试取得本轮结果，名称缺失、坏质量或转换失败时返回 false。不会重新访问设备。

`bool TryGetFloat(string name, out float value)` · [源码](../../InduLink.Core/ReadGroup.cs#L140)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `out float` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.TryGetFloat(name, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample120
{
    public static bool TryGetFloat(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name,
        out float value)
    {
        return target.TryGetFloat(name, out value);
    }
}
```

</details>

### TryGetInt16 · 121

尝试取得本轮结果，名称缺失、坏质量或转换失败时返回 false。不会重新访问设备。

`bool TryGetInt16(string name, out short value)` · [源码](../../InduLink.Core/ReadGroup.cs#L110)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `out short` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.TryGetInt16(name, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample121
{
    public static bool TryGetInt16(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name,
        out short value)
    {
        return target.TryGetInt16(name, out value);
    }
}
```

</details>

### TryGetInt32 · 122

尝试取得本轮结果，名称缺失、坏质量或转换失败时返回 false。不会重新访问设备。

`bool TryGetInt32(string name, out int value)` · [源码](../../InduLink.Core/ReadGroup.cs#L120)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `out int` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.TryGetInt32(name, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample122
{
    public static bool TryGetInt32(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name,
        out int value)
    {
        return target.TryGetInt32(name, out value);
    }
}
```

</details>

### TryGetInt64 · 123

尝试取得本轮结果，名称缺失、坏质量或转换失败时返回 false。不会重新访问设备。

`bool TryGetInt64(string name, out long value)` · [源码](../../InduLink.Core/ReadGroup.cs#L130)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `out long` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.TryGetInt64(name, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample123
{
    public static bool TryGetInt64(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name,
        out long value)
    {
        return target.TryGetInt64(name, out value);
    }
}
```

</details>

### TryGetString · 124

尝试取得本轮结果，名称缺失、坏质量或转换失败时返回 false。不会重新访问设备。

`bool TryGetString(string name, out string value)` · [源码](../../InduLink.Core/ReadGroup.cs#L155)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `out string` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.TryGetString(name, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample124
{
    public static bool TryGetString(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name,
        out string value)
    {
        return target.TryGetString(name, out value);
    }
}
```

</details>

### TryGetUInt16 · 125

尝试取得本轮结果，名称缺失、坏质量或转换失败时返回 false。不会重新访问设备。

`bool TryGetUInt16(string name, out ushort value)` · [源码](../../InduLink.Core/ReadGroup.cs#L115)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `out ushort` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.TryGetUInt16(name, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample125
{
    public static bool TryGetUInt16(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name,
        out ushort value)
    {
        return target.TryGetUInt16(name, out value);
    }
}
```

</details>

### TryGetUInt32 · 126

尝试取得本轮结果，名称缺失、坏质量或转换失败时返回 false。不会重新访问设备。

`bool TryGetUInt32(string name, out uint value)` · [源码](../../InduLink.Core/ReadGroup.cs#L125)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `out uint` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.TryGetUInt32(name, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample126
{
    public static bool TryGetUInt32(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name,
        out uint value)
    {
        return target.TryGetUInt32(name, out value);
    }
}
```

</details>

### TryGetUInt64 · 127

尝试取得本轮结果，名称缺失、坏质量或转换失败时返回 false。不会重新访问设备。

`bool TryGetUInt64(string name, out ulong value)` · [源码](../../InduLink.Core/ReadGroup.cs#L135)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `out ulong` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　先区分找不到、质量异常和数值本身为零。

**直接调用**　`var result = target.TryGetUInt64(name, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagReadResultExample127
{
    public static bool TryGetUInt64(
        InduLink.Runtime.InduLinkTagReadResult target,
        string name,
        out ulong value)
    {
        return target.TryGetUInt64(name, out value);
    }
}
```

</details>

## InduLinkWrite

命名空间 `InduLink.Runtime`。

### InduLinkWrite 构造函数 · 128

创建单个写入项。

`InduLinkWrite(InduLinkTag tag, object value)` · [源码](../../InduLink.Core/InduLinkTags.cs#L66)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tag` | `InduLink.Runtime.InduLinkTag` | 包含地址、类型及长度的点位 |
| `value` | `object` | 与声明类型匹配的值 |

**返回**　返回新建的 `InduLink.Runtime.InduLinkWrite` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new InduLinkWrite(tag, value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWriteExample128
{
    public static InduLink.Runtime.InduLinkWrite CreateInduLinkWrite(
        InduLink.Runtime.InduLinkTag tag,
        object value)
    {
        return new InduLink.Runtime.InduLinkWrite(tag, value);
    }
}
```

</details>

## PollingScheduler

命名空间 `InduLink.Runtime.Polling`。

### PollingScheduler 构造函数 · 129

创建 PollingScheduler 实例，按下表提供初始化数据。

`PollingScheduler(IInduLinkLogger logger = null)` · [源码](../../InduLink.Core/Polling/PollingScheduler.cs#L34)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回新建的 `InduLink.Runtime.Polling.PollingScheduler` 实例。

**直接调用**　`var result = new PollingScheduler(logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class PollingSchedulerExample129
{
    public static InduLink.Runtime.Polling.PollingScheduler CreatePollingScheduler(
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return new InduLink.Runtime.Polling.PollingScheduler(logger);
    }
}
```

</details>

### PollingScheduler 构造函数 · 129a

`PollingScheduler(IInduLinkLogger logger, TimeProvider timeProvider)` · [源码](../../InduLink.Core/Polling/PollingScheduler.cs#L38)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 日志对象，可传 null |
| `timeProvider` | `System.TimeProvider` | 用单调时间计算间隔，用 UTC 标记事件。默认时钟可传入 TimeProvider.System |

**返回**　返回新建的 `InduLink.Runtime.Polling.PollingScheduler` 实例。

**直接调用**　`var result = new PollingScheduler(logger, timeProvider);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class PollingSchedulerExample129a
{
    public static InduLink.Runtime.Polling.PollingScheduler CreatePollingScheduler(
        InduLink.Diagnostics.IInduLinkLogger logger,
        System.TimeProvider timeProvider)
    {
        return new InduLink.Runtime.Polling.PollingScheduler(logger, timeProvider);
    }
}
```

</details>

### Dispose · 130

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Core/Polling/PollingScheduler.cs#L134)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class PollingSchedulerExample130
{
    public static void DisposeTarget(
        InduLink.Runtime.Polling.PollingScheduler target)
    {
        target.Dispose();
    }
}
```

</details>

### DisposeAsync · 131

异步释放资源，退出前等待完成。

`ValueTask DisposeAsync()` · [源码](../../InduLink.Core/Polling/PollingScheduler.cs#L139)

无需传入参数。

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisposeAsync();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class PollingSchedulerExample131
{
    public static System.Threading.Tasks.ValueTask DisposeAsync(
        InduLink.Runtime.Polling.PollingScheduler target)
    {
        return target.DisposeAsync();
    }
}
```

</details>

### SubscribeAsync · 132

注册订阅并保存订阅标识，后续由回调接收数据。

`Task<string> SubscribeAsync(IInduLinkClient client, SubscriptionRequest request, EventHandler<SubscriptionEvent> handler, CancellationToken cancellationToken)` · [源码](../../InduLink.Core/Polling/PollingScheduler.cs#L39)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `request` | `InduLink.Abstractions.SubscriptionRequest` | 包含目标和操作参数的请求 |
| `handler` | `System.EventHandler<InduLink.Abstractions.SubscriptionEvent>` | 接收事件的回调，避免阻塞工作线程 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `string`。

**注意**　保存订阅标识或流实例，在停止时取消订阅并释放。回调不要直接写界面。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`、`NotSupportedException`、`ArgumentOutOfRangeException`、`InvalidOperationException`。

**直接调用**　`var result = await target.SubscribeAsync(client, request, handler, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class PollingSchedulerExample132
{
    public static System.Threading.Tasks.Task<string> SubscribeAsync(
        InduLink.Runtime.Polling.PollingScheduler target,
        InduLink.Abstractions.IInduLinkClient client,
        InduLink.Abstractions.SubscriptionRequest request,
        System.EventHandler<InduLink.Abstractions.SubscriptionEvent> handler,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SubscribeAsync(client, request, handler, cancellationToken);
    }
}
```

</details>

### UnsubscribeAsync · 133

按注册时保存的标识撤销订阅。

`Task UnsubscribeAsync(string subscriptionId, CancellationToken cancellationToken)` · [源码](../../InduLink.Core/Polling/PollingScheduler.cs#L111)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `subscriptionId` | `string` | 注册时返回的订阅标识 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`await target.UnsubscribeAsync(subscriptionId, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class PollingSchedulerExample133
{
    public static System.Threading.Tasks.Task UnsubscribeAsync(
        InduLink.Runtime.Polling.PollingScheduler target,
        string subscriptionId,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.UnsubscribeAsync(subscriptionId, cancellationToken);
    }
}
```

</details>

## ProtocolAddressComparer

命名空间 `InduLink.Runtime`。

### ForProtocol · 134

根据协议选择匹配规则。

`static StringComparer ForProtocol(ProtocolKind kind)` · [源码](../../InduLink.Core/ProtocolAddressComparer.cs#L9)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `kind` | `InduLink.Abstractions.ProtocolKind` | 协议类型 |

**返回**　返回 `System.StringComparer`。

**直接调用**　`var result = ProtocolAddressComparer.ForProtocol(kind);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ProtocolAddressComparerExample134
{
    public static System.StringComparer ForProtocol(
        InduLink.Abstractions.ProtocolKind kind)
    {
        return InduLink.Runtime.ProtocolAddressComparer.ForProtocol(kind);
    }
}
```

</details>

### ForProtocol · 135

根据协议选择匹配规则。

`static StringComparer ForProtocol(string protocol)` · [源码](../../InduLink.Core/ProtocolAddressComparer.cs#L17)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `protocol` | `string` | 协议标识 |

**返回**　返回 `System.StringComparer`。

**直接调用**　`var result = ProtocolAddressComparer.ForProtocol(protocol);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ProtocolAddressComparerExample135
{
    public static System.StringComparer ForProtocol(
        string protocol)
    {
        return InduLink.Runtime.ProtocolAddressComparer.ForProtocol(protocol);
    }
}
```

</details>

## ReadGroup

命名空间 `InduLink.Runtime`。

### Add · 136

添加已有的命名点定义。点名必须非空且在当前组内唯一。

`void Add(InduLinkTag tag)` · [源码](../../InduLink.Core/ReadGroup.cs#L32)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tag` | `InduLink.Runtime.InduLinkTag` | 包含地址、类型及长度的点位 |

**返回**　同步执行，无返回值。

**注意**　名称忽略大小写，重复名称会失败。不要在刷新循环中重复添加。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`target.Add(tag);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample136
{
    public static void Add(
        InduLink.Runtime.ReadGroup target,
        InduLink.Runtime.InduLinkTag tag)
    {
        target.Add(tag);
    }
}
```

</details>

### AddBool · 137

向命名读取组加入 Bool 点。仅配置本地点表，下一次 ReadAsync 才访问设备。

`void AddBool(string name, string address)` · [源码](../../InduLink.Core/ReadGroup.cs#L44)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 读取组内唯一的业务点名，忽略大小写 |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　同步执行，无返回值。

**注意**　名称忽略大小写，重复名称会失败。不要在刷新循环中重复添加。

**直接调用**　`target.AddBool(name, address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample137
{
    public static void AddBool(
        InduLink.Runtime.ReadGroup target,
        string name,
        string address)
    {
        target.AddBool(name, address);
    }
}
```

</details>

### AddByte · 138

向命名读取组加入 Byte 点。仅配置本地点表，下一次 ReadAsync 才访问设备。

`void AddByte(string name, string address)` · [源码](../../InduLink.Core/ReadGroup.cs#L71)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 读取组内唯一的业务点名，忽略大小写 |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　同步执行，无返回值。

**注意**　名称忽略大小写，重复名称会失败。不要在刷新循环中重复添加。

**直接调用**　`target.AddByte(name, address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample138
{
    public static void AddByte(
        InduLink.Runtime.ReadGroup target,
        string name,
        string address)
    {
        target.AddByte(name, address);
    }
}
```

</details>

### AddBytes · 139

向命名读取组加入 Bytes 点。仅配置本地点表，下一次 ReadAsync 才访问设备。

`void AddBytes(string name, string address, ushort length)` · [源码](../../InduLink.Core/ReadGroup.cs#L77)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 读取组内唯一的业务点名，忽略大小写 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `length` | `ushort` | 要读取的原始字节数 |

**返回**　同步执行，无返回值。

**注意**　名称忽略大小写，重复名称会失败。不要在刷新循环中重复添加。

**直接调用**　`target.AddBytes(name, address, length);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample139
{
    public static void AddBytes(
        InduLink.Runtime.ReadGroup target,
        string name,
        string address,
        ushort length)
    {
        target.AddBytes(name, address, length);
    }
}
```

</details>

### AddDouble · 140

向命名读取组加入 Double 点。仅配置本地点表，下一次 ReadAsync 才访问设备。

`void AddDouble(string name, string address)` · [源码](../../InduLink.Core/ReadGroup.cs#L68)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 读取组内唯一的业务点名，忽略大小写 |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　同步执行，无返回值。

**注意**　名称忽略大小写，重复名称会失败。不要在刷新循环中重复添加。

**直接调用**　`target.AddDouble(name, address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample140
{
    public static void AddDouble(
        InduLink.Runtime.ReadGroup target,
        string name,
        string address)
    {
        target.AddDouble(name, address);
    }
}
```

</details>

### AddFloat · 141

向命名读取组加入 Float 点。仅配置本地点表，下一次 ReadAsync 才访问设备。

`void AddFloat(string name, string address)` · [源码](../../InduLink.Core/ReadGroup.cs#L65)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 读取组内唯一的业务点名，忽略大小写 |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　同步执行，无返回值。

**注意**　名称忽略大小写，重复名称会失败。不要在刷新循环中重复添加。

**直接调用**　`target.AddFloat(name, address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample141
{
    public static void AddFloat(
        InduLink.Runtime.ReadGroup target,
        string name,
        string address)
    {
        target.AddFloat(name, address);
    }
}
```

</details>

### AddInt16 · 142

向命名读取组加入 Int16 点。仅配置本地点表，下一次 ReadAsync 才访问设备。

`void AddInt16(string name, string address)` · [源码](../../InduLink.Core/ReadGroup.cs#L47)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 读取组内唯一的业务点名，忽略大小写 |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　同步执行，无返回值。

**注意**　名称忽略大小写，重复名称会失败。不要在刷新循环中重复添加。

**直接调用**　`target.AddInt16(name, address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample142
{
    public static void AddInt16(
        InduLink.Runtime.ReadGroup target,
        string name,
        string address)
    {
        target.AddInt16(name, address);
    }
}
```

</details>

### AddInt32 · 143

向命名读取组加入 Int32 点。仅配置本地点表，下一次 ReadAsync 才访问设备。

`void AddInt32(string name, string address)` · [源码](../../InduLink.Core/ReadGroup.cs#L53)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 读取组内唯一的业务点名，忽略大小写 |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　同步执行，无返回值。

**注意**　名称忽略大小写，重复名称会失败。不要在刷新循环中重复添加。

**直接调用**　`target.AddInt32(name, address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample143
{
    public static void AddInt32(
        InduLink.Runtime.ReadGroup target,
        string name,
        string address)
    {
        target.AddInt32(name, address);
    }
}
```

</details>

### AddInt64 · 144

向命名读取组加入 Int64 点。仅配置本地点表，下一次 ReadAsync 才访问设备。

`void AddInt64(string name, string address)` · [源码](../../InduLink.Core/ReadGroup.cs#L59)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 读取组内唯一的业务点名，忽略大小写 |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　同步执行，无返回值。

**注意**　名称忽略大小写，重复名称会失败。不要在刷新循环中重复添加。

**直接调用**　`target.AddInt64(name, address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample144
{
    public static void AddInt64(
        InduLink.Runtime.ReadGroup target,
        string name,
        string address)
    {
        target.AddInt64(name, address);
    }
}
```

</details>

### AddS7String · 145

向命名读取组加入 S7String 点。仅配置本地点表，下一次 ReadAsync 才访问设备。

`void AddS7String(string name, string address, ushort capacity)` · [源码](../../InduLink.Core/ReadGroup.cs#L81)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 读取组内唯一的业务点名，忽略大小写 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `capacity` | `ushort` | STRING 声明容量，不加头部两个字节 |

**返回**　同步执行，无返回值。

**注意**　容量示例 `target.AddS7String("批号", "DB1.DBB20", 20);`。读取后按名称使用 GetString 或 TryGetString。

**直接调用**　`target.AddS7String(name, address, capacity);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample145
{
    public static void AddS7String(
        InduLink.Runtime.ReadGroup target,
        string name,
        string address,
        ushort capacity)
    {
        target.AddS7String(name, address, capacity);
    }
}
```

</details>

### AddString · 146

向命名读取组加入 String 点。仅配置本地点表，下一次 ReadAsync 才访问设备。

`void AddString(string name, string address, ushort length)` · [源码](../../InduLink.Core/ReadGroup.cs#L74)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 读取组内唯一的业务点名，忽略大小写 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `length` | `ushort` | 固定文本长度，按协议确认编码和长度单位 |

**返回**　同步执行，无返回值。

**注意**　名称忽略大小写，重复名称会失败。不要在刷新循环中重复添加。

**直接调用**　`target.AddString(name, address, length);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample146
{
    public static void AddString(
        InduLink.Runtime.ReadGroup target,
        string name,
        string address,
        ushort length)
    {
        target.AddString(name, address, length);
    }
}
```

</details>

### AddUInt16 · 147

向命名读取组加入 UInt16 点。仅配置本地点表，下一次 ReadAsync 才访问设备。

`void AddUInt16(string name, string address)` · [源码](../../InduLink.Core/ReadGroup.cs#L50)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 读取组内唯一的业务点名，忽略大小写 |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　同步执行，无返回值。

**注意**　名称忽略大小写，重复名称会失败。不要在刷新循环中重复添加。

**直接调用**　`target.AddUInt16(name, address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample147
{
    public static void AddUInt16(
        InduLink.Runtime.ReadGroup target,
        string name,
        string address)
    {
        target.AddUInt16(name, address);
    }
}
```

</details>

### AddUInt32 · 148

向命名读取组加入 UInt32 点。仅配置本地点表，下一次 ReadAsync 才访问设备。

`void AddUInt32(string name, string address)` · [源码](../../InduLink.Core/ReadGroup.cs#L56)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 读取组内唯一的业务点名，忽略大小写 |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　同步执行，无返回值。

**注意**　名称忽略大小写，重复名称会失败。不要在刷新循环中重复添加。

**直接调用**　`target.AddUInt32(name, address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample148
{
    public static void AddUInt32(
        InduLink.Runtime.ReadGroup target,
        string name,
        string address)
    {
        target.AddUInt32(name, address);
    }
}
```

</details>

### AddUInt64 · 149

向命名读取组加入 UInt64 点。仅配置本地点表，下一次 ReadAsync 才访问设备。

`void AddUInt64(string name, string address)` · [源码](../../InduLink.Core/ReadGroup.cs#L62)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 读取组内唯一的业务点名，忽略大小写 |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　同步执行，无返回值。

**注意**　名称忽略大小写，重复名称会失败。不要在刷新循环中重复添加。

**直接调用**　`target.AddUInt64(name, address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample149
{
    public static void AddUInt64(
        InduLink.Runtime.ReadGroup target,
        string name,
        string address)
    {
        target.AddUInt64(name, address);
    }
}
```

</details>

### ReadAsync · 150

按当前点表快照发起一次批量读取，使用返回对象按名称取值。

`Task<InduLinkTagReadResult> ReadAsync(CancellationToken token = default)` · [源码](../../InduLink.Core/ReadGroup.cs#L84)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　等待后得到 `InduLink.Runtime.InduLinkTagReadResult`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

声明或方法体中可见的异常包括 `InvalidOperationException`。

**直接调用**　`var result = await target.ReadAsync(token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadGroupExample150
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.InduLinkTagReadResult> ReadAsync(
        InduLink.Runtime.ReadGroup target,
        System.Threading.CancellationToken token)
    {
        return target.ReadAsync(token);
    }
}
```

</details>

## Tag

命名空间 `InduLink.Runtime`。

### Bool · 151

创建布尔点位。

`static InduLinkTag<bool> Bool(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L274)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<bool>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.Bool(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample151
{
    public static InduLink.Runtime.InduLinkTag<bool> Bool(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.Bool(address, name);
    }
}
```

</details>

### Byte · 152

创建字节点位。

`static InduLinkTag<byte> Byte(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L334)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<byte>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.Byte(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample152
{
    public static InduLink.Runtime.InduLinkTag<byte> Byte(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.Byte(address, name);
    }
}
```

</details>

### Bytes · 153

创建指定长度的字节数组点位。

`static InduLinkTag<byte[]> Bytes(string address, ushort length, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L394)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `length` | `ushort` | 按协议和类型指定长度，注意字节与元素的区别 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<byte[]>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.Bytes(address, length, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample153
{
    public static InduLink.Runtime.InduLinkTag<byte[]> Bytes(
        string address,
        ushort length,
        string name)
    {
        return InduLink.Runtime.Tag.Bytes(address, length, name);
    }
}
```

</details>

### Char · 154

创建字符点位。

`static InduLinkTag<char> Char(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L340)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<char>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.Char(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample154
{
    public static InduLink.Runtime.InduLinkTag<char> Char(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.Char(address, name);
    }
}
```

</details>

### Date · 155

创建 TwinCAT DATE 点位。

`static InduLinkTag<DateTimeOffset> Date(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L364)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<System.DateTimeOffset>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.Date(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample155
{
    public static InduLink.Runtime.InduLinkTag<System.DateTimeOffset> Date(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.Date(address, name);
    }
}
```

</details>

### DateTime · 156

创建 TwinCAT DT/DATE_AND_TIME 点位。

`static InduLinkTag<DateTimeOffset> DateTime(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L370)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<System.DateTimeOffset>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.DateTime(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample156
{
    public static InduLink.Runtime.InduLinkTag<System.DateTimeOffset> DateTime(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.DateTime(address, name);
    }
}
```

</details>

### Double · 157

创建双精度浮点点位。

`static InduLinkTag<double> Double(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L328)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<double>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.Double(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample157
{
    public static InduLink.Runtime.InduLinkTag<double> Double(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.Double(address, name);
    }
}
```

</details>

### Float · 158

创建单精度浮点点位。

`static InduLinkTag<float> Float(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L322)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<float>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.Float(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample158
{
    public static InduLink.Runtime.InduLinkTag<float> Float(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.Float(address, name);
    }
}
```

</details>

### Int16 · 159

创建 16 位有符号整数点位。

`static InduLinkTag<short> Int16(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L286)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<short>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.Int16(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample159
{
    public static InduLink.Runtime.InduLinkTag<short> Int16(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.Int16(address, name);
    }
}
```

</details>

### Int32 · 160

创建 32 位有符号整数点位。

`static InduLinkTag<int> Int32(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L298)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<int>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.Int32(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample160
{
    public static InduLink.Runtime.InduLinkTag<int> Int32(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.Int32(address, name);
    }
}
```

</details>

### Int64 · 161

创建 64 位有符号整数点位。

`static InduLinkTag<long> Int64(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L310)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<long>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.Int64(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample161
{
    public static InduLink.Runtime.InduLinkTag<long> Int64(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.Int64(address, name);
    }
}
```

</details>

### LTime · 162

创建 TwinCAT LTIME 点位。

`static InduLinkTag<TimeSpan> LTime(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L382)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<System.TimeSpan>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.LTime(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample162
{
    public static InduLink.Runtime.InduLinkTag<System.TimeSpan> LTime(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.LTime(address, name);
    }
}
```

</details>

### S7String · 163

创建指定最大长度的西门子 S7 原生 STRING[n] 点位。

`static InduLinkTag<string> S7String(string address, ushort reservedLength, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L388)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `reservedLength` | `ushort` | PLC 声明的字符串容量，不包含两个头字节 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<string>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.S7String(address, reservedLength, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample163
{
    public static InduLink.Runtime.InduLinkTag<string> S7String(
        string address,
        ushort reservedLength,
        string name)
    {
        return InduLink.Runtime.Tag.S7String(address, reservedLength, name);
    }
}
```

</details>

### SByte · 164

创建 8 位有符号整数点位。

`static InduLinkTag<sbyte> SByte(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L280)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<sbyte>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.SByte(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample164
{
    public static InduLink.Runtime.InduLinkTag<sbyte> SByte(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.SByte(address, name);
    }
}
```

</details>

### String · 165

创建指定长度的字符串点位。

`static InduLinkTag<string> String(string address, ushort length, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L346)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `length` | `ushort` | 按协议和类型指定长度，注意字节与元素的区别 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<string>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.String(address, length, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample165
{
    public static InduLink.Runtime.InduLinkTag<string> String(
        string address,
        ushort length,
        string name)
    {
        return InduLink.Runtime.Tag.String(address, length, name);
    }
}
```

</details>

### Time · 166

创建 TwinCAT TIME 点位。

`static InduLinkTag<TimeSpan> Time(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L358)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<System.TimeSpan>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.Time(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample166
{
    public static InduLink.Runtime.InduLinkTag<System.TimeSpan> Time(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.Time(address, name);
    }
}
```

</details>

### TimeOfDay · 167

创建 TwinCAT TOD/TIME_OF_DAY 点位。

`static InduLinkTag<TimeSpan> TimeOfDay(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L376)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<System.TimeSpan>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.TimeOfDay(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample167
{
    public static InduLink.Runtime.InduLinkTag<System.TimeSpan> TimeOfDay(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.TimeOfDay(address, name);
    }
}
```

</details>

### UInt16 · 168

创建 16 位无符号整数点位。

`static InduLinkTag<ushort> UInt16(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L292)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<ushort>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.UInt16(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample168
{
    public static InduLink.Runtime.InduLinkTag<ushort> UInt16(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.UInt16(address, name);
    }
}
```

</details>

### UInt32 · 169

创建 32 位无符号整数点位。

`static InduLinkTag<uint> UInt32(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L304)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<uint>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.UInt32(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample169
{
    public static InduLink.Runtime.InduLinkTag<uint> UInt32(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.UInt32(address, name);
    }
}
```

</details>

### UInt64 · 170

创建 64 位无符号整数点位。

`static InduLinkTag<ulong> UInt64(string address, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L316)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<ulong>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.UInt64(address, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample170
{
    public static InduLink.Runtime.InduLinkTag<ulong> UInt64(
        string address,
        string name)
    {
        return InduLink.Runtime.Tag.UInt64(address, name);
    }
}
```

</details>

### WString · 171

创建指定长度的 TwinCAT WSTRING 点位。

`static InduLinkTag<string> WString(string address, ushort length, string name = null)` · [源码](../../InduLink.Core/InduLinkTags.cs#L352)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `length` | `ushort` | 按协议和类型指定长度，注意字节与元素的区别 |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag<string>`。

**注意**　点位描述不访问设备。协议支持范围以对应客户端为准。

**直接调用**　`var result = Tag.WString(address, length, name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagExample171
{
    public static InduLink.Runtime.InduLinkTag<string> WString(
        string address,
        ushort length,
        string name)
    {
        return InduLink.Runtime.Tag.WString(address, length, name);
    }
}
```

</details>

## WriteOutcome

命名空间 `InduLink.Runtime`。

### WriteOutcome 构造函数 · 172

创建 WriteOutcome 实例，按下表提供初始化数据。

`WriteOutcome(WriteRequest Request, WriteStatus Status, Exception Error = null)` · [源码](../../InduLink.Core/WriteSequence.cs#L20)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `Request` | `InduLink.Abstractions.WriteRequest` | 关联写入请求 |
| `Status` | `InduLink.Runtime.WriteStatus` | 本次写入状态 |
| `Error` | `System.Exception` | 失败时保留原始异常 |

**返回**　返回新建的 `InduLink.Runtime.WriteOutcome` 实例。

**直接调用**　`var result = new WriteOutcome(Request, Status, Error);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class WriteOutcomeExample172
{
    public static InduLink.Runtime.WriteOutcome CreateWriteOutcome(
        InduLink.Abstractions.WriteRequest Request,
        InduLink.Runtime.WriteStatus Status,
        System.Exception Error)
    {
        return new InduLink.Runtime.WriteOutcome(Request, Status, Error);
    }
}
```

</details>

## WriteSequence

命名空间 `InduLink.Runtime`。

### WriteWithResultsAsync · 173

逐项确认，首个异常后停止。每项独立获得设备锁，不保证整组原子性。

`static Task<IReadOnlyList<WriteOutcome>> WriteWithResultsAsync(this IInduLinkClient client, IEnumerable<WriteRequest> requests, CancellationToken token = default)` · [源码](../../InduLink.Core/WriteSequence.cs#L25)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `requests` | `System.Collections.Generic.IEnumerable<InduLink.Abstractions.WriteRequest>` | 本批请求，保留业务顺序 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Runtime.WriteOutcome>`。

**注意**　按顺序检查 Status。Unknown 先核对设备，后续 NotExecuted 的请求未尝试。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`var result = await client.WriteWithResultsAsync(requests, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class WriteSequenceExample173
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Runtime.WriteOutcome>> WriteWithResultsAsync(
        InduLink.Abstractions.IInduLinkClient client,
        System.Collections.Generic.IEnumerable<InduLink.Abstractions.WriteRequest> requests,
        System.Threading.CancellationToken token)
    {
        return InduLink.Runtime.WriteSequence.WriteWithResultsAsync(client, requests, token);
    }
}
```

</details>

## DeviceStatusExtensions

命名空间 `InduLink.Diagnostics`。

### GetDeviceStatus · 174

捕获本机状态。健康状态和计数来自连续读取，不是同一事务。

`static DeviceStatus GetDeviceStatus(this IInduLinkClient client)` · [源码](../../InduLink.Core/DeviceStatus.cs#L10)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |

**返回**　返回 `InduLink.Diagnostics.DeviceStatus`。

**直接调用**　`var result = client.GetDeviceStatus();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class DeviceStatusExtensionsExample174
{
    public static InduLink.Diagnostics.DeviceStatus GetDeviceStatus(
        InduLink.Abstractions.IInduLinkClient client)
    {
        return InduLink.Diagnostics.DeviceStatusExtensions.GetDeviceStatus(client);
    }
}
```

</details>

## VariableMonitor

命名空间 `InduLink.Runtime`。

### DisposeAsync · 175

取消订阅，设备由调用方管理。

`ValueTask DisposeAsync()` · [源码](../../InduLink.Core/VariableMonitor.cs#L138)

类型约束 `where T : struct`。

无需传入参数。

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisposeAsync();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class VariableMonitorExample175
{
    public static System.Threading.Tasks.ValueTask DisposeAsync<T>(
        InduLink.Runtime.VariableMonitor<T> target)
        where T : struct
    {
        return target.DisposeAsync();
    }
}
```

</details>

### StopAsync · 176

停止本订阅。并发调用等待同一次取消操作。

`Task StopAsync()` · [源码](../../InduLink.Core/VariableMonitor.cs#L128)

类型约束 `where T : struct`。

无需传入参数。

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class VariableMonitorExample176
{
    public static System.Threading.Tasks.Task StopAsync<T>(
        InduLink.Runtime.VariableMonitor<T> target)
        where T : struct
    {
        return target.StopAsync();
    }
}
```

</details>

## VariableMonitorExtensions

命名空间 `InduLink.Runtime`。

### MonitorBoolAsync · 177

监控 Bool 地址。interval_ms 为正整数毫秒，token 仅控制启动。

`static Task<VariableMonitor<bool>> MonitorBoolAsync(this IInduLinkClient client, string address, int interval_ms, CancellationToken token = default)` · [源码](../../InduLink.Core/VariableMonitor.cs#L145)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `interval_ms` | `int` | 正整数毫秒。轮询超过三个周期未更新时缓存失效，原生订阅使用其自身规则 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　等待后得到 `InduLink.Runtime.VariableMonitor<bool>`。

**直接调用**　`var result = await client.MonitorBoolAsync(address, interval_ms, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class VariableMonitorExtensionsExample177
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.VariableMonitor<bool>> MonitorBoolAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        int interval_ms,
        System.Threading.CancellationToken token)
    {
        return InduLink.Runtime.VariableMonitorExtensions.MonitorBoolAsync(client, address, interval_ms, token);
    }
}
```

</details>

### MonitorDoubleAsync · 178

监控 Double 地址。interval_ms 为正整数毫秒，token 仅控制启动。

`static Task<VariableMonitor<double>> MonitorDoubleAsync(this IInduLinkClient client, string address, int interval_ms, CancellationToken token = default)` · [源码](../../InduLink.Core/VariableMonitor.cs#L155)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `interval_ms` | `int` | 正整数毫秒。轮询超过三个周期未更新时缓存失效，原生订阅使用其自身规则 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　等待后得到 `InduLink.Runtime.VariableMonitor<double>`。

**直接调用**　`var result = await client.MonitorDoubleAsync(address, interval_ms, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class VariableMonitorExtensionsExample178
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.VariableMonitor<double>> MonitorDoubleAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        int interval_ms,
        System.Threading.CancellationToken token)
    {
        return InduLink.Runtime.VariableMonitorExtensions.MonitorDoubleAsync(client, address, interval_ms, token);
    }
}
```

</details>

### MonitorFloatAsync · 179

监控 Float 地址。interval_ms 为正整数毫秒，token 仅控制启动。

`static Task<VariableMonitor<float>> MonitorFloatAsync(this IInduLinkClient client, string address, int interval_ms, CancellationToken token = default)` · [源码](../../InduLink.Core/VariableMonitor.cs#L150)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `interval_ms` | `int` | 正整数毫秒。轮询超过三个周期未更新时缓存失效，原生订阅使用其自身规则 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　等待后得到 `InduLink.Runtime.VariableMonitor<float>`。

**直接调用**　`var result = await client.MonitorFloatAsync(address, interval_ms, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class VariableMonitorExtensionsExample179
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.VariableMonitor<float>> MonitorFloatAsync(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        int interval_ms,
        System.Threading.CancellationToken token)
    {
        return InduLink.Runtime.VariableMonitorExtensions.MonitorFloatAsync(client, address, interval_ms, token);
    }
}
```

</details>

### MonitorInt16Async · 180

监控 Int16 地址。interval_ms 为正整数毫秒，token 仅控制启动。

`static Task<VariableMonitor<short>> MonitorInt16Async(this IInduLinkClient client, string address, int interval_ms, CancellationToken token = default)` · [源码](../../InduLink.Core/VariableMonitor.cs#L165)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `interval_ms` | `int` | 正整数毫秒。轮询超过三个周期未更新时缓存失效，原生订阅使用其自身规则 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　等待后得到 `InduLink.Runtime.VariableMonitor<short>`。

**直接调用**　`var result = await client.MonitorInt16Async(address, interval_ms, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class VariableMonitorExtensionsExample180
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.VariableMonitor<short>> MonitorInt16Async(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        int interval_ms,
        System.Threading.CancellationToken token)
    {
        return InduLink.Runtime.VariableMonitorExtensions.MonitorInt16Async(client, address, interval_ms, token);
    }
}
```

</details>

### MonitorInt32Async · 181

监控 Int32 地址。interval_ms 为正整数毫秒，token 仅控制启动。

`static Task<VariableMonitor<int>> MonitorInt32Async(this IInduLinkClient client, string address, int interval_ms, CancellationToken token = default)` · [源码](../../InduLink.Core/VariableMonitor.cs#L160)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `interval_ms` | `int` | 正整数毫秒。轮询超过三个周期未更新时缓存失效，原生订阅使用其自身规则 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　等待后得到 `InduLink.Runtime.VariableMonitor<int>`。

**直接调用**　`var result = await client.MonitorInt32Async(address, interval_ms, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class VariableMonitorExtensionsExample181
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.VariableMonitor<int>> MonitorInt32Async(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        int interval_ms,
        System.Threading.CancellationToken token)
    {
        return InduLink.Runtime.VariableMonitorExtensions.MonitorInt32Async(client, address, interval_ms, token);
    }
}
```

</details>

### MonitorUInt16Async · 182

监控 UInt16 地址。interval_ms 为正整数毫秒，token 仅控制启动。

`static Task<VariableMonitor<ushort>> MonitorUInt16Async(this IInduLinkClient client, string address, int interval_ms, CancellationToken token = default)` · [源码](../../InduLink.Core/VariableMonitor.cs#L170)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `interval_ms` | `int` | 正整数毫秒。轮询超过三个周期未更新时缓存失效，原生订阅使用其自身规则 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　等待后得到 `InduLink.Runtime.VariableMonitor<ushort>`。

**直接调用**　`var result = await client.MonitorUInt16Async(address, interval_ms, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class VariableMonitorExtensionsExample182
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.VariableMonitor<ushort>> MonitorUInt16Async(
        InduLink.Abstractions.IInduLinkClient client,
        string address,
        int interval_ms,
        System.Threading.CancellationToken token)
    {
        return InduLink.Runtime.VariableMonitorExtensions.MonitorUInt16Async(client, address, interval_ms, token);
    }
}
```

</details>
