# InduLink.Protocols.Ads 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../protocols.md#ads-控制台实战) · [异常处理](troubleshooting.md)

引用 `InduLink.Protocols.Ads`。下面按声明类型列出 20 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [AdsAddress](#adsaddress) · 1 项
- [AdsAddressParser](#adsaddressparser) · 2 项
- [AdsBatchWriteError](#adsbatchwriteerror) · 2 项
- [AdsBatchWriteException](#adsbatchwriteexception) · 1 项
- [AdsClient](#adsclient) · 12 项
- [AdsDeviceStateSnapshot](#adsdevicestatesnapshot) · 1 项
- [AdsValueNotificationEventArgs](#adsvaluenotificationeventargs) · 1 项

## AdsAddress

命名空间 `InduLink.Protocols.Ads`。

### ToString · 1

返回当前对象的文本表示。

`string ToString()` · [源码](../../InduLink.Protocols.Ads/Ads/AdsModels.cs#L68)

无需传入参数。

**返回**　返回 `string`。

**直接调用**　`var result = target.ToString();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsAddressExample1
{
    public static string GetText(
        InduLink.Protocols.Ads.AdsAddress target)
    {
        return target.ToString();
    }
}
```

</details>

## AdsAddressParser

命名空间 `InduLink.Protocols.Ads`。

### Parse · 2

将地址或配置文本解析成内部对象。

`object Parse(string address)` · [源码](../../InduLink.Protocols.Ads/Ads/AdsModels.cs#L74)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回 `object`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

**直接调用**　`var result = target.Parse(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsAddressParserExample2
{
    public static object Parse(
        InduLink.Protocols.Ads.AdsAddressParser target,
        string address)
    {
        return target.Parse(address);
    }
}
```

</details>

### ParseTyped · 3

按当前协议解析地址并返回强类型地址对象，不访问设备。

`AdsAddress ParseTyped(string address)` · [源码](../../InduLink.Protocols.Ads/Ads/AdsModels.cs#L78)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回 `InduLink.Protocols.Ads.AdsAddress`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `Exceptions.InduLinkAddressParseException`。

**直接调用**　`var result = target.ParseTyped(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsAddressParserExample3
{
    public static InduLink.Protocols.Ads.AdsAddress ParseTyped(
        InduLink.Protocols.Ads.AdsAddressParser target,
        string address)
    {
        return target.ParseTyped(address);
    }
}
```

</details>

## AdsBatchWriteError

命名空间 `InduLink.Protocols.Ads`。

### AdsBatchWriteError 构造函数 · 4

创建 AdsBatchWriteError 实例，按下表提供初始化数据。

`AdsBatchWriteError(string address, AdsErrorCode errorCode, string message)` · [源码](../../InduLink.Protocols.Ads/Ads/AdsModels.cs#L121)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `errorCode` | `TwinCAT.Ads.AdsErrorCode` | 驱动或协议返回的错误码 |
| `message` | `string` | 诊断内容，先脱敏 |

**返回**　返回新建的 `InduLink.Protocols.Ads.AdsBatchWriteError` 实例。

**直接调用**　`var result = new AdsBatchWriteError(address, errorCode, message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsBatchWriteErrorExample4
{
    public static InduLink.Protocols.Ads.AdsBatchWriteError CreateAdsBatchWriteError(
        string address,
        TwinCAT.Ads.AdsErrorCode errorCode,
        string message)
    {
        return new InduLink.Protocols.Ads.AdsBatchWriteError(address, errorCode, message);
    }
}
```

</details>

### ToString · 5

返回当前对象的文本表示。

`string ToString()` · [源码](../../InduLink.Protocols.Ads/Ads/AdsModels.cs#L132)

无需传入参数。

**返回**　返回 `string`。

**直接调用**　`var result = target.ToString();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsBatchWriteErrorExample5
{
    public static string GetText(
        InduLink.Protocols.Ads.AdsBatchWriteError target)
    {
        return target.ToString();
    }
}
```

</details>

## AdsBatchWriteException

命名空间 `InduLink.Protocols.Ads`。

### AdsBatchWriteException 构造函数 · 6

创建 AdsBatchWriteException 以保留失败原因，供上层区分故障类型。

`AdsBatchWriteException(IReadOnlyList<AdsBatchWriteError> errors)` · [源码](../../InduLink.Protocols.Ads/Ads/AdsModels.cs#L141)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `errors` | `System.Collections.Generic.IReadOnlyList<InduLink.Protocols.Ads.AdsBatchWriteError>` | 各项校验或通信错误 |

**返回**　返回新建的 `InduLink.Protocols.Ads.AdsBatchWriteException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new AdsBatchWriteException(errors);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsBatchWriteExceptionExample6
{
    public static InduLink.Protocols.Ads.AdsBatchWriteException CreateAdsBatchWriteException(
        System.Collections.Generic.IReadOnlyList<InduLink.Protocols.Ads.AdsBatchWriteError> errors)
    {
        return new InduLink.Protocols.Ads.AdsBatchWriteException(errors);
    }
}
```

</details>

## AdsClient

命名空间 `InduLink.Protocols.Ads`。

### AdsClient 构造函数 · 7

用给定参数构造 AdsClient，调用方负责管理实例的生命周期。

`AdsClient(AdsClientOptions options, IInduLinkLogger logger = null, IPollingScheduler pollingScheduler = null, AdsAddressParser parser = null)` · [源码](../../InduLink.Protocols.Ads/Ads/AdsClient.cs#L61)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Protocols.Ads.AdsClientOptions` | 本次操作的配置，见参数类型定义 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |
| `pollingScheduler` | `InduLink.Abstractions.IPollingScheduler` | 调度订阅的轮询器 |
| `parser` | `InduLink.Protocols.Ads.AdsAddressParser` | 地址解析器 |

**返回**　返回新建的 `InduLink.Protocols.Ads.AdsClient` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentOutOfRangeException`、`ArgumentException`。

**直接调用**　`var result = new AdsClient(options, logger, pollingScheduler, parser);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsClientExample7
{
    public static InduLink.Protocols.Ads.AdsClient CreateAdsClient(
        InduLink.Protocols.Ads.AdsClientOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger,
        InduLink.Abstractions.IPollingScheduler pollingScheduler,
        InduLink.Protocols.Ads.AdsAddressParser parser)
    {
        return new InduLink.Protocols.Ads.AdsClient(options, logger, pollingScheduler, parser);
    }
}
```

</details>

### Create · 8

使用常用参数快速创建 TwinCAT ADS 客户端；高级配置仍可使用 Options 构造函数。

`static AdsClient Create(string amsNetId = null, int port = 851, string deviceId = null, IInduLinkLogger logger = null)` · [源码](../../InduLink.Protocols.Ads/Ads/AdsClient.cs#L43)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `amsNetId` | `string` | 目标 AMS Net ID，区别于 IP |
| `port` | `int` | 目标 ADS 运行时端口，区别于 TCP 端口 |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回 `InduLink.Protocols.Ads.AdsClient`。

**直接调用**　`var result = AdsClient.Create(amsNetId, port, deviceId, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsClientExample8
{
    public static InduLink.Protocols.Ads.AdsClient Create(
        string amsNetId,
        int port,
        string deviceId,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return InduLink.Protocols.Ads.AdsClient.Create(amsNetId, port, deviceId, logger);
    }
}
```

</details>

### ReadAnyAsync · 9

使用 ADS 的 ReadAny 读取结构体、数组或其它任意 CLR 类型。

`Task<T> ReadAnyAsync<T>(string variableName, int[] args = null, CancellationToken cancellationToken = default(CancellationToken))` · [源码](../../InduLink.Protocols.Ads/Ads/AdsClient.Any.cs#L16)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `variableName` | `string` | 完整 PLC 符号名 |
| `args` | `int[]` | ADS 类型附加尺寸参数，按类型提供字符串或数组长度 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `T`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

声明或方法体中可见的异常包括 `InduLinkProtocolException`。

**直接调用**　`var result = await target.ReadAnyAsync<T>(variableName, args, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsClientExample9
{
    public static System.Threading.Tasks.Task<T> ReadAnyAsync<T>(
        InduLink.Protocols.Ads.AdsClient target,
        string variableName,
        int[] args,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAnyAsync<T>(variableName, args, cancellationToken);
    }
}
```

</details>

### ReadArrayAsync · 10

查询 PLC 符号并读取完整的一维数组；无需手工填写元素数量。

`Task<T[]> ReadArrayAsync<T>(string variableName, CancellationToken cancellationToken = default(CancellationToken))` · [源码](../../InduLink.Protocols.Ads/Ads/AdsClient.Any.cs#L64)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `variableName` | `string` | 完整 PLC 符号名 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `T[]`。

**注意**　长度重载以元素为单位。自动推断重载依赖可用的符号元数据。

声明或方法体中可见的异常包括 `InduLinkProtocolException`。

**直接调用**　`var result = await target.ReadArrayAsync<T>(variableName, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsClientExample10
{
    public static System.Threading.Tasks.Task<T[]> ReadArrayAsync<T>(
        InduLink.Protocols.Ads.AdsClient target,
        string variableName,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadArrayAsync<T>(variableName, cancellationToken);
    }
}
```

</details>

### ReadArrayAsync · 11

读取一维 PLC 数组；例如 ARRAY[0..4] OF DINT 使用 length=5。

`Task<T[]> ReadArrayAsync<T>(string variableName, int length, CancellationToken cancellationToken = default(CancellationToken))` · [源码](../../InduLink.Protocols.Ads/Ads/AdsClient.Any.cs#L54)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `variableName` | `string` | 完整 PLC 符号名 |
| `length` | `int` | 数组元素数量，需匹配目标数组范围 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `T[]`。

**注意**　长度重载以元素为单位。自动推断重载依赖可用的符号元数据。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`。

**直接调用**　`var result = await target.ReadArrayAsync<T>(variableName, length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsClientExample11
{
    public static System.Threading.Tasks.Task<T[]> ReadArrayAsync<T>(
        InduLink.Protocols.Ads.AdsClient target,
        string variableName,
        int length,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadArrayAsync<T>(variableName, length, cancellationToken);
    }
}
```

</details>

### ReadDeviceStateAsync · 12

主动读取目标 PLC 的 ADS 状态，用于连接探测和诊断。

`Task<AdsDeviceStateSnapshot> ReadDeviceStateAsync(CancellationToken cancellationToken = default(CancellationToken))` · [源码](../../InduLink.Protocols.Ads/Ads/AdsClient.Connection.cs#L14)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Protocols.Ads.AdsDeviceStateSnapshot`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await target.ReadDeviceStateAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsClientExample12
{
    public static System.Threading.Tasks.Task<InduLink.Protocols.Ads.AdsDeviceStateSnapshot> ReadDeviceStateAsync(
        InduLink.Protocols.Ads.AdsClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadDeviceStateAsync(cancellationToken);
    }
}
```

</details>

### SubscribeAnyAsync · 13

为结构体等任意 ADS 类型创建原生通知。返回值可传给 UnsubscribeAnyAsync。

`Task<string> SubscribeAnyAsync(string variableName, Type valueType, TimeSpan interval, EventHandler<AdsValueNotificationEventArgs> handler, bool reportOnChangeOnly = true, int[] args = null, CancellationToken cancellationToken = default(CancellationToken))` · [源码](../../InduLink.Protocols.Ads/Ads/AdsClient.Subscriptions.cs#L75)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `variableName` | `string` | 完整 PLC 符号名 |
| `valueType` | `System.Type` | 目标 CLR 类型 |
| `interval` | `System.TimeSpan` | 时间间隔，需符合协议下限 |
| `handler` | `System.EventHandler<InduLink.Protocols.Ads.AdsValueNotificationEventArgs>` | 接收事件的回调，避免阻塞工作线程 |
| `reportOnChangeOnly` | `bool` | 为 true 时只报告变化 |
| `args` | `int[]` | ADS 类型附加尺寸参数，按类型提供字符串或数组长度 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `string`。

**注意**　保存 ID 供 UnsubscribeAnyAsync 使用，reportOnChangeOnly 默认为 true，静默不能证明断线。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = await target.SubscribeAnyAsync(variableName, valueType, interval, handler, reportOnChangeOnly, args, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsClientExample13
{
    public static System.Threading.Tasks.Task<string> SubscribeAnyAsync(
        InduLink.Protocols.Ads.AdsClient target,
        string variableName,
        System.Type valueType,
        System.TimeSpan interval,
        System.EventHandler<InduLink.Protocols.Ads.AdsValueNotificationEventArgs> handler,
        bool reportOnChangeOnly,
        int[] args,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SubscribeAnyAsync(
            variableName,
            valueType,
            interval,
            handler,
            reportOnChangeOnly,
            args,
            cancellationToken);
    }
}
```

</details>

### SubscribeNativeAsync · 14

直接使用协议原生订阅，保存返回的标识。

`Task<string> SubscribeNativeAsync(SubscriptionRequest request, EventHandler<SubscriptionEvent> handler, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Ads/Ads/AdsClient.Subscriptions.cs#L12)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.SubscriptionRequest` | 包含目标和操作参数的请求 |
| `handler` | `System.EventHandler<InduLink.Abstractions.SubscriptionEvent>` | 接收事件的回调，避免阻塞工作线程 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `string`。

**注意**　保存订阅标识或流实例，在停止时取消订阅并释放。回调不要直接写界面。

声明或方法体中可见的异常包括 `InvalidOperationException`。

**直接调用**　`var result = await target.SubscribeNativeAsync(request, handler, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsClientExample14
{
    public static System.Threading.Tasks.Task<string> SubscribeNativeAsync(
        InduLink.Protocols.Ads.AdsClient target,
        InduLink.Abstractions.SubscriptionRequest request,
        System.EventHandler<InduLink.Abstractions.SubscriptionEvent> handler,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SubscribeNativeAsync(request, handler, cancellationToken);
    }
}
```

</details>

### TryUnsubscribeNativeAsync · 15

尝试移除原生订阅，检查返回值确定是否处理。

`Task<bool> TryUnsubscribeNativeAsync(string subscriptionId, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Ads/Ads/AdsClient.Subscriptions.cs#L52)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `subscriptionId` | `string` | 注册时返回的订阅标识 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `bool`。

**直接调用**　`var result = await target.TryUnsubscribeNativeAsync(subscriptionId, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsClientExample15
{
    public static System.Threading.Tasks.Task<bool> TryUnsubscribeNativeAsync(
        InduLink.Protocols.Ads.AdsClient target,
        string subscriptionId,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.TryUnsubscribeNativeAsync(subscriptionId, cancellationToken);
    }
}
```

</details>

### UnsubscribeAnyAsync · 16

取消 SubscribeAnyAsync 创建的订阅。

`Task UnsubscribeAnyAsync(string subscriptionId, CancellationToken cancellationToken = default(CancellationToken))` · [源码](../../InduLink.Protocols.Ads/Ads/AdsClient.Subscriptions.cs#L120)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `subscriptionId` | `string` | 注册时返回的订阅标识 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.UnsubscribeAnyAsync(subscriptionId, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsClientExample16
{
    public static System.Threading.Tasks.Task UnsubscribeAnyAsync(
        InduLink.Protocols.Ads.AdsClient target,
        string subscriptionId,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.UnsubscribeAnyAsync(subscriptionId, cancellationToken);
    }
}
```

</details>

### WriteAnyAsync · 17

使用 ADS 的 WriteAny 写入结构体、数组或其它任意 CLR 类型。

`Task WriteAnyAsync(string variableName, object value, int[] args = null, CancellationToken cancellationToken = default(CancellationToken))` · [源码](../../InduLink.Protocols.Ads/Ads/AdsClient.Any.cs#L82)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `variableName` | `string` | 完整 PLC 符号名 |
| `value` | `object` | 与声明类型匹配的值 |
| `args` | `int[]` | ADS 类型附加尺寸参数，按类型提供字符串或数组长度 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await target.WriteAnyAsync(variableName, value, args, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsClientExample17
{
    public static System.Threading.Tasks.Task WriteAnyAsync(
        InduLink.Protocols.Ads.AdsClient target,
        string variableName,
        object value,
        int[] args,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteAnyAsync(variableName, value, args, cancellationToken);
    }
}
```

</details>

### WriteArrayAsync · 18

写入完整的一维 PLC 数组；发送前检查符号类型、元素数量及结构体总大小。

`Task WriteArrayAsync<T>(string variableName, IReadOnlyList<T> values, CancellationToken cancellationToken = default(CancellationToken))` · [源码](../../InduLink.Protocols.Ads/Ads/AdsClient.Any.cs#L111)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `variableName` | `string` | 完整 PLC 符号名 |
| `values` | `System.Collections.Generic.IReadOnlyList<T>` | 多个值或结果，核对顺序和类型 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentOutOfRangeException`。

**直接调用**　`await target.WriteArrayAsync<T>(variableName, values, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsClientExample18
{
    public static System.Threading.Tasks.Task WriteArrayAsync<T>(
        InduLink.Protocols.Ads.AdsClient target,
        string variableName,
        System.Collections.Generic.IReadOnlyList<T> values,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteArrayAsync<T>(variableName, values, cancellationToken);
    }
}
```

</details>

## AdsDeviceStateSnapshot

命名空间 `InduLink.Protocols.Ads`。

### AdsDeviceStateSnapshot 构造函数 · 19

创建 AdsDeviceStateSnapshot 实例，按下表提供初始化数据。

`AdsDeviceStateSnapshot(string adsState, short deviceState, DateTimeOffset timestamp)` · [源码](../../InduLink.Protocols.Ads/Ads/AdsModels.cs#L106)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `adsState` | `string` | ADS 服务状态 |
| `deviceState` | `short` | 设备状态码 |
| `timestamp` | `System.DateTimeOffset` | 采集或事件时间 |

**返回**　返回新建的 `InduLink.Protocols.Ads.AdsDeviceStateSnapshot` 实例。

**直接调用**　`var result = new AdsDeviceStateSnapshot(adsState, deviceState, timestamp);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsDeviceStateSnapshotExample19
{
    public static InduLink.Protocols.Ads.AdsDeviceStateSnapshot CreateAdsDeviceStateSnapshot(
        string adsState,
        short deviceState,
        System.DateTimeOffset timestamp)
    {
        return new InduLink.Protocols.Ads.AdsDeviceStateSnapshot(adsState, deviceState, timestamp);
    }
}
```

</details>

## AdsValueNotificationEventArgs

命名空间 `InduLink.Protocols.Ads`。

### AdsValueNotificationEventArgs 构造函数 · 20

创建 AdsValueNotificationEventArgs 实例，按下表提供初始化数据。

`AdsValueNotificationEventArgs(string subscriptionId, string variableName, object value, DateTimeOffset timestamp)` · [源码](../../InduLink.Protocols.Ads/Ads/AdsModels.cs#L89)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `subscriptionId` | `string` | 注册时返回的订阅标识 |
| `variableName` | `string` | 完整 PLC 符号名 |
| `value` | `object` | 与声明类型匹配的值 |
| `timestamp` | `System.DateTimeOffset` | 采集或事件时间 |

**返回**　返回新建的 `InduLink.Protocols.Ads.AdsValueNotificationEventArgs` 实例。

**直接调用**　`var result = new AdsValueNotificationEventArgs(subscriptionId, variableName, value, timestamp);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsValueNotificationEventArgsExample20
{
    public static InduLink.Protocols.Ads.AdsValueNotificationEventArgs CreateAdsValueNotificationEventArgs(
        string subscriptionId,
        string variableName,
        object value,
        System.DateTimeOffset timestamp)
    {
        return new InduLink.Protocols.Ads.AdsValueNotificationEventArgs(
            subscriptionId,
            variableName,
            value,
            timestamp);
    }
}
```

</details>
