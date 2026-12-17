# InduLink.Mes.Http 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../sdk-recipes.md#mes-请求) · [异常处理](troubleshooting.md)

引用 `InduLink.Mes.Http`。下面按声明类型列出 13 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [IMesHttpClient](#imeshttpclient) · 1 项
- [IMesJsonReceiver](#imesjsonreceiver) · 2 项
- [MesHttpClient](#meshttpclient) · 5 项
- [MesJsonReceiver](#mesjsonreceiver) · 4 项
- [MesJsonResponse](#mesjsonresponse) · 1 项

## IMesHttpClient

命名空间 `InduLink.Mes`。

### SendJsonAsync · 1

将 JSON 正文发送到 BaseUrl 下任意安全的相对端点。

`Task<MesJsonResponse> SendJsonAsync(string endpoint, string json, CancellationToken cancellationToken)` · [源码](../../InduLink.Mes.Http/Mes/IMesHttpClient.cs#L14)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `endpoint` | `string` | 服务相对端点 |
| `json` | `string` | JSON 文本，勿记录凭据 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Mes.MesJsonResponse`。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`var result = await target.SendJsonAsync(endpoint, json, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IMesHttpClientExample1
{
    public static System.Threading.Tasks.Task<InduLink.Mes.MesJsonResponse> SendJsonAsync(
        InduLink.Mes.IMesHttpClient target,
        string endpoint,
        string json,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendJsonAsync(endpoint, json, cancellationToken);
    }
}
```

</details>

## IMesJsonReceiver

命名空间 `InduLink.Mes`。

### StartAsync · 2

开始监听。

`Task StartAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Mes.Http/Mes/IMesJsonReceiver.cs#L14)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IMesJsonReceiverExample2
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Mes.IMesJsonReceiver target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 3

停止监听，并在配置的处理器时限内等待正在处理的请求退出。 不响应取消的处理器不会阻塞停止，但会继续受到跟踪且保留其并发容量，直到真正结束。

`Task StopAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Mes.Http/Mes/IMesJsonReceiver.cs#L20)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IMesJsonReceiverExample3
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Mes.IMesJsonReceiver target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## MesHttpClient

命名空间 `InduLink.Mes`。

### MesHttpClient 构造函数 · 4

用给定参数构造 MesHttpClient，调用方负责管理实例的生命周期。

`MesHttpClient(MesHttpClientOptions options, HttpMessageHandler handler, bool disposeHandler, IInduLinkLogger logger = null)` · [源码](../../InduLink.Mes.Http/Mes/MesHttpClient.cs#L30)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Mes.MesHttpClientOptions` | 本次操作的配置，见参数类型定义 |
| `handler` | `System.Net.Http.HttpMessageHandler` | 接收事件的回调，避免阻塞工作线程 |
| `disposeHandler` | `bool` | 释放客户端时是否一并释放处理器 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回新建的 `InduLink.Mes.MesHttpClient` 实例。

**直接调用**　`var result = new MesHttpClient(options, handler, disposeHandler, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MesHttpClientExample4
{
    public static InduLink.Mes.MesHttpClient CreateMesHttpClient(
        InduLink.Mes.MesHttpClientOptions options,
        System.Net.Http.HttpMessageHandler handler,
        bool disposeHandler,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return new InduLink.Mes.MesHttpClient(options, handler, disposeHandler, logger);
    }
}
```

</details>

### MesHttpClient 构造函数 · 5

用给定参数构造 MesHttpClient，调用方负责管理实例的生命周期。

`MesHttpClient(MesHttpClientOptions options, HttpClient httpClient, IInduLinkLogger logger)` · [源码](../../InduLink.Mes.Http/Mes/MesHttpClient.cs#L37)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Mes.MesHttpClientOptions` | 本次操作的配置，见参数类型定义 |
| `httpClient` | `System.Net.Http.HttpClient` | 注入的 HTTP 客户端 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回新建的 `InduLink.Mes.MesHttpClient` 实例。

**直接调用**　`var result = new MesHttpClient(options, httpClient, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MesHttpClientExample5
{
    public static InduLink.Mes.MesHttpClient CreateMesHttpClient(
        InduLink.Mes.MesHttpClientOptions options,
        System.Net.Http.HttpClient httpClient,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return new InduLink.Mes.MesHttpClient(options, httpClient, logger);
    }
}
```

</details>

### MesHttpClient 构造函数 · 6

用给定参数构造 MesHttpClient，调用方负责管理实例的生命周期。

`MesHttpClient(MesHttpClientOptions options, IInduLinkLogger logger = null)` · [源码](../../InduLink.Mes.Http/Mes/MesHttpClient.cs#L27)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Mes.MesHttpClientOptions` | 本次操作的配置，见参数类型定义 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回新建的 `InduLink.Mes.MesHttpClient` 实例。

**直接调用**　`var result = new MesHttpClient(options, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MesHttpClientExample6
{
    public static InduLink.Mes.MesHttpClient CreateMesHttpClient(
        InduLink.Mes.MesHttpClientOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return new InduLink.Mes.MesHttpClient(options, logger);
    }
}
```

</details>

### Dispose · 7

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Mes.Http/Mes/MesHttpClient.cs#L293)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MesHttpClientExample7
{
    public static void DisposeTarget(
        InduLink.Mes.MesHttpClient target)
    {
        target.Dispose();
    }
}
```

</details>

### SendJsonAsync · 8

向相对端点 POST JSON 对象，分别核对 HTTP 状态与业务码。

`Task<MesJsonResponse> SendJsonAsync(string endpoint, string json, CancellationToken cancellationToken)` · [源码](../../InduLink.Mes.Http/Mes/MesHttpClient.cs#L55)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `endpoint` | `string` | 服务相对端点 |
| `json` | `string` | JSON 文本，勿记录凭据 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Mes.MesJsonResponse`。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`var result = await target.SendJsonAsync(endpoint, json, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MesHttpClientExample8
{
    public static System.Threading.Tasks.Task<InduLink.Mes.MesJsonResponse> SendJsonAsync(
        InduLink.Mes.MesHttpClient target,
        string endpoint,
        string json,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendJsonAsync(endpoint, json, cancellationToken);
    }
}
```

</details>

## MesJsonReceiver

命名空间 `InduLink.Mes`。

### MesJsonReceiver 构造函数 · 9

创建 MesJsonReceiver 实例，按下表提供初始化数据。

`MesJsonReceiver(MesJsonReceiverOptions options, MesJsonReceiveHandler handler, IInduLinkLogger logger = null)` · [源码](../../InduLink.Mes.Http/Mes/MesJsonReceiver.cs#L37)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Mes.MesJsonReceiverOptions` | 本次操作的配置，见参数类型定义 |
| `handler` | `InduLink.Mes.MesJsonReceiveHandler` | 接收事件的回调，避免阻塞工作线程 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回新建的 `InduLink.Mes.MesJsonReceiver` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new MesJsonReceiver(options, handler, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MesJsonReceiverExample9
{
    public static InduLink.Mes.MesJsonReceiver CreateMesJsonReceiver(
        InduLink.Mes.MesJsonReceiverOptions options,
        InduLink.Mes.MesJsonReceiveHandler handler,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return new InduLink.Mes.MesJsonReceiver(options, handler, logger);
    }
}
```

</details>

### Dispose · 10

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Mes.Http/Mes/MesJsonReceiver.cs#L513)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MesJsonReceiverExample10
{
    public static void DisposeTarget(
        InduLink.Mes.MesJsonReceiver target)
    {
        target.Dispose();
    }
}
```

</details>

### StartAsync · 11

启动服务或后台处理，停止前不要重复启动。

`Task StartAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Mes.Http/Mes/MesJsonReceiver.cs#L51)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MesJsonReceiverExample11
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Mes.MesJsonReceiver target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 12

请求停止并等待本次清理完成。

`Task StopAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Mes.Http/Mes/MesJsonReceiver.cs#L98)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MesJsonReceiverExample12
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Mes.MesJsonReceiver target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## MesJsonResponse

命名空间 `InduLink.Mes`。

### ReadBusinessResult · 13

按字段名读取业务码以及 message 或 msg。空回包或重复业务码返回空业务码。

`(string Code, string Message) ReadBusinessResult(string codeField)` · [源码](../../InduLink.Mes.Http/Mes/MesHttpModels.cs#L24)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `codeField` | `string` | 服务端约定的业务码字段名 |

**返回**　返回 `(string Code, string Message)`。

**直接调用**　`var result = target.ReadBusinessResult(codeField);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MesJsonResponseExample13
{
    public static (string Code, string Message) ReadBusinessResult(
        InduLink.Mes.MesJsonResponse target,
        string codeField)
    {
        return target.ReadBusinessResult(codeField);
    }
}
```

</details>
