# InduLink.Web 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../api/practice.md#09-httpwebsocket-与-ftp) · [异常处理](troubleshooting.md)

引用 `InduLink.Web`。下面按声明类型列出 42 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [HttpApiClient](#httpapiclient) · 4 项
- [HttpApiClientOptions](#httpapiclientoptions) · 1 项
- [HttpApiRequest](#httpapirequest) · 4 项
- [HttpApiResponse](#httpapiresponse) · 2 项
- [HttpResponseTooLargeException](#httpresponsetoolargeexception) · 1 项
- [IHttpApiClient](#ihttpapiclient) · 1 项
- [InduLinkWebSocketClient](#indulinkwebsocketclient) · 6 项
- [InduLinkWebSocketClientOptions](#indulinkwebsocketclientoptions) · 1 项
- [InduLinkWebSocketServer](#indulinkwebsocketserver) · 9 项
- [InduLinkWebSocketServerOptions](#indulinkwebsocketserveroptions) · 1 项
- [IWebSocketClient](#iwebsocketclient) · 4 项
- [IWebSocketServer](#iwebsocketserver) · 7 项
- [WebSocketMessageTooLargeException](#websocketmessagetoolargeexception) · 1 项

## HttpApiClient

命名空间 `InduLink.Web.Http`。

### HttpApiClient 构造函数 · 1

用给定参数构造 HttpApiClient，调用方负责管理实例的生命周期。

`HttpApiClient(HttpApiClientOptions options = null, HttpMessageHandler handler = null)` · [源码](../../InduLink.Web/Http/HttpApiClient.cs#L21)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Web.Http.HttpApiClientOptions` | 本次操作的配置，见参数类型定义 |
| `handler` | `System.Net.Http.HttpMessageHandler` | 接收事件的回调，避免阻塞工作线程 |

**返回**　返回新建的 `InduLink.Web.Http.HttpApiClient` 实例。

**直接调用**　`var result = new HttpApiClient(options, handler);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class HttpApiClientExample1
{
    public static InduLink.Web.Http.HttpApiClient CreateHttpApiClient(
        InduLink.Web.Http.HttpApiClientOptions options,
        System.Net.Http.HttpMessageHandler handler)
    {
        return new InduLink.Web.Http.HttpApiClient(options, handler);
    }
}
```

</details>

### HttpApiClient 构造函数 · 2

用给定参数构造 HttpApiClient，调用方负责管理实例的生命周期。

`HttpApiClient(HttpClient client, HttpApiClientOptions options = null)` · [源码](../../InduLink.Web/Http/HttpApiClient.cs#L41)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `System.Net.Http.HttpClient` | 使用的通信客户端 |
| `options` | `InduLink.Web.Http.HttpApiClientOptions` | 本次操作的配置，见参数类型定义 |

**返回**　返回新建的 `InduLink.Web.Http.HttpApiClient` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new HttpApiClient(client, options);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class HttpApiClientExample2
{
    public static InduLink.Web.Http.HttpApiClient CreateHttpApiClient(
        System.Net.Http.HttpClient client,
        InduLink.Web.Http.HttpApiClientOptions options)
    {
        return new InduLink.Web.Http.HttpApiClient(client, options);
    }
}
```

</details>

### Dispose · 3

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Web/Http/HttpApiClient.cs#L140)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class HttpApiClientExample3
{
    public static void DisposeTarget(
        InduLink.Web.Http.HttpApiClient target)
    {
        target.Dispose();
    }
}
```

</details>

### SendAsync · 4

发出 HTTP 请求，等待返回状态、响应头和受大小限制的正文。

`Task<HttpApiResponse> SendAsync(HttpApiRequest request, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/Http/HttpApiClient.cs#L49)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Web.Http.HttpApiRequest` | 包含目标和操作参数的请求 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Web.Http.HttpApiResponse`。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`、`ArgumentOutOfRangeException`、`HttpResponseTooLargeException`。

**直接调用**　`var result = await target.SendAsync(request, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class HttpApiClientExample4
{
    public static System.Threading.Tasks.Task<InduLink.Web.Http.HttpApiResponse> SendAsync(
        InduLink.Web.Http.HttpApiClient target,
        InduLink.Web.Http.HttpApiRequest request,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendAsync(request, cancellationToken);
    }
}
```

</details>

## HttpApiClientOptions

命名空间 `InduLink.Web.Http`。

### HttpApiClientOptions 构造函数 · 5

创建 HttpApiClientOptions 实例，按下表提供初始化数据。

`HttpApiClientOptions()` · [源码](../../InduLink.Web/Http/HttpApiModels.cs#L13)

无需传入参数。

**返回**　返回新建的 `InduLink.Web.Http.HttpApiClientOptions` 实例。

**直接调用**　`var result = new HttpApiClientOptions();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class HttpApiClientOptionsExample5
{
    public static InduLink.Web.Http.HttpApiClientOptions CreateHttpApiClientOptions()
    {
        return new InduLink.Web.Http.HttpApiClientOptions();
    }
}
```

</details>

## HttpApiRequest

命名空间 `InduLink.Web.Http`。

### HttpApiRequest 构造函数 · 6

创建 HttpApiRequest 实例，按下表提供初始化数据。

`HttpApiRequest(HttpMethod method, Uri uri)` · [源码](../../InduLink.Web/Http/HttpApiModels.cs#L38)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `method` | `System.Net.Http.HttpMethod` | HTTP 请求方法 |
| `uri` | `System.Uri` | 目标 URI |

**返回**　返回新建的 `InduLink.Web.Http.HttpApiRequest` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new HttpApiRequest(method, uri);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class HttpApiRequestExample6
{
    public static InduLink.Web.Http.HttpApiRequest CreateHttpApiRequest(
        System.Net.Http.HttpMethod method,
        System.Uri uri)
    {
        return new InduLink.Web.Http.HttpApiRequest(method, uri);
    }
}
```

</details>

### Binary · 7

构造二进制内容。

`static HttpApiRequest Binary(HttpMethod method, Uri uri, byte[] value, string contentType = "application/octet-stream")` · [源码](../../InduLink.Web/Http/HttpApiModels.cs#L71)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `method` | `System.Net.Http.HttpMethod` | HTTP 请求方法 |
| `uri` | `System.Uri` | 目标 URI |
| `value` | `byte[]` | 与声明类型匹配的值 |
| `contentType` | `string` | 正文媒体类型 |

**返回**　返回 `InduLink.Web.Http.HttpApiRequest`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = HttpApiRequest.Binary(method, uri, value, contentType);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class HttpApiRequestExample7
{
    public static InduLink.Web.Http.HttpApiRequest Binary(
        System.Net.Http.HttpMethod method,
        System.Uri uri,
        byte[] value,
        string contentType)
    {
        return InduLink.Web.Http.HttpApiRequest.Binary(method, uri, value, contentType);
    }
}
```

</details>

### Json · 8

由 JSON 构造请求内容。

`static HttpApiRequest Json(HttpMethod method, Uri uri, object value)` · [源码](../../InduLink.Web/Http/HttpApiModels.cs#L52)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `method` | `System.Net.Http.HttpMethod` | HTTP 请求方法 |
| `uri` | `System.Uri` | 目标 URI |
| `value` | `object` | 与声明类型匹配的值 |

**返回**　返回 `InduLink.Web.Http.HttpApiRequest`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = HttpApiRequest.Json(method, uri, value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class HttpApiRequestExample8
{
    public static InduLink.Web.Http.HttpApiRequest Json(
        System.Net.Http.HttpMethod method,
        System.Uri uri,
        object value)
    {
        return InduLink.Web.Http.HttpApiRequest.Json(method, uri, value);
    }
}
```

</details>

### Text · 9

按编码构造文本内容。

`static HttpApiRequest Text(HttpMethod method, Uri uri, string value, string contentType = "text/plain; charset=utf-8")` · [源码](../../InduLink.Web/Http/HttpApiModels.cs#L62)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `method` | `System.Net.Http.HttpMethod` | HTTP 请求方法 |
| `uri` | `System.Uri` | 目标 URI |
| `value` | `string` | 与声明类型匹配的值 |
| `contentType` | `string` | 正文媒体类型 |

**返回**　返回 `InduLink.Web.Http.HttpApiRequest`。

**直接调用**　`var result = HttpApiRequest.Text(method, uri, value, contentType);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class HttpApiRequestExample9
{
    public static InduLink.Web.Http.HttpApiRequest Text(
        System.Net.Http.HttpMethod method,
        System.Uri uri,
        string value,
        string contentType)
    {
        return InduLink.Web.Http.HttpApiRequest.Text(method, uri, value, contentType);
    }
}
```

</details>

## HttpApiResponse

命名空间 `InduLink.Web.Http`。

### ReadJson · 10

将响应正文反序列化为目标类型。

`T ReadJson<T>()` · [源码](../../InduLink.Web/Http/HttpApiModels.cs#L103)

无需传入参数。

**返回**　返回 `T`。

**直接调用**　`var result = target.ReadJson<T>();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class HttpApiResponseExample10
{
    public static T ReadJson<T>(
        InduLink.Web.Http.HttpApiResponse target)
    {
        return target.ReadJson<T>();
    }
}
```

</details>

### ReadText · 11

按指定编码读取响应正文。

`string ReadText(Encoding encoding = null)` · [源码](../../InduLink.Web/Http/HttpApiModels.cs#L98)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `encoding` | `System.Text.Encoding` | 文本编解码方式 |

**返回**　返回 `string`。

**直接调用**　`var result = target.ReadText(encoding);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class HttpApiResponseExample11
{
    public static string ReadText(
        InduLink.Web.Http.HttpApiResponse target,
        System.Text.Encoding encoding)
    {
        return target.ReadText(encoding);
    }
}
```

</details>

## HttpResponseTooLargeException

命名空间 `InduLink.Web.Http`。

### HttpResponseTooLargeException 构造函数 · 12

创建 HttpResponseTooLargeException 以保留失败原因，供上层区分故障类型。

`HttpResponseTooLargeException(long limit)` · [源码](../../InduLink.Web/Http/HttpApiModels.cs#L112)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `limit` | `long` | 允许的最大字节数 |

**返回**　返回新建的 `InduLink.Web.Http.HttpResponseTooLargeException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new HttpResponseTooLargeException(limit);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class HttpResponseTooLargeExceptionExample12
{
    public static InduLink.Web.Http.HttpResponseTooLargeException CreateHttpResponseTooLargeException(
        long limit)
    {
        return new InduLink.Web.Http.HttpResponseTooLargeException(limit);
    }
}
```

</details>

## IHttpApiClient

命名空间 `InduLink.Web.Http`。

### SendAsync · 13

发出 HTTP 请求，等待返回状态、响应头和受大小限制的正文。

`Task<HttpApiResponse> SendAsync(HttpApiRequest request, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/Http/IHttpApiClient.cs#L9)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Web.Http.HttpApiRequest` | 包含目标和操作参数的请求 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Web.Http.HttpApiResponse`。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`var result = await target.SendAsync(request, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IHttpApiClientExample13
{
    public static System.Threading.Tasks.Task<InduLink.Web.Http.HttpApiResponse> SendAsync(
        InduLink.Web.Http.IHttpApiClient target,
        InduLink.Web.Http.HttpApiRequest request,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendAsync(request, cancellationToken);
    }
}
```

</details>

## InduLinkWebSocketClient

命名空间 `InduLink.Web.WebSockets`。

### InduLinkWebSocketClient 构造函数 · 14

用给定参数构造 InduLinkWebSocketClient，调用方负责管理实例的生命周期。

`InduLinkWebSocketClient(InduLinkWebSocketClientOptions options)` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketClient.cs#L22)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Web.WebSockets.InduLinkWebSocketClientOptions` | 本次操作的配置，见参数类型定义 |

**返回**　返回新建的 `InduLink.Web.WebSockets.InduLinkWebSocketClient` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new InduLinkWebSocketClient(options);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketClientExample14
{
    public static InduLink.Web.WebSockets.InduLinkWebSocketClient CreateInduLinkWebSocketClient(
        InduLink.Web.WebSockets.InduLinkWebSocketClientOptions options)
    {
        return new InduLink.Web.WebSockets.InduLinkWebSocketClient(options);
    }
}
```

</details>

### CloseAsync · 15

结束当前 WebSocket 连接。

`Task CloseAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketClient.cs#L202)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.CloseAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketClientExample15
{
    public static System.Threading.Tasks.Task CloseAsync(
        InduLink.Web.WebSockets.InduLinkWebSocketClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.CloseAsync(cancellationToken);
    }
}
```

</details>

### ConnectAsync · 16

建立连接。等待成功后再发起读写。

`Task ConnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketClient.cs#L42)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.ConnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketClientExample16
{
    public static System.Threading.Tasks.Task ConnectAsync(
        InduLink.Web.WebSockets.InduLinkWebSocketClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ConnectAsync(cancellationToken);
    }
}
```

</details>

### Dispose · 17

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketClient.cs#L254)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketClientExample17
{
    public static void DisposeTarget(
        InduLink.Web.WebSockets.InduLinkWebSocketClient target)
    {
        target.Dispose();
    }
}
```

</details>

### SendBinaryAsync · 18

向对端发送一条二进制消息。

`Task SendBinaryAsync(byte[] payload, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketClient.cs#L54)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `payload` | `byte[]` | 本次传输的负载 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await target.SendBinaryAsync(payload, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketClientExample18
{
    public static System.Threading.Tasks.Task SendBinaryAsync(
        InduLink.Web.WebSockets.InduLinkWebSocketClient target,
        byte[] payload,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendBinaryAsync(payload, cancellationToken);
    }
}
```

</details>

### SendTextAsync · 19

向对端发送一条文本消息。

`Task SendTextAsync(string text, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketClient.cs#L49)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `text` | `string` | 输入文本 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.SendTextAsync(text, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketClientExample19
{
    public static System.Threading.Tasks.Task SendTextAsync(
        InduLink.Web.WebSockets.InduLinkWebSocketClient target,
        string text,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendTextAsync(text, cancellationToken);
    }
}
```

</details>

## InduLinkWebSocketClientOptions

命名空间 `InduLink.Web.WebSockets`。

### InduLinkWebSocketClientOptions 构造函数 · 20

创建 InduLinkWebSocketClientOptions 实例，按下表提供初始化数据。

`InduLinkWebSocketClientOptions()` · [源码](../../InduLink.Web/WebSockets/WebSocketModels.cs#L9)

无需传入参数。

**返回**　返回新建的 `InduLink.Web.WebSockets.InduLinkWebSocketClientOptions` 实例。

**直接调用**　`var result = new InduLinkWebSocketClientOptions();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketClientOptionsExample20
{
    public static InduLink.Web.WebSockets.InduLinkWebSocketClientOptions CreateInduLinkWebSocketClientOptions()
    {
        return new InduLink.Web.WebSockets.InduLinkWebSocketClientOptions();
    }
}
```

</details>

## InduLinkWebSocketServer

命名空间 `InduLink.Web.WebSockets`。

### InduLinkWebSocketServer 构造函数 · 21

创建 InduLinkWebSocketServer 实例，按下表提供初始化数据。

`InduLinkWebSocketServer(InduLinkWebSocketServerOptions options, IInduLinkLogger logger = null)` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketServer.cs#L31)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Web.WebSockets.InduLinkWebSocketServerOptions` | 本次操作的配置，见参数类型定义 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回新建的 `InduLink.Web.WebSockets.InduLinkWebSocketServer` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new InduLinkWebSocketServer(options, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketServerExample21
{
    public static InduLink.Web.WebSockets.InduLinkWebSocketServer CreateInduLinkWebSocketServer(
        InduLink.Web.WebSockets.InduLinkWebSocketServerOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return new InduLink.Web.WebSockets.InduLinkWebSocketServer(options, logger);
    }
}
```

</details>

### BroadcastBinaryAsync · 22

向多个已连接会话广播字节数据。

`Task BroadcastBinaryAsync(byte[] payload, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketServer.cs#L254)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `payload` | `byte[]` | 本次传输的负载 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await target.BroadcastBinaryAsync(payload, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketServerExample22
{
    public static System.Threading.Tasks.Task BroadcastBinaryAsync(
        InduLink.Web.WebSockets.InduLinkWebSocketServer target,
        byte[] payload,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.BroadcastBinaryAsync(payload, cancellationToken);
    }
}
```

</details>

### BroadcastTextAsync · 23

向多个已连接会话广播文本。

`Task BroadcastTextAsync(string text, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketServer.cs#L249)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `text` | `string` | 输入文本 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.BroadcastTextAsync(text, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketServerExample23
{
    public static System.Threading.Tasks.Task BroadcastTextAsync(
        InduLink.Web.WebSockets.InduLinkWebSocketServer target,
        string text,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.BroadcastTextAsync(text, cancellationToken);
    }
}
```

</details>

### CloseSessionAsync · 24

关闭指定会话，其他会话继续运行。

`Task CloseSessionAsync(string sessionId, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketServer.cs#L266)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `sessionId` | `string` | 当前有效的会话标识 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

声明或方法体中可见的异常包括 `ArgumentException`、`KeyNotFoundException`。

**直接调用**　`await target.CloseSessionAsync(sessionId, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketServerExample24
{
    public static System.Threading.Tasks.Task CloseSessionAsync(
        InduLink.Web.WebSockets.InduLinkWebSocketServer target,
        string sessionId,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.CloseSessionAsync(sessionId, cancellationToken);
    }
}
```

</details>

### Dispose · 25

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketServer.cs#L350)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketServerExample25
{
    public static void DisposeTarget(
        InduLink.Web.WebSockets.InduLinkWebSocketServer target)
    {
        target.Dispose();
    }
}
```

</details>

### SendBinaryAsync · 26

向对端发送一条二进制消息。

`Task SendBinaryAsync(string sessionId, byte[] payload, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketServer.cs#L235)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `sessionId` | `string` | 当前有效的会话标识 |
| `payload` | `byte[]` | 本次传输的负载 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await target.SendBinaryAsync(sessionId, payload, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketServerExample26
{
    public static System.Threading.Tasks.Task SendBinaryAsync(
        InduLink.Web.WebSockets.InduLinkWebSocketServer target,
        string sessionId,
        byte[] payload,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendBinaryAsync(sessionId, payload, cancellationToken);
    }
}
```

</details>

### SendTextAsync · 27

向对端发送一条文本消息。

`Task SendTextAsync(string sessionId, string text, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketServer.cs#L230)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `sessionId` | `string` | 当前有效的会话标识 |
| `text` | `string` | 输入文本 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.SendTextAsync(sessionId, text, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketServerExample27
{
    public static System.Threading.Tasks.Task SendTextAsync(
        InduLink.Web.WebSockets.InduLinkWebSocketServer target,
        string sessionId,
        string text,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendTextAsync(sessionId, text, cancellationToken);
    }
}
```

</details>

### StartAsync · 28

启动服务或后台处理，停止前不要重复启动。

`Task StartAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketServer.cs#L45)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketServerExample28
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Web.WebSockets.InduLinkWebSocketServer target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 29

请求停止并等待本次清理完成。

`Task StopAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/InduLinkWebSocketServer.cs#L67)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketServerExample29
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Web.WebSockets.InduLinkWebSocketServer target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## InduLinkWebSocketServerOptions

命名空间 `InduLink.Web.WebSockets`。

### InduLinkWebSocketServerOptions 构造函数 · 30

创建 InduLinkWebSocketServerOptions 实例，按下表提供初始化数据。

`InduLinkWebSocketServerOptions()` · [源码](../../InduLink.Web/WebSockets/WebSocketModels.cs#L65)

无需传入参数。

**返回**　返回新建的 `InduLink.Web.WebSockets.InduLinkWebSocketServerOptions` 实例。

**直接调用**　`var result = new InduLinkWebSocketServerOptions();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWebSocketServerOptionsExample30
{
    public static InduLink.Web.WebSockets.InduLinkWebSocketServerOptions CreateInduLinkWebSocketServerOptions()
    {
        return new InduLink.Web.WebSockets.InduLinkWebSocketServerOptions();
    }
}
```

</details>

## IWebSocketClient

命名空间 `InduLink.Web.WebSockets`。

### CloseAsync · 31

结束当前 WebSocket 连接。

`Task CloseAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/IWebSocketClient.cs#L16)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.CloseAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IWebSocketClientExample31
{
    public static System.Threading.Tasks.Task CloseAsync(
        InduLink.Web.WebSockets.IWebSocketClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.CloseAsync(cancellationToken);
    }
}
```

</details>

### ConnectAsync · 32

建立连接。等待成功后再发起读写。

`Task ConnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/IWebSocketClient.cs#L13)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.ConnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IWebSocketClientExample32
{
    public static System.Threading.Tasks.Task ConnectAsync(
        InduLink.Web.WebSockets.IWebSocketClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ConnectAsync(cancellationToken);
    }
}
```

</details>

### SendBinaryAsync · 33

向对端发送一条二进制消息。

`Task SendBinaryAsync(byte[] payload, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/IWebSocketClient.cs#L15)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `payload` | `byte[]` | 本次传输的负载 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.SendBinaryAsync(payload, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IWebSocketClientExample33
{
    public static System.Threading.Tasks.Task SendBinaryAsync(
        InduLink.Web.WebSockets.IWebSocketClient target,
        byte[] payload,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendBinaryAsync(payload, cancellationToken);
    }
}
```

</details>

### SendTextAsync · 34

向对端发送一条文本消息。

`Task SendTextAsync(string text, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/IWebSocketClient.cs#L14)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `text` | `string` | 输入文本 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.SendTextAsync(text, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IWebSocketClientExample34
{
    public static System.Threading.Tasks.Task SendTextAsync(
        InduLink.Web.WebSockets.IWebSocketClient target,
        string text,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendTextAsync(text, cancellationToken);
    }
}
```

</details>

## IWebSocketServer

命名空间 `InduLink.Web.WebSockets`。

### BroadcastBinaryAsync · 35

向多个已连接会话广播字节数据。

`Task BroadcastBinaryAsync(byte[] payload, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/IWebSocketServer.cs#L20)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `payload` | `byte[]` | 本次传输的负载 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.BroadcastBinaryAsync(payload, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IWebSocketServerExample35
{
    public static System.Threading.Tasks.Task BroadcastBinaryAsync(
        InduLink.Web.WebSockets.IWebSocketServer target,
        byte[] payload,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.BroadcastBinaryAsync(payload, cancellationToken);
    }
}
```

</details>

### BroadcastTextAsync · 36

向多个已连接会话广播文本。

`Task BroadcastTextAsync(string text, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/IWebSocketServer.cs#L19)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `text` | `string` | 输入文本 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.BroadcastTextAsync(text, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IWebSocketServerExample36
{
    public static System.Threading.Tasks.Task BroadcastTextAsync(
        InduLink.Web.WebSockets.IWebSocketServer target,
        string text,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.BroadcastTextAsync(text, cancellationToken);
    }
}
```

</details>

### CloseSessionAsync · 37

关闭指定会话，其他会话继续运行。

`Task CloseSessionAsync(string sessionId, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/IWebSocketServer.cs#L21)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `sessionId` | `string` | 当前有效的会话标识 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.CloseSessionAsync(sessionId, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IWebSocketServerExample37
{
    public static System.Threading.Tasks.Task CloseSessionAsync(
        InduLink.Web.WebSockets.IWebSocketServer target,
        string sessionId,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.CloseSessionAsync(sessionId, cancellationToken);
    }
}
```

</details>

### SendBinaryAsync · 38

向对端发送一条二进制消息。

`Task SendBinaryAsync(string sessionId, byte[] payload, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/IWebSocketServer.cs#L18)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `sessionId` | `string` | 当前有效的会话标识 |
| `payload` | `byte[]` | 本次传输的负载 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.SendBinaryAsync(sessionId, payload, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IWebSocketServerExample38
{
    public static System.Threading.Tasks.Task SendBinaryAsync(
        InduLink.Web.WebSockets.IWebSocketServer target,
        string sessionId,
        byte[] payload,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendBinaryAsync(sessionId, payload, cancellationToken);
    }
}
```

</details>

### SendTextAsync · 39

向对端发送一条文本消息。

`Task SendTextAsync(string sessionId, string text, CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/IWebSocketServer.cs#L17)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `sessionId` | `string` | 当前有效的会话标识 |
| `text` | `string` | 输入文本 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.SendTextAsync(sessionId, text, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IWebSocketServerExample39
{
    public static System.Threading.Tasks.Task SendTextAsync(
        InduLink.Web.WebSockets.IWebSocketServer target,
        string sessionId,
        string text,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendTextAsync(sessionId, text, cancellationToken);
    }
}
```

</details>

### StartAsync · 40

启动服务或后台处理，停止前不要重复启动。

`Task StartAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/IWebSocketServer.cs#L15)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IWebSocketServerExample40
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Web.WebSockets.IWebSocketServer target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 41

请求停止并等待本次清理完成。

`Task StopAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Web/WebSockets/IWebSocketServer.cs#L16)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IWebSocketServerExample41
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Web.WebSockets.IWebSocketServer target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## WebSocketMessageTooLargeException

命名空间 `InduLink.Web.WebSockets`。

### WebSocketMessageTooLargeException 构造函数 · 42

创建 WebSocketMessageTooLargeException 以保留失败原因，供上层区分故障类型。

`WebSocketMessageTooLargeException(int limit)` · [源码](../../InduLink.Web/WebSockets/WebSocketMessageTooLargeException.cs#L7)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `limit` | `int` | 允许的最大字节数 |

**返回**　返回新建的 `InduLink.Web.WebSockets.WebSocketMessageTooLargeException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new WebSocketMessageTooLargeException(limit);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class WebSocketMessageTooLargeExceptionExample42
{
    public static InduLink.Web.WebSockets.WebSocketMessageTooLargeException CreateWebSocketMessageTooLargeException(
        int limit)
    {
        return new InduLink.Web.WebSockets.WebSocketMessageTooLargeException(limit);
    }
}
```

</details>
