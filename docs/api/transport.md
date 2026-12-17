# InduLink.Transport 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../sdk-recipes.md#socket-收发) · [异常处理](troubleshooting.md)

引用 `InduLink.Transport`。下面按声明类型列出 41 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [DelimiterMessageFramer](#delimitermessageframer) · 3 项
- [FixedLengthMessageFramer](#fixedlengthmessageframer) · 3 项
- [FramedTcpClient](#framedtcpclient) · 6 项
- [IStreamingTransportClient](#istreamingtransportclient) · 1 项
- [ITcpMessageFramer](#itcpmessageframer) · 2 项
- [ITransportClient](#itransportclient) · 4 项
- [ITransportServer](#itransportserver) · 2 项
- [LengthPrefixMessageFramer](#lengthprefixmessageframer) · 3 项
- [TcpTransportClient](#tcptransportclient) · 7 项
- [TcpTransportServer](#tcptransportserver) · 4 项
- [TcpTransportSession](#tcptransportsession) · 4 项
- [TransportDataReceivedEventArgs](#transportdatareceivedeventargs) · 1 项
- [TransportSessionEventArgs](#transportsessioneventargs) · 1 项

## DelimiterMessageFramer

命名空间 `InduLink.Transport`。

### DelimiterMessageFramer 构造函数 · 1

创建 DelimiterMessageFramer 实例，按下表提供初始化数据。

`DelimiterMessageFramer(byte[] delimiter, int maximumFrameLength = 1024 * 1024)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L63)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `delimiter` | `byte[]` | 结束符字节序列 |
| `maximumFrameLength` | `int` | 帧长上限，单位字节 |

**返回**　返回新建的 `InduLink.Transport.DelimiterMessageFramer` 实例。

声明或方法体中可见的异常包括 `ArgumentException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new DelimiterMessageFramer(delimiter, maximumFrameLength);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class DelimiterMessageFramerExample1
{
    public static InduLink.Transport.DelimiterMessageFramer CreateDelimiterMessageFramer(
        byte[] delimiter,
        int maximumFrameLength)
    {
        return new InduLink.Transport.DelimiterMessageFramer(delimiter, maximumFrameLength);
    }
}
```

</details>

### Encode · 2

将业务值编码为传输格式。

`byte[] Encode(byte[] payload)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L71)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `payload` | `byte[]` | 本次传输的负载 |

**返回**　返回 `byte[]`。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`var result = target.Encode(payload);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class DelimiterMessageFramerExample2
{
    public static byte[] Encode(
        InduLink.Transport.DelimiterMessageFramer target,
        byte[] payload)
    {
        return target.Encode(payload);
    }
}
```

</details>

### TryExtractFrame · 3

从接收缓存提取一帧，保留尚未完成的尾部字节。

`bool TryExtractFrame(IList<byte> buffer, out byte[] payload)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L80)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `buffer` | `System.Collections.Generic.IList<byte>` | 本会话尚未处理的字节 |
| `payload` | `out byte[]` | 提取成功后的完整正文，失败时等待更多字节 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

声明或方法体中可见的异常包括 `InduLinkProtocolException`。

**直接调用**　`var result = target.TryExtractFrame(buffer, out payload);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class DelimiterMessageFramerExample3
{
    public static bool TryExtractFrame(
        InduLink.Transport.DelimiterMessageFramer target,
        System.Collections.Generic.IList<byte> buffer,
        out byte[] payload)
    {
        return target.TryExtractFrame(buffer, out payload);
    }
}
```

</details>

## FixedLengthMessageFramer

命名空间 `InduLink.Transport`。

### FixedLengthMessageFramer 构造函数 · 4

创建 FixedLengthMessageFramer 实例，按下表提供初始化数据。

`FixedLengthMessageFramer(int frameLength)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L21)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `frameLength` | `int` | 每帧字节数 |

**返回**　返回新建的 `InduLink.Transport.FixedLengthMessageFramer` 实例。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`。

**直接调用**　`var result = new FixedLengthMessageFramer(frameLength);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FixedLengthMessageFramerExample4
{
    public static InduLink.Transport.FixedLengthMessageFramer CreateFixedLengthMessageFramer(
        int frameLength)
    {
        return new InduLink.Transport.FixedLengthMessageFramer(frameLength);
    }
}
```

</details>

### Encode · 5

将业务值编码为传输格式。

`byte[] Encode(byte[] payload)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L27)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `payload` | `byte[]` | 本次传输的负载 |

**返回**　返回 `byte[]`。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`var result = target.Encode(payload);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FixedLengthMessageFramerExample5
{
    public static byte[] Encode(
        InduLink.Transport.FixedLengthMessageFramer target,
        byte[] payload)
    {
        return target.Encode(payload);
    }
}
```

</details>

### TryExtractFrame · 6

从接收缓存提取一帧，保留尚未完成的尾部字节。

`bool TryExtractFrame(IList<byte> buffer, out byte[] payload)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L33)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `buffer` | `System.Collections.Generic.IList<byte>` | 本会话尚未处理的字节 |
| `payload` | `out byte[]` | 提取成功后的完整正文，失败时等待更多字节 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**直接调用**　`var result = target.TryExtractFrame(buffer, out payload);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FixedLengthMessageFramerExample6
{
    public static bool TryExtractFrame(
        InduLink.Transport.FixedLengthMessageFramer target,
        System.Collections.Generic.IList<byte> buffer,
        out byte[] payload)
    {
        return target.TryExtractFrame(buffer, out payload);
    }
}
```

</details>

## FramedTcpClient

命名空间 `InduLink.Transport`。

### FramedTcpClient 构造函数 · 7

用给定参数构造 FramedTcpClient，调用方负责管理实例的生命周期。

`FramedTcpClient(TcpTransportOptions options, ITcpMessageFramer framer)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L147)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Transport.TcpTransportOptions` | 本次操作的配置，见参数类型定义 |
| `framer` | `InduLink.Transport.ITcpMessageFramer` | 协议的帧边界规则 |

**返回**　返回新建的 `InduLink.Transport.FramedTcpClient` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new FramedTcpClient(options, framer);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FramedTcpClientExample7
{
    public static InduLink.Transport.FramedTcpClient CreateFramedTcpClient(
        InduLink.Transport.TcpTransportOptions options,
        InduLink.Transport.ITcpMessageFramer framer)
    {
        return new InduLink.Transport.FramedTcpClient(options, framer);
    }
}
```

</details>

### ConnectAsync · 8

建立连接。等待成功后再发起读写。

`Task ConnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L155)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.ConnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FramedTcpClientExample8
{
    public static System.Threading.Tasks.Task ConnectAsync(
        InduLink.Transport.FramedTcpClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ConnectAsync(cancellationToken);
    }
}
```

</details>

### DisconnectAsync · 9

主动断开连接，停止使用原会话的数据。

`Task DisconnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L162)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisconnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FramedTcpClientExample9
{
    public static System.Threading.Tasks.Task DisconnectAsync(
        InduLink.Transport.FramedTcpClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DisconnectAsync(cancellationToken);
    }
}
```

</details>

### Dispose · 10

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L293)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FramedTcpClientExample10
{
    public static void DisposeTarget(
        InduLink.Transport.FramedTcpClient target)
    {
        target.Dispose();
    }
}
```

</details>

### ReceiveFrameAsync · 11

等待并取出一帧完整正文。

`Task<byte[]> ReceiveFrameAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L171)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `byte[]`。

**注意**　限制帧长和等待时间，断开时清理原会话的残留数据。

声明或方法体中可见的异常包括 `ObjectDisposedException`。

**直接调用**　`var result = await target.ReceiveFrameAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FramedTcpClientExample11
{
    public static System.Threading.Tasks.Task<byte[]> ReceiveFrameAsync(
        InduLink.Transport.FramedTcpClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReceiveFrameAsync(cancellationToken);
    }
}
```

</details>

### SendFrameAsync · 12

对正文执行分帧编码后发送，避免手动重复加帧头。

`Task SendFrameAsync(byte[] payload, CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L169)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `payload` | `byte[]` | 本次传输的负载 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.SendFrameAsync(payload, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FramedTcpClientExample12
{
    public static System.Threading.Tasks.Task SendFrameAsync(
        InduLink.Transport.FramedTcpClient target,
        byte[] payload,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendFrameAsync(payload, cancellationToken);
    }
}
```

</details>

## IStreamingTransportClient

命名空间 `InduLink.Transport`。

### ReceiveAsync · 13

异步接收当前 TCP 流中的一批数据。该方法在至少收到一个字节后返回， 返回长度不超过 maxLength；TCP 不保证一次调用对应一个完整业务报文。

`Task<byte[]> ReceiveAsync(int maxLength, CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TransportAbstractions.cs#L106)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `maxLength` | `int` | 本次最多接收的字节数 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `byte[]`。

**注意**　限制帧长和等待时间，断开时清理原会话的残留数据。

**直接调用**　`var result = await target.ReceiveAsync(maxLength, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IStreamingTransportClientExample13
{
    public static System.Threading.Tasks.Task<byte[]> ReceiveAsync(
        InduLink.Transport.IStreamingTransportClient target,
        int maxLength,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReceiveAsync(maxLength, cancellationToken);
    }
}
```

</details>

## ITcpMessageFramer

命名空间 `InduLink.Transport`。

### Encode · 14

将业务值编码为传输格式。

`byte[] Encode(byte[] payload)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L13)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `payload` | `byte[]` | 本次传输的负载 |

**返回**　返回 `byte[]`。

**直接调用**　`var result = target.Encode(payload);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ITcpMessageFramerExample14
{
    public static byte[] Encode(
        InduLink.Transport.ITcpMessageFramer target,
        byte[] payload)
    {
        return target.Encode(payload);
    }
}
```

</details>

### TryExtractFrame · 15

从接收缓存提取一帧，保留尚未完成的尾部字节。

`bool TryExtractFrame(IList<byte> buffer, out byte[] payload)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L14)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `buffer` | `System.Collections.Generic.IList<byte>` | 本会话尚未处理的字节 |
| `payload` | `out byte[]` | 提取成功后的完整正文，失败时等待更多字节 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**直接调用**　`var result = target.TryExtractFrame(buffer, out payload);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ITcpMessageFramerExample15
{
    public static bool TryExtractFrame(
        InduLink.Transport.ITcpMessageFramer target,
        System.Collections.Generic.IList<byte> buffer,
        out byte[] payload)
    {
        return target.TryExtractFrame(buffer, out payload);
    }
}
```

</details>

## ITransportClient

命名空间 `InduLink.Transport`。

### ConnectAsync · 16

异步连接到远程端点。

`Task ConnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TransportAbstractions.cs#L70)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消连接操作的取消令牌。 |

**返回**　表示异步连接操作的任务。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.ConnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ITransportClientExample16
{
    public static System.Threading.Tasks.Task ConnectAsync(
        InduLink.Transport.ITransportClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ConnectAsync(cancellationToken);
    }
}
```

</details>

### DisconnectAsync · 17

异步断开与远程端点的连接。

`Task DisconnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TransportAbstractions.cs#L77)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消断开操作的取消令牌。 |

**返回**　表示异步断开操作的任务。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisconnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ITransportClientExample17
{
    public static System.Threading.Tasks.Task DisconnectAsync(
        InduLink.Transport.ITransportClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DisconnectAsync(cancellationToken);
    }
}
```

</details>

### ReceiveExactAsync · 18

异步从远程端点接收指定长度的数据。

`Task<byte[]> ReceiveExactAsync(int length, CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TransportAbstractions.cs#L93)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `length` | `int` | 要接收的确切字节数。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消接收操作的取消令牌。 |

**返回**　表示异步接收操作的任务，结果包含接收到的字节数组。

**注意**　限制帧长和等待时间，断开时清理原会话的残留数据。

**直接调用**　`var result = await target.ReceiveExactAsync(length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ITransportClientExample18
{
    public static System.Threading.Tasks.Task<byte[]> ReceiveExactAsync(
        InduLink.Transport.ITransportClient target,
        int length,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReceiveExactAsync(length, cancellationToken);
    }
}
```

</details>

### SendAsync · 19

异步向远程端点发送数据负载。

`Task SendAsync(byte[] payload, CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TransportAbstractions.cs#L85)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `payload` | `byte[]` | 要发送的二进制数据负载。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消发送操作的取消令牌。 |

**返回**　表示异步发送操作的任务。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.SendAsync(payload, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ITransportClientExample19
{
    public static System.Threading.Tasks.Task SendAsync(
        InduLink.Transport.ITransportClient target,
        byte[] payload,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendAsync(payload, cancellationToken);
    }
}
```

</details>

## ITransportServer

命名空间 `InduLink.Transport`。

### StartAsync · 20

异步启动服务器，开始监听并接受客户端连接。

`Task StartAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TransportAbstractions.cs#L139)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消启动操作的取消令牌。 |

**返回**　表示异步启动操作的任务。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ITransportServerExample20
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Transport.ITransportServer target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 21

异步停止服务器，关闭监听并释放所有客户端会话资源。

`Task StopAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TransportAbstractions.cs#L146)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消停止操作的取消令牌。 |

**返回**　表示异步停止操作的任务。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ITransportServerExample21
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Transport.ITransportServer target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## LengthPrefixMessageFramer

命名空间 `InduLink.Transport`。

### LengthPrefixMessageFramer 构造函数 · 22

创建 LengthPrefixMessageFramer 实例，按下表提供初始化数据。

`LengthPrefixMessageFramer(int prefixLength, int maximumFrameLength = 1024 * 1024)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L103)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `prefixLength` | `int` | 长度头字节数，支持 2 或 4 |
| `maximumFrameLength` | `int` | 帧长上限，单位字节 |

**返回**　返回新建的 `InduLink.Transport.LengthPrefixMessageFramer` 实例。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`。

**直接调用**　`var result = new LengthPrefixMessageFramer(prefixLength, maximumFrameLength);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class LengthPrefixMessageFramerExample22
{
    public static InduLink.Transport.LengthPrefixMessageFramer CreateLengthPrefixMessageFramer(
        int prefixLength,
        int maximumFrameLength)
    {
        return new InduLink.Transport.LengthPrefixMessageFramer(prefixLength, maximumFrameLength);
    }
}
```

</details>

### Encode · 23

将业务值编码为传输格式。

`byte[] Encode(byte[] payload)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L111)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `payload` | `byte[]` | 本次传输的负载 |

**返回**　返回 `byte[]`。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`var result = target.Encode(payload);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class LengthPrefixMessageFramerExample23
{
    public static byte[] Encode(
        InduLink.Transport.LengthPrefixMessageFramer target,
        byte[] payload)
    {
        return target.Encode(payload);
    }
}
```

</details>

### TryExtractFrame · 24

从接收缓存提取一帧，保留尚未完成的尾部字节。

`bool TryExtractFrame(IList<byte> buffer, out byte[] payload)` · [源码](../../InduLink.Transport/Transport/TcpMessageFraming.cs#L121)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `buffer` | `System.Collections.Generic.IList<byte>` | 本会话尚未处理的字节 |
| `payload` | `out byte[]` | 提取成功后的完整正文，失败时等待更多字节 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

声明或方法体中可见的异常包括 `InduLinkProtocolException`。

**直接调用**　`var result = target.TryExtractFrame(buffer, out payload);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class LengthPrefixMessageFramerExample24
{
    public static bool TryExtractFrame(
        InduLink.Transport.LengthPrefixMessageFramer target,
        System.Collections.Generic.IList<byte> buffer,
        out byte[] payload)
    {
        return target.TryExtractFrame(buffer, out payload);
    }
}
```

</details>

## TcpTransportClient

命名空间 `InduLink.Transport`。

### TcpTransportClient 构造函数 · 25

用给定参数构造 TcpTransportClient，调用方负责管理实例的生命周期。

`TcpTransportClient(TcpTransportOptions options)` · [源码](../../InduLink.Transport/Transport/TcpTransportClient.cs#L24)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Transport.TcpTransportOptions` | 本次操作的配置，见参数类型定义 |

**返回**　返回新建的 `InduLink.Transport.TcpTransportClient` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new TcpTransportClient(options);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportClientExample25
{
    public static InduLink.Transport.TcpTransportClient CreateTcpTransportClient(
        InduLink.Transport.TcpTransportOptions options)
    {
        return new InduLink.Transport.TcpTransportClient(options);
    }
}
```

</details>

### ConnectAsync · 26

建立连接。等待成功后再发起读写。

`Task ConnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TcpTransportClient.cs#L58)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

声明或方法体中可见的异常包括 `InduLinkTimeoutException`、`InduLinkConnectionException`、`ObjectDisposedException`。

**直接调用**　`await target.ConnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportClientExample26
{
    public static System.Threading.Tasks.Task ConnectAsync(
        InduLink.Transport.TcpTransportClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ConnectAsync(cancellationToken);
    }
}
```

</details>

### DisconnectAsync · 27

主动断开连接，停止使用原会话的数据。

`Task DisconnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TcpTransportClient.cs#L120)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisconnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportClientExample27
{
    public static System.Threading.Tasks.Task DisconnectAsync(
        InduLink.Transport.TcpTransportClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DisconnectAsync(cancellationToken);
    }
}
```

</details>

### Dispose · 28

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Transport/Transport/TcpTransportClient.cs#L364)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportClientExample28
{
    public static void DisposeTarget(
        InduLink.Transport.TcpTransportClient target)
    {
        target.Dispose();
    }
}
```

</details>

### ReceiveAsync · 29

读取当前可用的一段数据，可能只有半帧。

`Task<byte[]> ReceiveAsync(int maxLength, CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TcpTransportClient.cs#L237)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `maxLength` | `int` | 本次最多接收的字节数 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `byte[]`。

**注意**　限制帧长和等待时间，断开时清理原会话的残留数据。

**直接调用**　`var result = await target.ReceiveAsync(maxLength, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportClientExample29
{
    public static System.Threading.Tasks.Task<byte[]> ReceiveAsync(
        InduLink.Transport.TcpTransportClient target,
        int maxLength,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReceiveAsync(maxLength, cancellationToken);
    }
}
```

</details>

### ReceiveExactAsync · 30

等待指定数量字节，长度需提前校验。

`Task<byte[]> ReceiveExactAsync(int length, CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TcpTransportClient.cs#L174)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `length` | `int` | 按协议和类型指定长度，注意字节与元素的区别 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `byte[]`。

**注意**　限制帧长和等待时间，断开时清理原会话的残留数据。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`、`InduLinkTimeoutException`、`InduLinkConnectionException`。

**直接调用**　`var result = await target.ReceiveExactAsync(length, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportClientExample30
{
    public static System.Threading.Tasks.Task<byte[]> ReceiveExactAsync(
        InduLink.Transport.TcpTransportClient target,
        int length,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReceiveExactAsync(length, cancellationToken);
    }
}
```

</details>

### SendAsync · 31

发送请求并等待当前发送操作完成。

`Task SendAsync(byte[] payload, CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TcpTransportClient.cs#L135)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `payload` | `byte[]` | 本次传输的负载 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await target.SendAsync(payload, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportClientExample31
{
    public static System.Threading.Tasks.Task SendAsync(
        InduLink.Transport.TcpTransportClient target,
        byte[] payload,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendAsync(payload, cancellationToken);
    }
}
```

</details>

## TcpTransportServer

命名空间 `InduLink.Transport`。

### TcpTransportServer 构造函数 · 32

使用指定的 IP 地址和端口号初始化 TcpTransportServer 类的新实例。

`TcpTransportServer(IPAddress address, int port, TimeSpan? shutdownTimeout = null)` · [源码](../../InduLink.Transport/Transport/TcpTransportServer.cs#L58)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `System.Net.IPAddress` | 本机绑定的 IP 地址，回环示例用 IPAddress.Loopback |
| `port` | `int` | 服务器监听的端口号。 |
| `shutdownTimeout` | `System.TimeSpan?` | 停止时等待会话回调排空的最长时间。 |

**返回**　返回新建的 `InduLink.Transport.TcpTransportServer` 实例。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`。

**直接调用**　`var result = new TcpTransportServer(address, port, shutdownTimeout);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportServerExample32
{
    public static InduLink.Transport.TcpTransportServer CreateTcpTransportServer(
        System.Net.IPAddress address,
        int port,
        System.TimeSpan? shutdownTimeout)
    {
        return new InduLink.Transport.TcpTransportServer(address, port, shutdownTimeout);
    }
}
```

</details>

### Dispose · 33

释放服务器使用的所有资源。停止服务器运行并释放取消令牌源。

`void Dispose()` · [源码](../../InduLink.Transport/Transport/TcpTransportServer.cs#L363)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportServerExample33
{
    public static void DisposeTarget(
        InduLink.Transport.TcpTransportServer target)
    {
        target.Dispose();
    }
}
```

</details>

### StartAsync · 34

异步启动服务器。初始化 TCP 监听器并开始接受客户端连接。如果服务器已在运行，则直接返回。

`Task StartAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TcpTransportServer.cs#L101)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消启动操作的取消令牌。服务器内部会创建链接的取消令牌源。 |

**返回**　表示异步启动操作的任务。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

声明或方法体中可见的异常包括 `InvalidOperationException`。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportServerExample34
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Transport.TcpTransportServer target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 35

异步停止服务器。取消所有正在进行的操作，停止 TCP 监听器，释放所有客户端会话资源并清空会话集合。

`Task StopAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TcpTransportServer.cs#L154)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消停止操作的取消令牌。 |

**返回**　表示异步停止操作的任务。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportServerExample35
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Transport.TcpTransportServer target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## TcpTransportSession

命名空间 `InduLink.Transport`。

### TcpTransportSession 构造函数 · 36

使用指定的 TCP 客户端初始化 TcpTransportSession 类的新实例。 自动获取网络流并生成唯一的会话标识符。

`TcpTransportSession(TcpClient client)` · [源码](../../InduLink.Transport/Transport/TcpTransportSession.cs#L41)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `System.Net.Sockets.TcpClient` | 服务端接受的 TCP 客户端连接 |

**返回**　返回新建的 `InduLink.Transport.TcpTransportSession` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new TcpTransportSession(client);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportSessionExample36
{
    public static InduLink.Transport.TcpTransportSession CreateTcpTransportSession(
        System.Net.Sockets.TcpClient client)
    {
        return new InduLink.Transport.TcpTransportSession(client);
    }
}
```

</details>

### Dispose · 37

释放会话使用的所有资源。取消接收循环，依次释放网络流和 TCP 客户端，最后释放取消令牌源。 每个资源的释放都包含异常保护，确保一个资源的释放失败不会影响其他资源的释放。

`void Dispose()` · [源码](../../InduLink.Transport/Transport/TcpTransportSession.cs#L149)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportSessionExample37
{
    public static void DisposeTarget(
        InduLink.Transport.TcpTransportSession target)
    {
        target.Dispose();
    }
}
```

</details>

### SendAsync · 38

异步向对端发送数据负载。将数据写入网络流并刷新缓冲区。

`Task SendAsync(byte[] payload, CancellationToken cancellationToken)` · [源码](../../InduLink.Transport/Transport/TcpTransportSession.cs#L94)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `payload` | `byte[]` | 要发送的二进制数据负载。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 用于取消发送操作的取消令牌。 |

**返回**　表示异步发送操作的任务。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ObjectDisposedException`。

**直接调用**　`await target.SendAsync(payload, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportSessionExample38
{
    public static System.Threading.Tasks.Task SendAsync(
        InduLink.Transport.TcpTransportSession target,
        byte[] payload,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SendAsync(payload, cancellationToken);
    }
}
```

</details>

### Start · 39

启动会话的数据接收循环。在后台任务中持续读取网络流中的数据并触发 DataReceived 事件。

`void Start()` · [源码](../../InduLink.Transport/Transport/TcpTransportSession.cs#L78)

无需传入参数。

**返回**　同步执行，无返回值。

**直接调用**　`target.Start();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TcpTransportSessionExample39
{
    public static void Start(
        InduLink.Transport.TcpTransportSession target)
    {
        target.Start();
    }
}
```

</details>

## TransportDataReceivedEventArgs

命名空间 `InduLink.Transport`。

### TransportDataReceivedEventArgs 构造函数 · 40

使用指定的会话和负载数据初始化 TransportDataReceivedEventArgs 类的新实例。

`TransportDataReceivedEventArgs(TcpTransportSession session, byte[] payload)` · [源码](../../InduLink.Transport/Transport/TransportAbstractions.cs#L186)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `session` | `InduLink.Transport.TcpTransportSession` | 发送数据的传输会话。 |
| `payload` | `byte[]` | 接收到的二进制数据负载。 |

**返回**　返回新建的 `InduLink.Transport.TransportDataReceivedEventArgs` 实例。

**直接调用**　`var result = new TransportDataReceivedEventArgs(session, payload);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TransportDataReceivedEventArgsExample40
{
    public static InduLink.Transport.TransportDataReceivedEventArgs CreateTransportDataReceivedEventArgs(
        InduLink.Transport.TcpTransportSession session,
        byte[] payload)
    {
        return new InduLink.Transport.TransportDataReceivedEventArgs(session, payload);
    }
}
```

</details>

## TransportSessionEventArgs

命名空间 `InduLink.Transport`。

### TransportSessionEventArgs 构造函数 · 41

使用指定的会话实例初始化 TransportSessionEventArgs 类的新实例。

`TransportSessionEventArgs(TcpTransportSession session)` · [源码](../../InduLink.Transport/Transport/TransportAbstractions.cs#L165)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `session` | `InduLink.Transport.TcpTransportSession` | 与此事件关联的 TCP 传输会话。 |

**返回**　返回新建的 `InduLink.Transport.TransportSessionEventArgs` 实例。

**直接调用**　`var result = new TransportSessionEventArgs(session);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TransportSessionEventArgsExample41
{
    public static InduLink.Transport.TransportSessionEventArgs CreateTransportSessionEventArgs(
        InduLink.Transport.TcpTransportSession session)
    {
        return new InduLink.Transport.TransportSessionEventArgs(session);
    }
}
```

</details>
