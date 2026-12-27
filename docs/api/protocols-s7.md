# InduLink.Protocols.S7 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../protocol-console.md#siemens-s7) · [异常处理](troubleshooting.md)

引用 `InduLink.Protocols.S7`。下面按声明类型列出 16 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [S7Address](#s7address) · 2 项
- [S7AddressParser](#s7addressparser) · 2 项
- [SiemensS7Client](#siemenss7client) · 12 项

## S7Address

命名空间 `InduLink.Protocols.S7`。

### S7Address 构造函数 · 1

创建 S7Address 实例，按下表提供初始化数据。

`S7Address(S7Area area, int dbNumber, int byteOffset, int bitOffset, string normalized, string original = null)` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Addressing.cs#L18)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `area` | `InduLink.Protocols.S7.S7Area` | 设备存储区 |
| `dbNumber` | `int` | DB 块号，DB1 填 1 |
| `byteOffset` | `int` | 字节偏移 |
| `bitOffset` | `int` | 字节内位偏移 |
| `normalized` | `string` | 解析后的规范地址 |
| `original` | `string` | 输入的原始地址 |

**返回**　返回新建的 `InduLink.Protocols.S7.S7Address` 实例。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`var result = new S7Address(area, dbNumber, byteOffset, bitOffset, normalized, original);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class S7AddressExample1
{
    public static InduLink.Protocols.S7.S7Address CreateS7Address(
        InduLink.Protocols.S7.S7Area area,
        int dbNumber,
        int byteOffset,
        int bitOffset,
        string normalized,
        string original)
    {
        return new InduLink.Protocols.S7.S7Address(area, dbNumber, byteOffset, bitOffset, normalized, original);
    }
}
```

</details>

### ToString · 2

返回当前对象的文本表示。

`string ToString()` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Addressing.cs#L41)

无需传入参数。

**返回**　返回 `string`。

**直接调用**　`var result = target.ToString();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class S7AddressExample2
{
    public static string GetText(
        InduLink.Protocols.S7.S7Address target)
    {
        return target.ToString();
    }
}
```

</details>

## S7AddressParser

命名空间 `InduLink.Protocols.S7`。

### Parse · 3

将地址或配置文本解析成内部对象。

`object Parse(string address)` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Addressing.cs#L53)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回 `object`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

**直接调用**　`var result = target.Parse(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class S7AddressParserExample3
{
    public static object Parse(
        InduLink.Protocols.S7.S7AddressParser target,
        string address)
    {
        return target.Parse(address);
    }
}
```

</details>

### ParseTyped · 4

按当前协议解析地址并返回强类型地址对象，不访问设备。

`S7Address ParseTyped(string address)` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Addressing.cs#L56)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回 `InduLink.Protocols.S7.S7Address`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `InduLinkAddressParseException`。

**直接调用**　`var result = target.ParseTyped(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class S7AddressParserExample4
{
    public static InduLink.Protocols.S7.S7Address ParseTyped(
        InduLink.Protocols.S7.S7AddressParser target,
        string address)
    {
        return target.ParseTyped(address);
    }
}
```

</details>

## SiemensS7Client

命名空间 `InduLink.Protocols.S7`。

### SiemensS7Client 构造函数 · 5

用给定参数构造 SiemensS7Client，调用方负责管理实例的生命周期。

`SiemensS7Client(SiemensS7ClientOptions options, IInduLinkLogger logger = null, IPollingScheduler pollingScheduler = null, S7AddressParser parser = null)` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Client.cs#L75)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Protocols.S7.SiemensS7ClientOptions` | 本次操作的配置，见参数类型定义 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |
| `pollingScheduler` | `InduLink.Abstractions.IPollingScheduler` | 调度订阅的轮询器 |
| `parser` | `InduLink.Protocols.S7.S7AddressParser` | 地址解析器 |

**返回**　返回新建的 `InduLink.Protocols.S7.SiemensS7Client` 实例。

**直接调用**　`var result = new SiemensS7Client(options, logger, pollingScheduler, parser);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SiemensS7ClientExample5
{
    public static InduLink.Protocols.S7.SiemensS7Client CreateSiemensS7Client(
        InduLink.Protocols.S7.SiemensS7ClientOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger,
        InduLink.Abstractions.IPollingScheduler pollingScheduler,
        InduLink.Protocols.S7.S7AddressParser parser)
    {
        return new InduLink.Protocols.S7.SiemensS7Client(options, logger, pollingScheduler, parser);
    }
}
```

</details>

### Create · 6

使用常用参数快速创建 Siemens S7 客户端；高级配置仍可使用 Options 构造函数。

`static SiemensS7Client Create(string host, short rack = 0, short slot = 1, CpuType cpuType = CpuType.S71200, string deviceId = null, IInduLinkLogger logger = null)` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Client.cs#L55)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `host` | `string` | 目标主机名或 IP |
| `rack` | `short` | CPU 机架号 |
| `slot` | `short` | CPU 槽号 |
| `cpuType` | `S7.Net.CpuType` | 西门子 CPU 系列 |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回 `InduLink.Protocols.S7.SiemensS7Client`。

**直接调用**　`var result = SiemensS7Client.Create(host, rack, slot, cpuType, deviceId, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SiemensS7ClientExample6
{
    public static InduLink.Protocols.S7.SiemensS7Client Create(
        string host,
        short rack,
        short slot,
        S7.Net.CpuType cpuType,
        string deviceId,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return InduLink.Protocols.S7.SiemensS7Client.Create(host, rack, slot, cpuType, deviceId, logger);
    }
}
```

</details>

### Create1200 · 7

按 Rack 0、Slot 1 创建 S7-1200 客户端，连接由调用方发起。

`static SiemensS7Client Create1200(string host, string device_id = null)` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Client.cs#L43)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `host` | `string` | 目标主机名或 IP |
| `device_id` | `string` | 设备标识，省略时按创建方法生成 |

**返回**　返回 `InduLink.Protocols.S7.SiemensS7Client`。

**直接调用**　`var result = SiemensS7Client.Create1200(host, device_id);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SiemensS7ClientExample7
{
    public static InduLink.Protocols.S7.SiemensS7Client Create1200(
        string host,
        string device_id)
    {
        return InduLink.Protocols.S7.SiemensS7Client.Create1200(host, device_id);
    }
}
```

</details>

### Create1500 · 8

按 Rack 0、Slot 1 创建 S7-1500 客户端，连接由调用方发起。

`static SiemensS7Client Create1500(string host, string device_id = null)` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Client.cs#L49)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `host` | `string` | 目标主机名或 IP |
| `device_id` | `string` | 设备标识，省略时按创建方法生成 |

**返回**　返回 `InduLink.Protocols.S7.SiemensS7Client`。

**直接调用**　`var result = SiemensS7Client.Create1500(host, device_id);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SiemensS7ClientExample8
{
    public static InduLink.Protocols.S7.SiemensS7Client Create1500(
        string host,
        string device_id)
    {
        return InduLink.Protocols.S7.SiemensS7Client.Create1500(host, device_id);
    }
}
```

</details>

### PlanRead · 9

计算读取分组和拆包计划，不执行通信。

`BatchSplitPlan PlanRead(IReadOnlyCollection<ReadRequest> requests, BatchReadOptions options, ProtocolCapabilities capabilities)` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Client.Batch.cs#L12)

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
public static class SiemensS7ClientExample9
{
    public static InduLink.Abstractions.BatchSplitPlan PlanRead(
        InduLink.Protocols.S7.SiemensS7Client target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest> requests,
        InduLink.Abstractions.BatchReadOptions options,
        InduLink.Abstractions.ProtocolCapabilities capabilities)
    {
        return target.PlanRead(requests, options, capabilities);
    }
}
```

</details>

### PlanWrite · 10

计算写入分组和拆包计划，不执行写入。

`BatchSplitPlan PlanWrite(IReadOnlyCollection<WriteRequest> requests, BatchWriteOptions options, ProtocolCapabilities capabilities)` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Client.Batch.cs#L35)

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
public static class SiemensS7ClientExample10
{
    public static InduLink.Abstractions.BatchSplitPlan PlanWrite(
        InduLink.Protocols.S7.SiemensS7Client target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.WriteRequest> requests,
        InduLink.Abstractions.BatchWriteOptions options,
        InduLink.Abstractions.ProtocolCapabilities capabilities)
    {
        return target.PlanWrite(requests, options, capabilities);
    }
}
```

</details>

### ReadDbClassAsync · 11

按现有对象的字段布局读取 DB，修改传入实例并返回读取字节数。

`Task<int> ReadDbClassAsync(object instance, int dbNumber, int startByteAddress = 0, CancellationToken cancellationToken = default(CancellationToken))` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Client.DataBlocks.cs#L91)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `instance` | `object` | 已有实例，读取时会填充其成员 |
| `dbNumber` | `int` | DB 块号，DB1 填 1 |
| `startByteAddress` | `int` | 块内起始字节偏移 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `int`。

**注意**　先核对 DB 布局及首字节。含字符串和数组时核对预分配长度。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = await target.ReadDbClassAsync(instance, dbNumber, startByteAddress, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SiemensS7ClientExample11
{
    public static System.Threading.Tasks.Task<int> ReadDbClassAsync(
        InduLink.Protocols.S7.SiemensS7Client target,
        object instance,
        int dbNumber,
        int startByteAddress,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadDbClassAsync(instance, dbNumber, startByteAddress, cancellationToken);
    }
}
```

</details>

### ReadDbClassAsync · 12

从 DB 起始字节按类布局读取，字段顺序、对齐及数组长度必须与 PLC 一致。

`Task<T> ReadDbClassAsync<T>(Func<T> factory, int dbNumber, int startByteAddress = 0, CancellationToken cancellationToken = default(CancellationToken)) where T : class` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Client.DataBlocks.cs#L78)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `factory` | `System.Func<T>` | 创建新实例的委托 |
| `dbNumber` | `int` | DB 块号，DB1 填 1 |
| `startByteAddress` | `int` | 块内起始字节偏移 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `T`。

**注意**　先核对 DB 布局及首字节。含字符串和数组时核对预分配长度。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`var result = await target.ReadDbClassAsync<T>(factory, dbNumber, startByteAddress, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SiemensS7ClientExample12
{
    public static System.Threading.Tasks.Task<T> ReadDbClassAsync<T>(
        InduLink.Protocols.S7.SiemensS7Client target,
        System.Func<T> factory,
        int dbNumber,
        int startByteAddress,
        System.Threading.CancellationToken cancellationToken)
        where T : class
    {
        return target.ReadDbClassAsync<T>(factory, dbNumber, startByteAddress, cancellationToken);
    }
}
```

</details>

### ReadDbClassAsync · 13

从 DB 起始字节按类布局读取，字段顺序、对齐及数组长度必须与 PLC 一致。

`Task<T> ReadDbClassAsync<T>(int dbNumber, int startByteAddress = 0, CancellationToken cancellationToken = default(CancellationToken)) where T : class, new()` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Client.DataBlocks.cs#L11)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `dbNumber` | `int` | DB 块号，DB1 填 1 |
| `startByteAddress` | `int` | 块内起始字节偏移 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `T`。

**注意**　先核对 DB 布局及首字节。含字符串和数组时核对预分配长度。

声明或方法体中可见的异常包括 `InduLinkProtocolException`。

**直接调用**　`var result = await target.ReadDbClassAsync<T>(dbNumber, startByteAddress, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SiemensS7ClientExample13
{
    public static System.Threading.Tasks.Task<T> ReadDbClassAsync<T>(
        InduLink.Protocols.S7.SiemensS7Client target,
        int dbNumber,
        int startByteAddress,
        System.Threading.CancellationToken cancellationToken)
        where T : class, new()
    {
        return target.ReadDbClassAsync<T>(dbNumber, startByteAddress, cancellationToken);
    }
}
```

</details>

### ReadDbStringAsync · 14

从 S7 DB 的字符串头部开始读取 STRING[n]，容量不包含两个头字节。

`Task<string> ReadDbStringAsync(int dbNumber, int startByteAddress, int reservedLength, CancellationToken cancellationToken = default(CancellationToken))` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Client.DataBlocks.cs#L32)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `dbNumber` | `int` | DB 块号，DB1 填 1 |
| `startByteAddress` | `int` | 块内起始字节偏移 |
| `reservedLength` | `int` | PLC 声明的字符串容量，不包含两个头字节 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `string`。

**注意**　reservedLength 填声明容量，起始地址指向头部。STRING[20] 共占 22 字节。

**直接调用**　`var result = await target.ReadDbStringAsync(dbNumber, startByteAddress, reservedLength, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SiemensS7ClientExample14
{
    public static System.Threading.Tasks.Task<string> ReadDbStringAsync(
        InduLink.Protocols.S7.SiemensS7Client target,
        int dbNumber,
        int startByteAddress,
        int reservedLength,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadDbStringAsync(dbNumber, startByteAddress, reservedLength, cancellationToken);
    }
}
```

</details>

### ReadDbStringAsync · 15

从 S7 DB 的字符串头部开始读取 STRING[n]，容量不包含两个头字节。

`Task<string> ReadDbStringAsync(string address, int reservedLength, CancellationToken cancellationToken = default(CancellationToken))` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Client.DataBlocks.cs#L60)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `reservedLength` | `int` | PLC 声明的字符串容量，不包含两个头字节 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `string`。

**注意**　reservedLength 填声明容量，起始地址指向头部。STRING[20] 共占 22 字节。

声明或方法体中可见的异常包括 `ArgumentException`、`InduLinkAddressParseException`。

**直接调用**　`var result = await target.ReadDbStringAsync(address, reservedLength, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SiemensS7ClientExample15
{
    public static System.Threading.Tasks.Task<string> ReadDbStringAsync(
        InduLink.Protocols.S7.SiemensS7Client target,
        string address,
        int reservedLength,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadDbStringAsync(address, reservedLength, cancellationToken);
    }
}
```

</details>

### WriteDbClassAsync · 16

按类布局写入 DB，整段可能包含多个字段，先确认覆盖范围。

`Task WriteDbClassAsync(object value, int dbNumber, int startByteAddress = 0, CancellationToken cancellationToken = default(CancellationToken))` · [源码](../../InduLink.Protocols.S7/S7/SiemensS7Client.DataBlocks.cs#L103)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `value` | `object` | 与声明类型匹配的值 |
| `dbNumber` | `int` | DB 块号，DB1 填 1 |
| `startByteAddress` | `int` | 块内起始字节偏移 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　先核对 DB 布局及首字节。含字符串和数组时核对预分配长度。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await target.WriteDbClassAsync(value, dbNumber, startByteAddress, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SiemensS7ClientExample16
{
    public static System.Threading.Tasks.Task WriteDbClassAsync(
        InduLink.Protocols.S7.SiemensS7Client target,
        object value,
        int dbNumber,
        int startByteAddress,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteDbClassAsync(value, dbNumber, startByteAddress, cancellationToken);
    }
}
```

</details>
