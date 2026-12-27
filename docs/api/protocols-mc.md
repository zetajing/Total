# InduLink.Protocols.Mc 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../protocol-console.md#mitsubishi-mc-3e) · [异常处理](troubleshooting.md)

引用 `InduLink.Protocols.Mc`。下面按声明类型列出 8 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [McAddress](#mcaddress) · 2 项
- [McAddressParser](#mcaddressparser) · 2 项
- [MitsubishiMcClient](#mitsubishimcclient) · 4 项

## McAddress

命名空间 `InduLink.Protocols.Mc`。

### McAddress 构造函数 · 1

创建 McAddress 实例，按下表提供初始化数据。

`McAddress(McDeviceType deviceType, int index, bool isBitDevice, string normalized = null, string original = null)` · [源码](../../InduLink.Protocols.Mc/Mc/MitsubishiMcClient.cs#L71)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceType` | `InduLink.Protocols.Mc.McDeviceType` | 设备区代号 |
| `index` | `int` | 设备区内的索引 |
| `isBitDevice` | `bool` | 标记 isBitDevice 是否成立，依据实际能力或当前状态提供 |
| `normalized` | `string` | 解析后的规范地址 |
| `original` | `string` | 输入的原始地址 |

**返回**　返回新建的 `InduLink.Protocols.Mc.McAddress` 实例。

**直接调用**　`var result = new McAddress(deviceType, index, isBitDevice, normalized, original);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class McAddressExample1
{
    public static InduLink.Protocols.Mc.McAddress CreateMcAddress(
        InduLink.Protocols.Mc.McDeviceType deviceType,
        int index,
        bool isBitDevice,
        string normalized,
        string original)
    {
        return new InduLink.Protocols.Mc.McAddress(deviceType, index, isBitDevice, normalized, original);
    }
}
```

</details>

### ToString · 2

返回当前对象的文本表示。

`string ToString()` · [源码](../../InduLink.Protocols.Mc/Mc/MitsubishiMcClient.cs#L91)

无需传入参数。

**返回**　返回 `string`。

**直接调用**　`var result = target.ToString();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class McAddressExample2
{
    public static string GetText(
        InduLink.Protocols.Mc.McAddress target)
    {
        return target.ToString();
    }
}
```

</details>

## McAddressParser

命名空间 `InduLink.Protocols.Mc`。

### Parse · 3

将地址或配置文本解析成内部对象。

`object Parse(string address)` · [源码](../../InduLink.Protocols.Mc/Mc/MitsubishiMcClient.cs#L103)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回 `object`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

**直接调用**　`var result = target.Parse(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class McAddressParserExample3
{
    public static object Parse(
        InduLink.Protocols.Mc.McAddressParser target,
        string address)
    {
        return target.Parse(address);
    }
}
```

</details>

### ParseTyped · 4

按当前协议解析地址并返回强类型地址对象，不访问设备。

`McAddress ParseTyped(string address)` · [源码](../../InduLink.Protocols.Mc/Mc/MitsubishiMcClient.cs#L113)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回 `InduLink.Protocols.Mc.McAddress`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `Exceptions.InduLinkAddressParseException`。

**直接调用**　`var result = target.ParseTyped(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class McAddressParserExample4
{
    public static InduLink.Protocols.Mc.McAddress ParseTyped(
        InduLink.Protocols.Mc.McAddressParser target,
        string address)
    {
        return target.ParseTyped(address);
    }
}
```

</details>

## MitsubishiMcClient

命名空间 `InduLink.Protocols.Mc`。

### MitsubishiMcClient 构造函数 · 5

用给定参数构造 MitsubishiMcClient，调用方负责管理实例的生命周期。

`MitsubishiMcClient(MitsubishiMcClientOptions options, IInduLinkLogger logger = null, IPollingScheduler pollingScheduler = null, McAddressParser parser = null)` · [源码](../../InduLink.Protocols.Mc/Mc/MitsubishiMcClient.cs#L182)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Protocols.Mc.MitsubishiMcClientOptions` | 本次操作的配置，见参数类型定义 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |
| `pollingScheduler` | `InduLink.Abstractions.IPollingScheduler` | 调度订阅的轮询器 |
| `parser` | `InduLink.Protocols.Mc.McAddressParser` | 地址解析器 |

**返回**　返回新建的 `InduLink.Protocols.Mc.MitsubishiMcClient` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new MitsubishiMcClient(options, logger, pollingScheduler, parser);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MitsubishiMcClientExample5
{
    public static InduLink.Protocols.Mc.MitsubishiMcClient CreateMitsubishiMcClient(
        InduLink.Protocols.Mc.MitsubishiMcClientOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger,
        InduLink.Abstractions.IPollingScheduler pollingScheduler,
        InduLink.Protocols.Mc.McAddressParser parser)
    {
        return new InduLink.Protocols.Mc.MitsubishiMcClient(options, logger, pollingScheduler, parser);
    }
}
```

</details>

### Create · 6

使用常用参数快速创建 Mitsubishi MC 客户端；高级配置仍可使用 Options 构造函数。

`static MitsubishiMcClient Create(string host, int port = 5000, string deviceId = null, IInduLinkLogger logger = null)` · [源码](../../InduLink.Protocols.Mc/Mc/MitsubishiMcClient.cs#L165)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `host` | `string` | 目标主机名或 IP |
| `port` | `int` | 服务端口 |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回 `InduLink.Protocols.Mc.MitsubishiMcClient`。

**直接调用**　`var result = MitsubishiMcClient.Create(host, port, deviceId, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MitsubishiMcClientExample6
{
    public static InduLink.Protocols.Mc.MitsubishiMcClient Create(
        string host,
        int port,
        string deviceId,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return InduLink.Protocols.Mc.MitsubishiMcClient.Create(host, port, deviceId, logger);
    }
}
```

</details>

### PlanRead · 7

计算读取分组和拆包计划，不执行通信。

`BatchSplitPlan PlanRead(IReadOnlyCollection<ReadRequest> requests, BatchReadOptions options, ProtocolCapabilities capabilities)` · [源码](../../InduLink.Protocols.Mc/Mc/MitsubishiMcClient.cs#L231)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `requests` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest>` | 本批请求，保留业务顺序 |
| `options` | `InduLink.Abstractions.BatchReadOptions` | 本次操作的配置，见参数类型定义 |
| `capabilities` | `InduLink.Abstractions.ProtocolCapabilities` | 设备协议能力和限制 |

**返回**　返回 `InduLink.Abstractions.BatchSplitPlan`。

**注意**　分组计划不能替代协议应答，实际执行还受协议限制。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = target.PlanRead(requests, options, capabilities);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MitsubishiMcClientExample7
{
    public static InduLink.Abstractions.BatchSplitPlan PlanRead(
        InduLink.Protocols.Mc.MitsubishiMcClient target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest> requests,
        InduLink.Abstractions.BatchReadOptions options,
        InduLink.Abstractions.ProtocolCapabilities capabilities)
    {
        return target.PlanRead(requests, options, capabilities);
    }
}
```

</details>

### PlanWrite · 8

计算写入分组和拆包计划，不执行写入。

`BatchSplitPlan PlanWrite(IReadOnlyCollection<WriteRequest> requests, BatchWriteOptions options, ProtocolCapabilities capabilities)` · [源码](../../InduLink.Protocols.Mc/Mc/MitsubishiMcClient.cs#L251)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `requests` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.WriteRequest>` | 本批请求，保留业务顺序 |
| `options` | `InduLink.Abstractions.BatchWriteOptions` | 本次操作的配置，见参数类型定义 |
| `capabilities` | `InduLink.Abstractions.ProtocolCapabilities` | 设备协议能力和限制 |

**返回**　返回 `InduLink.Abstractions.BatchSplitPlan`。

**注意**　分组计划不能替代协议应答，实际执行还受协议限制。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = target.PlanWrite(requests, options, capabilities);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MitsubishiMcClientExample8
{
    public static InduLink.Abstractions.BatchSplitPlan PlanWrite(
        InduLink.Protocols.Mc.MitsubishiMcClient target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.WriteRequest> requests,
        InduLink.Abstractions.BatchWriteOptions options,
        InduLink.Abstractions.ProtocolCapabilities capabilities)
    {
        return target.PlanWrite(requests, options, capabilities);
    }
}
```

</details>
