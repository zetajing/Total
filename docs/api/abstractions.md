# InduLink.Abstractions 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../sdk-recipes.md#单点和批量读取) · [异常处理](troubleshooting.md)

引用 `InduLink.Abstractions`。下面按声明类型列出 82 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [BatchReadOptions](#batchreadoptions) · 1 项
- [BatchReadResult](#batchreadresult) · 1 项
- [BatchRequestGroup](#batchrequestgroup) · 2 项
- [BatchSplitPlan](#batchsplitplan) · 3 项
- [BatchWriteOptions](#batchwriteoptions) · 1 项
- [DataValue](#datavalue) · 1 项
- [HealthSnapshot](#healthsnapshot) · 1 项
- [IAddressParser](#iaddressparser) · 2 项
- [IBatchOperationPlanner](#ibatchoperationplanner) · 2 项
- [IEventSubscriptionClient](#ieventsubscriptionclient) · 2 项
- [IFileTransferClient](#ifiletransferclient) · 2 项
- [IHostedReconnectClient](#ihostedreconnectclient) · 1 项
- [IInduLinkClient](#iindulinkclient) · 6 项
- [IInduLinkConnection](#iindulinkconnection) · 3 项
- [IInduLinkDiagnosticsProvider](#iindulinkdiagnosticsprovider) · 1 项
- [IInduLinkLogger](#iindulinklogger) · 4 项
- [IKeyValueClient](#ikeyvalueclient) · 4 项
- [INativeSubscriptionClient](#inativesubscriptionclient) · 2 项
- [InduLinkAddress](#indulinkaddress) · 2 项
- [InduLinkAddressParseException](#indulinkaddressparseexception) · 2 项
- [InduLinkCommunicationException](#indulinkcommunicationexception) · 2 项
- [InduLinkConnectionException](#indulinkconnectionexception) · 2 项
- [InduLinkDataConversionException](#indulinkdataconversionexception) · 2 项
- [InduLinkDiagnosticSnapshot](#indulinkdiagnosticsnapshot) · 2 项
- [InduLinkDiagnosticsSnapshotExtensions](#indulinkdiagnosticssnapshotextensions) · 1 项
- [InduLinkProtocolException](#indulinkprotocolexception) · 2 项
- [InduLinkQueueTimeoutException](#indulinkqueuetimeoutexception) · 1 项
- [InduLinkTimeoutException](#indulinktimeoutexception) · 2 项
- [InduLinkWriteUncertainException](#indulinkwriteuncertainexception) · 2 项
- [IPollingScheduler](#ipollingscheduler) · 2 项
- [IRegisterClient](#iregisterclient) · 4 项
- [KeyValueValue](#keyvaluevalue) · 1 项
- [KeyValueWrite](#keyvaluewrite) · 1 项
- [NullInduLinkLogger](#nullindulinklogger) · 4 项
- [OperationFailureSnapshot](#operationfailuresnapshot) · 1 项
- [ProtocolCapabilities](#protocolcapabilities) · 2 项
- [ReadRequest](#readrequest) · 1 项
- [SubscriptionEvent](#subscriptionevent) · 1 项
- [SubscriptionRequest](#subscriptionrequest) · 1 项
- [TraceInduLinkLogger](#traceindulinklogger) · 4 项
- [WriteRequest](#writerequest) · 1 项

## BatchReadOptions

命名空间 `InduLink.Abstractions`。

### BatchReadOptions 构造函数 · 1

创建 BatchReadOptions 实例，按下表提供初始化数据。

`BatchReadOptions(TimeSpan? totalTimeout = null, TimeSpan? perRequestTimeout = null, bool continueOnError = true, bool preserveOrder = true, bool allowPartialResults = true, int? maxItemsPerBatch = null, int? maxAddressSpan = null, int? maxPduBytes = null)` · [源码](../../InduLink.Abstractions/Abstractions/BatchOptions.cs#L8)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `totalTimeout` | `System.TimeSpan?` | 整个批次的等待预算 |
| `perRequestTimeout` | `System.TimeSpan?` | 单条请求的等待预算 |
| `continueOnError` | `bool` | 单项失败后是否继续 |
| `preserveOrder` | `bool` | 是否保留输入顺序 |
| `allowPartialResults` | `bool` | 是否接受部分结果 |
| `maxItemsPerBatch` | `int?` | 每批最大项数 |
| `maxAddressSpan` | `int?` | 单组允许的最大地址跨度 |
| `maxPduBytes` | `int?` | 单报文 PDU 字节上限 |

**返回**　返回新建的 `InduLink.Abstractions.BatchReadOptions` 实例。

**直接调用**　`var result = new BatchReadOptions(totalTimeout, perRequestTimeout, continueOnError, preserveOrder, allowPartialResults, maxItemsPerBatch, maxAddressSpan, maxPduBytes);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BatchReadOptionsExample1
{
    public static InduLink.Abstractions.BatchReadOptions CreateBatchReadOptions(
        System.TimeSpan? totalTimeout,
        System.TimeSpan? perRequestTimeout,
        bool continueOnError,
        bool preserveOrder,
        bool allowPartialResults,
        int? maxItemsPerBatch,
        int? maxAddressSpan,
        int? maxPduBytes)
    {
        return new InduLink.Abstractions.BatchReadOptions(
            totalTimeout,
            perRequestTimeout,
            continueOnError,
            preserveOrder,
            allowPartialResults,
            maxItemsPerBatch,
            maxAddressSpan,
            maxPduBytes);
    }
}
```

</details>

## BatchReadResult

命名空间 `InduLink.Abstractions`。

### BatchReadResult 构造函数 · 2

初始化批量读取结果。

`BatchReadResult(IReadOnlyList<DataValue> values)` · [源码](../../InduLink.Abstractions/Abstractions/Models.cs#L154)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `values` | `System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.DataValue>` | 有序的读取结果列表。 |

**返回**　返回新建的 `InduLink.Abstractions.BatchReadResult` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new BatchReadResult(values);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BatchReadResultExample2
{
    public static InduLink.Abstractions.BatchReadResult CreateBatchReadResult(
        System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.DataValue> values)
    {
        return new InduLink.Abstractions.BatchReadResult(values);
    }
}
```

</details>

## BatchRequestGroup

命名空间 `InduLink.Abstractions`。

### ForRead · 3

由读取请求和地址范围构造读取分组。

`static BatchRequestGroup ForRead(int sequence, string area, int? startOffset, int? endOffset, DataType? dataType, IReadOnlyList<ReadRequest> requests)` · [源码](../../InduLink.Abstractions/Abstractions/BatchSplitPlan.cs#L95)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `sequence` | `int` | 分组序号 |
| `area` | `string` | 设备存储区 |
| `startOffset` | `int?` | 范围起始偏移 |
| `endOffset` | `int?` | 范围结束偏移 |
| `dataType` | `InduLink.Abstractions.DataType?` | 协议数据类型，核对位宽和符号 |
| `requests` | `System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.ReadRequest>` | 本批请求，保留业务顺序 |

**返回**　返回 `InduLink.Abstractions.BatchRequestGroup`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = BatchRequestGroup.ForRead(sequence, area, startOffset, endOffset, dataType, requests);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BatchRequestGroupExample3
{
    public static InduLink.Abstractions.BatchRequestGroup ForRead(
        int sequence,
        string area,
        int? startOffset,
        int? endOffset,
        InduLink.Abstractions.DataType? dataType,
        System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.ReadRequest> requests)
    {
        return InduLink.Abstractions.BatchRequestGroup.ForRead(
            sequence,
            area,
            startOffset,
            endOffset,
            dataType,
            requests);
    }
}
```

</details>

### ForWrite · 4

由写入请求和地址范围构造写入分组。

`static BatchRequestGroup ForWrite(int sequence, string area, int? startOffset, int? endOffset, DataType? dataType, IReadOnlyList<WriteRequest> requests)` · [源码](../../InduLink.Abstractions/Abstractions/BatchSplitPlan.cs#L101)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `sequence` | `int` | 分组序号 |
| `area` | `string` | 设备存储区 |
| `startOffset` | `int?` | 范围起始偏移 |
| `endOffset` | `int?` | 范围结束偏移 |
| `dataType` | `InduLink.Abstractions.DataType?` | 协议数据类型，核对位宽和符号 |
| `requests` | `System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.WriteRequest>` | 本批请求，保留业务顺序 |

**返回**　返回 `InduLink.Abstractions.BatchRequestGroup`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = BatchRequestGroup.ForWrite(sequence, area, startOffset, endOffset, dataType, requests);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BatchRequestGroupExample4
{
    public static InduLink.Abstractions.BatchRequestGroup ForWrite(
        int sequence,
        string area,
        int? startOffset,
        int? endOffset,
        InduLink.Abstractions.DataType? dataType,
        System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.WriteRequest> requests)
    {
        return InduLink.Abstractions.BatchRequestGroup.ForWrite(
            sequence,
            area,
            startOffset,
            endOffset,
            dataType,
            requests);
    }
}
```

</details>

## BatchSplitPlan

命名空间 `InduLink.Abstractions`。

### BatchSplitPlan 构造函数 · 5

创建 BatchSplitPlan 实例，按下表提供初始化数据。

`BatchSplitPlan(ProtocolKind protocolKind, BatchOperationKind operationKind, IReadOnlyList<BatchRequestGroup> groups, int originalRequestCount)` · [源码](../../InduLink.Abstractions/Abstractions/BatchSplitPlan.cs#L20)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `protocolKind` | `InduLink.Abstractions.ProtocolKind` | 协议种类 |
| `operationKind` | `InduLink.Abstractions.BatchOperationKind` | 读取或写入等操作类别 |
| `groups` | `System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.BatchRequestGroup>` | 请求分组列表 |
| `originalRequestCount` | `int` | 合并前请求总数 |

**返回**　返回新建的 `InduLink.Abstractions.BatchSplitPlan` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new BatchSplitPlan(protocolKind, operationKind, groups, originalRequestCount);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BatchSplitPlanExample5
{
    public static InduLink.Abstractions.BatchSplitPlan CreateBatchSplitPlan(
        InduLink.Abstractions.ProtocolKind protocolKind,
        InduLink.Abstractions.BatchOperationKind operationKind,
        System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.BatchRequestGroup> groups,
        int originalRequestCount)
    {
        return new InduLink.Abstractions.BatchSplitPlan(protocolKind, operationKind, groups, originalRequestCount);
    }
}
```

</details>

### SingleReadGroup · 6

将读取列表作为单组计划，不发送请求。

`static BatchSplitPlan SingleReadGroup(ProtocolKind protocolKind, IReadOnlyCollection<ReadRequest> requests)` · [源码](../../InduLink.Abstractions/Abstractions/BatchSplitPlan.cs#L40)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `protocolKind` | `InduLink.Abstractions.ProtocolKind` | 协议种类 |
| `requests` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest>` | 本批请求，保留业务顺序 |

**返回**　返回 `InduLink.Abstractions.BatchSplitPlan`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = BatchSplitPlan.SingleReadGroup(protocolKind, requests);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BatchSplitPlanExample6
{
    public static InduLink.Abstractions.BatchSplitPlan SingleReadGroup(
        InduLink.Abstractions.ProtocolKind protocolKind,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest> requests)
    {
        return InduLink.Abstractions.BatchSplitPlan.SingleReadGroup(protocolKind, requests);
    }
}
```

</details>

### SingleWriteGroup · 7

将写入列表作为单组计划，不执行写入。

`static BatchSplitPlan SingleWriteGroup(ProtocolKind protocolKind, IReadOnlyCollection<WriteRequest> requests)` · [源码](../../InduLink.Abstractions/Abstractions/BatchSplitPlan.cs#L50)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `protocolKind` | `InduLink.Abstractions.ProtocolKind` | 协议种类 |
| `requests` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.WriteRequest>` | 本批请求，保留业务顺序 |

**返回**　返回 `InduLink.Abstractions.BatchSplitPlan`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = BatchSplitPlan.SingleWriteGroup(protocolKind, requests);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BatchSplitPlanExample7
{
    public static InduLink.Abstractions.BatchSplitPlan SingleWriteGroup(
        InduLink.Abstractions.ProtocolKind protocolKind,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.WriteRequest> requests)
    {
        return InduLink.Abstractions.BatchSplitPlan.SingleWriteGroup(protocolKind, requests);
    }
}
```

</details>

## BatchWriteOptions

命名空间 `InduLink.Abstractions`。

### BatchWriteOptions 构造函数 · 8

创建 BatchWriteOptions 实例，按下表提供初始化数据。

`BatchWriteOptions(TimeSpan? totalTimeout = null, TimeSpan? perRequestTimeout = null, bool continueOnError = false, bool preserveOrder = true, int? maxItemsPerBatch = null, int? maxAddressSpan = null, int? maxPduBytes = null)` · [源码](../../InduLink.Abstractions/Abstractions/BatchOptions.cs#L59)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `totalTimeout` | `System.TimeSpan?` | 整个批次的等待预算 |
| `perRequestTimeout` | `System.TimeSpan?` | 单条请求的等待预算 |
| `continueOnError` | `bool` | 单项失败后是否继续 |
| `preserveOrder` | `bool` | 是否保留输入顺序 |
| `maxItemsPerBatch` | `int?` | 每批最大项数 |
| `maxAddressSpan` | `int?` | 单组允许的最大地址跨度 |
| `maxPduBytes` | `int?` | 单报文 PDU 字节上限 |

**返回**　返回新建的 `InduLink.Abstractions.BatchWriteOptions` 实例。

**直接调用**　`var result = new BatchWriteOptions(totalTimeout, perRequestTimeout, continueOnError, preserveOrder, maxItemsPerBatch, maxAddressSpan, maxPduBytes);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BatchWriteOptionsExample8
{
    public static InduLink.Abstractions.BatchWriteOptions CreateBatchWriteOptions(
        System.TimeSpan? totalTimeout,
        System.TimeSpan? perRequestTimeout,
        bool continueOnError,
        bool preserveOrder,
        int? maxItemsPerBatch,
        int? maxAddressSpan,
        int? maxPduBytes)
    {
        return new InduLink.Abstractions.BatchWriteOptions(
            totalTimeout,
            perRequestTimeout,
            continueOnError,
            preserveOrder,
            maxItemsPerBatch,
            maxAddressSpan,
            maxPduBytes);
    }
}
```

</details>

## DataValue

命名空间 `InduLink.Abstractions`。

### DataValue 构造函数 · 9

初始化读取结果。

`DataValue(string address, DataType dataType, object value, byte[] rawData, QualityStatus quality, DateTimeOffset timestamp, string errorMessage)` · [源码](../../InduLink.Abstractions/Abstractions/Models.cs#L122)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `dataType` | `InduLink.Abstractions.DataType` | 协议数据类型，核对位宽和符号 |
| `value` | `object` | 与声明类型匹配的值 |
| `rawData` | `byte[]` | 设备原始报文数据 |
| `quality` | `InduLink.Abstractions.QualityStatus` | 当前数据质量 |
| `timestamp` | `System.DateTimeOffset` | 采集或事件时间 |
| `errorMessage` | `string` | 失败原因，勿包含凭据 |

**返回**　返回新建的 `InduLink.Abstractions.DataValue` 实例。

**直接调用**　`var result = new DataValue(address, dataType, value, rawData, quality, timestamp, errorMessage);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class DataValueExample9
{
    public static InduLink.Abstractions.DataValue CreateDataValue(
        string address,
        InduLink.Abstractions.DataType dataType,
        object value,
        byte[] rawData,
        InduLink.Abstractions.QualityStatus quality,
        System.DateTimeOffset timestamp,
        string errorMessage)
    {
        return new InduLink.Abstractions.DataValue(
            address,
            dataType,
            value,
            rawData,
            quality,
            timestamp,
            errorMessage);
    }
}
```

</details>

## HealthSnapshot

命名空间 `InduLink.Abstractions`。

### HealthSnapshot 构造函数 · 10

初始化健康快照。

`HealthSnapshot(ConnectionStatus status, DateTimeOffset? lastSuccessUtc, int consecutiveFailures, string lastError)` · [源码](../../InduLink.Abstractions/Abstractions/Models.cs#L193)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `status` | `InduLink.Abstractions.ConnectionStatus` | 当前连接状态。 |
| `lastSuccessUtc` | `System.DateTimeOffset?` | 最近一次成功操作的 UTC 时间。 |
| `consecutiveFailures` | `int` | 连续失败次数。 |
| `lastError` | `string` | 最近一次错误信息。 |

**返回**　返回新建的 `InduLink.Abstractions.HealthSnapshot` 实例。

**直接调用**　`var result = new HealthSnapshot(status, lastSuccessUtc, consecutiveFailures, lastError);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class HealthSnapshotExample10
{
    public static InduLink.Abstractions.HealthSnapshot CreateHealthSnapshot(
        InduLink.Abstractions.ConnectionStatus status,
        System.DateTimeOffset? lastSuccessUtc,
        int consecutiveFailures,
        string lastError)
    {
        return new InduLink.Abstractions.HealthSnapshot(status, lastSuccessUtc, consecutiveFailures, lastError);
    }
}
```

</details>

## IAddressParser

命名空间 `InduLink.Abstractions`。

### Parse · 11

解析地址；地址格式无效时应抛出地址解析异常。

`object Parse(string address)` · [源码](../../InduLink.Abstractions/Abstractions/Interfaces.cs#L74)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 用户输入的地址字符串。 |

**返回**　协议专用地址对象。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

**直接调用**　`var result = target.Parse(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IAddressParserExample11
{
    public static object Parse(
        InduLink.Abstractions.IAddressParser target,
        string address)
    {
        return target.Parse(address);
    }
}
```

</details>

### Parse · 12

将地址或配置文本解析成内部对象。

`TAddress Parse(string address)` · [源码](../../InduLink.Abstractions/Abstractions/PlatformInterfaces.cs#L54)

类型约束 `where TAddress : IInduLinkAddress`。

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回 `TAddress`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

**直接调用**　`var result = target.Parse(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IAddressParserExample12
{
    public static TAddress Parse<TAddress>(
        InduLink.Abstractions.IAddressParser<TAddress> target,
        string address)
        where TAddress : InduLink.Abstractions.IInduLinkAddress
    {
        return target.Parse(address);
    }
}
```

</details>

## IBatchOperationPlanner

命名空间 `InduLink.Abstractions`。

### PlanRead · 13

计算读取分组和拆包计划，不执行通信。

`BatchSplitPlan PlanRead(IReadOnlyCollection<ReadRequest> requests, BatchReadOptions options, ProtocolCapabilities capabilities)` · [源码](../../InduLink.Abstractions/Abstractions/PlatformInterfaces.cs#L63)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `requests` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest>` | 本批请求，保留业务顺序 |
| `options` | `InduLink.Abstractions.BatchReadOptions` | 本次操作的配置，见参数类型定义 |
| `capabilities` | `InduLink.Abstractions.ProtocolCapabilities` | 设备协议能力和限制 |

**返回**　返回 `InduLink.Abstractions.BatchSplitPlan`。

**注意**　分组计划不能替代协议应答，实际执行还受协议限制。

**直接调用**　`var result = target.PlanRead(requests, options, capabilities);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IBatchOperationPlannerExample13
{
    public static InduLink.Abstractions.BatchSplitPlan PlanRead(
        InduLink.Abstractions.IBatchOperationPlanner target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest> requests,
        InduLink.Abstractions.BatchReadOptions options,
        InduLink.Abstractions.ProtocolCapabilities capabilities)
    {
        return target.PlanRead(requests, options, capabilities);
    }
}
```

</details>

### PlanWrite · 14

计算写入分组和拆包计划，不执行写入。

`BatchSplitPlan PlanWrite(IReadOnlyCollection<WriteRequest> requests, BatchWriteOptions options, ProtocolCapabilities capabilities)` · [源码](../../InduLink.Abstractions/Abstractions/PlatformInterfaces.cs#L66)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `requests` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.WriteRequest>` | 本批请求，保留业务顺序 |
| `options` | `InduLink.Abstractions.BatchWriteOptions` | 本次操作的配置，见参数类型定义 |
| `capabilities` | `InduLink.Abstractions.ProtocolCapabilities` | 设备协议能力和限制 |

**返回**　返回 `InduLink.Abstractions.BatchSplitPlan`。

**注意**　分组计划不能替代协议应答，实际执行还受协议限制。

**直接调用**　`var result = target.PlanWrite(requests, options, capabilities);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IBatchOperationPlannerExample14
{
    public static InduLink.Abstractions.BatchSplitPlan PlanWrite(
        InduLink.Abstractions.IBatchOperationPlanner target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.WriteRequest> requests,
        InduLink.Abstractions.BatchWriteOptions options,
        InduLink.Abstractions.ProtocolCapabilities capabilities)
    {
        return target.PlanWrite(requests, options, capabilities);
    }
}
```

</details>

## IEventSubscriptionClient

命名空间 `InduLink.Abstractions`。

### SubscribeAsync · 15

注册订阅并保存订阅标识，后续由回调接收数据。

`Task<string> SubscribeAsync(SubscriptionRequest request, EventHandler<SubscriptionEvent> handler, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L41)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.SubscriptionRequest` | 包含目标和操作参数的请求 |
| `handler` | `System.EventHandler<InduLink.Abstractions.SubscriptionEvent>` | 接收事件的回调，避免阻塞工作线程 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `string`。

**注意**　保存订阅标识或流实例，在停止时取消订阅并释放。回调不要直接写界面。

**直接调用**　`var result = await target.SubscribeAsync(request, handler, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IEventSubscriptionClientExample15
{
    public static System.Threading.Tasks.Task<string> SubscribeAsync(
        InduLink.Abstractions.IEventSubscriptionClient target,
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

`Task UnsubscribeAsync(string subscriptionId, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L46)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `subscriptionId` | `string` | 注册时返回的订阅标识 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.UnsubscribeAsync(subscriptionId, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IEventSubscriptionClientExample16
{
    public static System.Threading.Tasks.Task UnsubscribeAsync(
        InduLink.Abstractions.IEventSubscriptionClient target,
        string subscriptionId,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.UnsubscribeAsync(subscriptionId, cancellationToken);
    }
}
```

</details>

## IFileTransferClient

命名空间 `InduLink.Abstractions`。

### ConnectAsync · 17

建立连接。等待成功后再发起读写。

`Task ConnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L65)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.ConnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IFileTransferClientExample17
{
    public static System.Threading.Tasks.Task ConnectAsync(
        InduLink.Abstractions.IFileTransferClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ConnectAsync(cancellationToken);
    }
}
```

</details>

### DisconnectAsync · 18

主动断开连接，停止使用原会话的数据。

`Task DisconnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L66)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisconnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IFileTransferClientExample18
{
    public static System.Threading.Tasks.Task DisconnectAsync(
        InduLink.Abstractions.IFileTransferClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DisconnectAsync(cancellationToken);
    }
}
```

</details>

## IHostedReconnectClient

命名空间 `InduLink.Abstractions`。

### UseHostReconnect · 19

将重连职责交给设备宿主，避免重复重连。

`void UseHostReconnect()` · [源码](../../InduLink.Abstractions/Abstractions/PlatformInterfaces.cs#L8)

无需传入参数。

**返回**　同步执行，无返回值。

**直接调用**　`target.UseHostReconnect();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IHostedReconnectClientExample19
{
    public static void UseHostReconnect(
        InduLink.Abstractions.IHostedReconnectClient target)
    {
        target.UseHostReconnect();
    }
}
```

</details>

## IInduLinkClient

命名空间 `InduLink.Abstractions`。

### ReadAsync · 20

读取单个地址；通信失败时实现可返回质量为 Bad 的值。

`Task<DataValue> ReadAsync(ReadRequest request, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/Interfaces.cs#L18)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.ReadRequest` | 读取请求。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 取消令牌。 |

**返回**　读取结果，含数据值和质量信息。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await target.ReadAsync(request, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkClientExample20
{
    public static System.Threading.Tasks.Task<InduLink.Abstractions.DataValue> ReadAsync(
        InduLink.Abstractions.IInduLinkClient target,
        InduLink.Abstractions.ReadRequest request,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAsync(request, cancellationToken);
    }
}
```

</details>

### ReadManyAsync · 21

批量读取多个地址。

`Task<BatchReadResult> ReadManyAsync(IReadOnlyCollection<ReadRequest> requests, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/Interfaces.cs#L23)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `requests` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest>` | 读取请求集合。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 取消令牌。 |

**返回**　批量读取结果。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await target.ReadManyAsync(requests, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkClientExample21
{
    public static System.Threading.Tasks.Task<InduLink.Abstractions.BatchReadResult> ReadManyAsync(
        InduLink.Abstractions.IInduLinkClient target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest> requests,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadManyAsync(requests, cancellationToken);
    }
}
```

</details>

### SubscribeAsync · 22

按指定周期轮询一组地址，并返回订阅标识。

`Task<string> SubscribeAsync(SubscriptionRequest request, EventHandler<SubscriptionEvent> handler, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/Interfaces.cs#L39)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.SubscriptionRequest` | 订阅请求。 |
| `handler` | `System.EventHandler<InduLink.Abstractions.SubscriptionEvent>` | 数据到达时的事件处理程序。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 取消令牌。 |

**返回**　订阅标识字符串。

**注意**　保存订阅标识或流实例，在停止时取消订阅并释放。回调不要直接写界面。

**直接调用**　`var result = await target.SubscribeAsync(request, handler, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkClientExample22
{
    public static System.Threading.Tasks.Task<string> SubscribeAsync(
        InduLink.Abstractions.IInduLinkClient target,
        InduLink.Abstractions.SubscriptionRequest request,
        System.EventHandler<InduLink.Abstractions.SubscriptionEvent> handler,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SubscribeAsync(request, handler, cancellationToken);
    }
}
```

</details>

### UnsubscribeAsync · 23

停止指定订阅。

`Task UnsubscribeAsync(string subscriptionId, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/Interfaces.cs#L44)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `subscriptionId` | `string` | 订阅标识。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 取消令牌。 |

**返回**　表示异步取消订阅操作的任务。

**直接调用**　`await target.UnsubscribeAsync(subscriptionId, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkClientExample23
{
    public static System.Threading.Tasks.Task UnsubscribeAsync(
        InduLink.Abstractions.IInduLinkClient target,
        string subscriptionId,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.UnsubscribeAsync(subscriptionId, cancellationToken);
    }
}
```

</details>

### WriteAsync · 24

向单个地址写入数据。

`Task WriteAsync(WriteRequest request, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/Interfaces.cs#L28)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.WriteRequest` | 写入请求。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 取消令牌。 |

**返回**　表示异步写入操作的任务。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.WriteAsync(request, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkClientExample24
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IInduLinkClient target,
        InduLink.Abstractions.WriteRequest request,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteAsync(request, cancellationToken);
    }
}
```

</details>

### WriteManyAsync · 25

批量写入多个地址。

`Task WriteManyAsync(IReadOnlyCollection<WriteRequest> requests, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/Interfaces.cs#L33)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `requests` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.WriteRequest>` | 写入请求集合。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 取消令牌。 |

**返回**　表示异步批量写入操作的任务。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.WriteManyAsync(requests, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkClientExample25
{
    public static System.Threading.Tasks.Task WriteManyAsync(
        InduLink.Abstractions.IInduLinkClient target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.WriteRequest> requests,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteManyAsync(requests, cancellationToken);
    }
}
```

</details>

## IInduLinkConnection

命名空间 `InduLink.Abstractions`。

### ConnectAsync · 26

建立连接。等待成功后再发起读写。

`Task ConnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L14)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.ConnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkConnectionExample26
{
    public static System.Threading.Tasks.Task ConnectAsync(
        InduLink.Abstractions.IInduLinkConnection target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ConnectAsync(cancellationToken);
    }
}
```

</details>

### DisconnectAsync · 27

主动断开连接，停止使用原会话的数据。

`Task DisconnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L15)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisconnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkConnectionExample27
{
    public static System.Threading.Tasks.Task DisconnectAsync(
        InduLink.Abstractions.IInduLinkConnection target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DisconnectAsync(cancellationToken);
    }
}
```

</details>

### GetHealth · 28

取得连接状态与最近操作信息，不产生新的设备采样。

`HealthSnapshot GetHealth()` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L16)

无需传入参数。

**返回**　返回 `InduLink.Abstractions.HealthSnapshot`。

**直接调用**　`var result = target.GetHealth();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkConnectionExample28
{
    public static InduLink.Abstractions.HealthSnapshot GetHealth(
        InduLink.Abstractions.IInduLinkConnection target)
    {
        return target.GetHealth();
    }
}
```

</details>

## IInduLinkDiagnosticsProvider

命名空间 `InduLink.Diagnostics`。

### GetDiagnosticSnapshot · 29

取得诊断计数及最近一次操作信息。

`InduLinkDiagnosticSnapshot GetDiagnosticSnapshot()` · [源码](../../InduLink.Abstractions/Diagnostics/InduLinkDiagnosticSnapshot.cs#L83)

无需传入参数。

**返回**　返回 `InduLink.Diagnostics.InduLinkDiagnosticSnapshot`。

**直接调用**　`var result = target.GetDiagnosticSnapshot();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkDiagnosticsProviderExample29
{
    public static InduLink.Diagnostics.InduLinkDiagnosticSnapshot GetDiagnosticSnapshot(
        InduLink.Diagnostics.IInduLinkDiagnosticsProvider target)
    {
        return target.GetDiagnosticSnapshot();
    }
}
```

</details>

## IInduLinkLogger

命名空间 `InduLink.Diagnostics`。

### Error · 30

记录一条错误级别的日志。 用于记录可恢复或不可恢复的运行时错误，通常附带异常详细信息。

`void Error(string message, Exception exception)` · [源码](../../InduLink.Abstractions/Diagnostics/Logging.cs#L45)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 描述错误的文本消息。 |
| `exception` | `System.Exception` | 与错误关联的异常实例，包含堆栈跟踪和内部异常等详细信息。 |

**返回**　同步执行，无返回值。

**直接调用**　`target.Error(message, exception);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkLoggerExample30
{
    public static void Error(
        InduLink.Diagnostics.IInduLinkLogger target,
        string message,
        System.Exception exception)
    {
        target.Error(message, exception);
    }
}
```

</details>

### Info · 31

记录一条信息级别的日志。 用于记录应用程序的正常运行事件，例如连接成功、数据发送完成等。

`void Info(string message)` · [源码](../../InduLink.Abstractions/Diagnostics/Logging.cs#L30)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 要记录的信息消息文本。 |

**返回**　同步执行，无返回值。

**直接调用**　`target.Info(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkLoggerExample31
{
    public static void Info(
        InduLink.Diagnostics.IInduLinkLogger target,
        string message)
    {
        target.Info(message);
    }
}
```

</details>

### Trace · 32

记录一条详细的跟踪日志。 通常用于开发调试阶段，输出最细粒度的诊断信息，在生产环境中可能被禁用。

`void Trace(string message)` · [源码](../../InduLink.Abstractions/Diagnostics/Logging.cs#L23)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 要记录的跟踪消息文本。 |

**返回**　同步执行，无返回值。

**直接调用**　`target.Trace(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkLoggerExample32
{
    public static void Trace(
        InduLink.Diagnostics.IInduLinkLogger target,
        string message)
    {
        target.Trace(message);
    }
}
```

</details>

### Warn · 33

记录一条警告级别的日志。 用于指示可能的问题或需要注意的情况，但不会影响程序的继续执行。

`void Warn(string message)` · [源码](../../InduLink.Abstractions/Diagnostics/Logging.cs#L37)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 要记录的警告消息文本。 |

**返回**　同步执行，无返回值。

**直接调用**　`target.Warn(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkLoggerExample33
{
    public static void Warn(
        InduLink.Diagnostics.IInduLinkLogger target,
        string message)
    {
        target.Warn(message);
    }
}
```

</details>

## IKeyValueClient

命名空间 `InduLink.Abstractions`。

### GetAsync · 34

根据键取得当前值，先检查键是否存在。

`Task<KeyValueValue> GetAsync(string key, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L55)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `key` | `string` | 键名或主题 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Abstractions.KeyValueValue`。

**直接调用**　`var result = await target.GetAsync(key, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IKeyValueClientExample34
{
    public static System.Threading.Tasks.Task<InduLink.Abstractions.KeyValueValue> GetAsync(
        InduLink.Abstractions.IKeyValueClient target,
        string key,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetAsync(key, cancellationToken);
    }
}
```

</details>

### GetManyAsync · 35

按键集合取得多项结果，逐项判断缺失值。

`Task<IReadOnlyList<KeyValueValue>> GetManyAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L56)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `keys` | `System.Collections.Generic.IReadOnlyCollection<string>` | 键集合 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.KeyValueValue>`。

**直接调用**　`var result = await target.GetManyAsync(keys, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IKeyValueClientExample35
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.KeyValueValue>> GetManyAsync(
        InduLink.Abstractions.IKeyValueClient target,
        System.Collections.Generic.IReadOnlyCollection<string> keys,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetManyAsync(keys, cancellationToken);
    }
}
```

</details>

### SetAsync · 36

按键写入指定值。

`Task SetAsync(string key, byte[] value, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L57)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `key` | `string` | 键名或主题 |
| `value` | `byte[]` | 与声明类型匹配的值 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.SetAsync(key, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IKeyValueClientExample36
{
    public static System.Threading.Tasks.Task SetAsync(
        InduLink.Abstractions.IKeyValueClient target,
        string key,
        byte[] value,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SetAsync(key, value, cancellationToken);
    }
}
```

</details>

### SetManyAsync · 37

提交多组键值，核对每个业务键。

`Task SetManyAsync(IReadOnlyCollection<KeyValueWrite> entries, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L58)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `entries` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.KeyValueWrite>` | 键值集合 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.SetManyAsync(entries, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IKeyValueClientExample37
{
    public static System.Threading.Tasks.Task SetManyAsync(
        InduLink.Abstractions.IKeyValueClient target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.KeyValueWrite> entries,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SetManyAsync(entries, cancellationToken);
    }
}
```

</details>

## INativeSubscriptionClient

命名空间 `InduLink.Abstractions`。

### SubscribeNativeAsync · 38

直接使用协议原生订阅，保存返回的标识。

`Task<string> SubscribeNativeAsync(SubscriptionRequest request, EventHandler<SubscriptionEvent> handler, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/Interfaces.cs#L54)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.SubscriptionRequest` | 包含目标和操作参数的请求 |
| `handler` | `System.EventHandler<InduLink.Abstractions.SubscriptionEvent>` | 接收事件的回调，避免阻塞工作线程 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `string`。

**注意**　保存订阅标识或流实例，在停止时取消订阅并释放。回调不要直接写界面。

**直接调用**　`var result = await target.SubscribeNativeAsync(request, handler, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class INativeSubscriptionClientExample38
{
    public static System.Threading.Tasks.Task<string> SubscribeNativeAsync(
        InduLink.Abstractions.INativeSubscriptionClient target,
        InduLink.Abstractions.SubscriptionRequest request,
        System.EventHandler<InduLink.Abstractions.SubscriptionEvent> handler,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SubscribeNativeAsync(request, handler, cancellationToken);
    }
}
```

</details>

### TryUnsubscribeNativeAsync · 39

尝试移除原生订阅，检查返回值确定是否处理。

`Task<bool> TryUnsubscribeNativeAsync(string subscriptionId, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/Interfaces.cs#L63)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `subscriptionId` | `string` | 注册时返回的订阅标识 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `bool`。

**直接调用**　`var result = await target.TryUnsubscribeNativeAsync(subscriptionId, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class INativeSubscriptionClientExample39
{
    public static System.Threading.Tasks.Task<bool> TryUnsubscribeNativeAsync(
        InduLink.Abstractions.INativeSubscriptionClient target,
        string subscriptionId,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.TryUnsubscribeNativeAsync(subscriptionId, cancellationToken);
    }
}
```

</details>

## InduLinkAddress

命名空间 `InduLink.Abstractions`。

### InduLinkAddress 构造函数 · 40

创建 InduLinkAddress 实例，按下表提供初始化数据。

`InduLinkAddress(string original, string normalized, string area, int offset, int? bit = null)` · [源码](../../InduLink.Abstractions/Abstractions/InduLinkAddress.cs#L12)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `original` | `string` | 输入的原始地址 |
| `normalized` | `string` | 解析后的规范地址 |
| `area` | `string` | 设备存储区 |
| `offset` | `int` | 地址偏移，按存储区单位计算 |
| `bit` | `int?` | 位索引 |

**返回**　返回新建的 `InduLink.Abstractions.InduLinkAddress` 实例。

声明或方法体中可见的异常包括 `ArgumentException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new InduLinkAddress(original, normalized, area, offset, bit);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkAddressExample40
{
    public static InduLink.Abstractions.InduLinkAddress CreateInduLinkAddress(
        string original,
        string normalized,
        string area,
        int offset,
        int? bit)
    {
        return new InduLink.Abstractions.InduLinkAddress(original, normalized, area, offset, bit);
    }
}
```

</details>

### ToString · 41

返回当前对象的文本表示。

`string ToString()` · [源码](../../InduLink.Abstractions/Abstractions/InduLinkAddress.cs#L34)

无需传入参数。

**返回**　返回 `string`。

**直接调用**　`var result = target.ToString();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkAddressExample41
{
    public static string GetText(
        InduLink.Abstractions.InduLinkAddress target)
    {
        return target.ToString();
    }
}
```

</details>

## InduLinkAddressParseException

命名空间 `InduLink.Exceptions`。

### InduLinkAddressParseException 构造函数 · 42

创建 InduLinkAddressParseException 以保留失败原因，供上层区分故障类型。

`InduLinkAddressParseException(string message, Exception innerException)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L118)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 描述地址解析错误的文本消息。 |
| `innerException` | `System.Exception` | 导致当前解析异常的内部异常。 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkAddressParseException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkAddressParseException(message, innerException);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkAddressParseExceptionExample42
{
    public static InduLink.Exceptions.InduLinkAddressParseException CreateInduLinkAddressParseException(
        string message,
        System.Exception innerException)
    {
        return new InduLink.Exceptions.InduLinkAddressParseException(message, innerException);
    }
}
```

</details>

### InduLinkAddressParseException 构造函数 · 43

创建 InduLinkAddressParseException 以保留失败原因，供上层区分故障类型。

`InduLinkAddressParseException(string message)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L124)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 描述地址解析错误的文本消息。 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkAddressParseException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkAddressParseException(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkAddressParseExceptionExample43
{
    public static InduLink.Exceptions.InduLinkAddressParseException CreateInduLinkAddressParseException(
        string message)
    {
        return new InduLink.Exceptions.InduLinkAddressParseException(message);
    }
}
```

</details>

## InduLinkCommunicationException

命名空间 `InduLink.Exceptions`。

### InduLinkCommunicationException 构造函数 · 44

创建 InduLinkCommunicationException 以保留失败原因，供上层区分故障类型。

`InduLinkCommunicationException(string message, Exception innerException)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L30)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 描述错误的消息文本。 |
| `innerException` | `System.Exception` | 导致当前异常的异常；如果未指定内部异常，则为 null。 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkCommunicationException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkCommunicationException(message, innerException);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkCommunicationExceptionExample44
{
    public static InduLink.Exceptions.InduLinkCommunicationException CreateInduLinkCommunicationException(
        string message,
        System.Exception innerException)
    {
        return new InduLink.Exceptions.InduLinkCommunicationException(message, innerException);
    }
}
```

</details>

### InduLinkCommunicationException 构造函数 · 45

创建 InduLinkCommunicationException 以保留失败原因，供上层区分故障类型。

`InduLinkCommunicationException(string message)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L22)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 描述错误的消息文本。 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkCommunicationException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkCommunicationException(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkCommunicationExceptionExample45
{
    public static InduLink.Exceptions.InduLinkCommunicationException CreateInduLinkCommunicationException(
        string message)
    {
        return new InduLink.Exceptions.InduLinkCommunicationException(message);
    }
}
```

</details>

## InduLinkConnectionException

命名空间 `InduLink.Exceptions`。

### InduLinkConnectionException 构造函数 · 46

创建 InduLinkConnectionException 以保留失败原因，供上层区分故障类型。

`InduLinkConnectionException(string message, Exception innerException)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L44)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 描述连接错误的文本消息。 |
| `innerException` | `System.Exception` | 导致当前连接异常的内部异常。 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkConnectionException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkConnectionException(message, innerException);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConnectionExceptionExample46
{
    public static InduLink.Exceptions.InduLinkConnectionException CreateInduLinkConnectionException(
        string message,
        System.Exception innerException)
    {
        return new InduLink.Exceptions.InduLinkConnectionException(message, innerException);
    }
}
```

</details>

### InduLinkConnectionException 构造函数 · 47

创建 InduLinkConnectionException 以保留失败原因，供上层区分故障类型。

`InduLinkConnectionException(string message)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L50)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 描述连接错误的文本消息。 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkConnectionException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkConnectionException(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConnectionExceptionExample47
{
    public static InduLink.Exceptions.InduLinkConnectionException CreateInduLinkConnectionException(
        string message)
    {
        return new InduLink.Exceptions.InduLinkConnectionException(message);
    }
}
```

</details>

## InduLinkDataConversionException

命名空间 `InduLink.Exceptions`。

### InduLinkDataConversionException 构造函数 · 48

创建 InduLinkDataConversionException 以保留失败原因，供上层区分故障类型。

`InduLinkDataConversionException(string message, Exception innerException)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L139)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 描述数据转换错误的文本消息。 |
| `innerException` | `System.Exception` | 导致当前转换异常的内部异常。 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkDataConversionException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkDataConversionException(message, innerException);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDataConversionExceptionExample48
{
    public static InduLink.Exceptions.InduLinkDataConversionException CreateInduLinkDataConversionException(
        string message,
        System.Exception innerException)
    {
        return new InduLink.Exceptions.InduLinkDataConversionException(message, innerException);
    }
}
```

</details>

### InduLinkDataConversionException 构造函数 · 49

创建 InduLinkDataConversionException 以保留失败原因，供上层区分故障类型。

`InduLinkDataConversionException(string message)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L145)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 描述数据转换错误的文本消息。 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkDataConversionException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkDataConversionException(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDataConversionExceptionExample49
{
    public static InduLink.Exceptions.InduLinkDataConversionException CreateInduLinkDataConversionException(
        string message)
    {
        return new InduLink.Exceptions.InduLinkDataConversionException(message);
    }
}
```

</details>

## InduLinkDiagnosticSnapshot

命名空间 `InduLink.Diagnostics`。

### InduLinkDiagnosticSnapshot 构造函数 · 50

创建 InduLinkDiagnosticSnapshot 实例，按下表提供初始化数据。

`InduLinkDiagnosticSnapshot(string deviceId, ProtocolKind protocol, long totalOperations, long successfulOperations, long failedOperations, long timeoutCount, int consecutiveFailures, long lastOperationElapsedMilliseconds, InduLinkFailureCategory lastFailureCategory, string lastError, DateTimeOffset? lastOperationUtc, long serialPortOpenFailureCount = 0, long responseTimeoutCount = 0, long frameErrorCount = 0)` · [源码](../../InduLink.Abstractions/Diagnostics/InduLinkDiagnosticSnapshot.cs#L29)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `protocol` | `InduLink.Abstractions.ProtocolKind` | 协议标识 |
| `totalOperations` | `long` | 累计操作次数 |
| `successfulOperations` | `long` | 成功次数 |
| `failedOperations` | `long` | 失败次数 |
| `timeoutCount` | `long` | 超时次数 |
| `consecutiveFailures` | `int` | 连续失败次数 |
| `lastOperationElapsedMilliseconds` | `long` | 最近操作耗时，毫秒 |
| `lastFailureCategory` | `InduLink.Diagnostics.InduLinkFailureCategory` | 最近错误类别 |
| `lastError` | `string` | 最近一次错误摘要 |
| `lastOperationUtc` | `System.DateTimeOffset?` | 最近操作的 UTC 时间 |
| `serialPortOpenFailureCount` | `long` | 串口打开失败次数 |
| `responseTimeoutCount` | `long` | 等待应答超时次数 |
| `frameErrorCount` | `long` | 异常帧计数 |

**返回**　返回新建的 `InduLink.Diagnostics.InduLinkDiagnosticSnapshot` 实例。

**直接调用**　`var result = new InduLinkDiagnosticSnapshot(deviceId, protocol, totalOperations, successfulOperations, failedOperations, timeoutCount, consecutiveFailures, lastOperationElapsedMilliseconds, lastFailureCategory, lastError, lastOperationUtc, serialPortOpenFailureCount, responseTimeoutCount, frameErrorCount);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDiagnosticSnapshotExample50
{
    public static InduLink.Diagnostics.InduLinkDiagnosticSnapshot CreateInduLinkDiagnosticSnapshot(
        string deviceId,
        InduLink.Abstractions.ProtocolKind protocol,
        long totalOperations,
        long successfulOperations,
        long failedOperations,
        long timeoutCount,
        int consecutiveFailures,
        long lastOperationElapsedMilliseconds,
        InduLink.Diagnostics.InduLinkFailureCategory lastFailureCategory,
        string lastError,
        System.DateTimeOffset? lastOperationUtc,
        long serialPortOpenFailureCount,
        long responseTimeoutCount,
        long frameErrorCount)
    {
        return new InduLink.Diagnostics.InduLinkDiagnosticSnapshot(
            deviceId,
            protocol,
            totalOperations,
            successfulOperations,
            failedOperations,
            timeoutCount,
            consecutiveFailures,
            lastOperationElapsedMilliseconds,
            lastFailureCategory,
            lastError,
            lastOperationUtc,
            serialPortOpenFailureCount,
            responseTimeoutCount,
            frameErrorCount);
    }
}
```

</details>

### Empty · 51

创建空的诊断快照。

`static InduLinkDiagnosticSnapshot Empty(string deviceId = null, ProtocolKind protocol = 0)` · [源码](../../InduLink.Abstractions/Diagnostics/InduLinkDiagnosticSnapshot.cs#L74)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `protocol` | `InduLink.Abstractions.ProtocolKind` | 协议标识 |

**返回**　返回 `InduLink.Diagnostics.InduLinkDiagnosticSnapshot`。

**直接调用**　`var result = InduLinkDiagnosticSnapshot.Empty(deviceId, protocol);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDiagnosticSnapshotExample51
{
    public static InduLink.Diagnostics.InduLinkDiagnosticSnapshot Empty(
        string deviceId,
        InduLink.Abstractions.ProtocolKind protocol)
    {
        return InduLink.Diagnostics.InduLinkDiagnosticSnapshot.Empty(deviceId, protocol);
    }
}
```

</details>

## InduLinkDiagnosticsSnapshotExtensions

命名空间 `InduLink.Diagnostics`。

### GetDiagnosticSnapshot · 52

获取诊断快照；自定义客户端未实现诊断接口时返回空快照。

`static InduLinkDiagnosticSnapshot GetDiagnosticSnapshot(this IInduLinkClient client)` · [源码](../../InduLink.Abstractions/Diagnostics/InduLinkDiagnosticSnapshot.cs#L89)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |

**返回**　返回 `InduLink.Diagnostics.InduLinkDiagnosticSnapshot`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = client.GetDiagnosticSnapshot();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDiagnosticsSnapshotExtensionsExample52
{
    public static InduLink.Diagnostics.InduLinkDiagnosticSnapshot GetDiagnosticSnapshot(
        InduLink.Abstractions.IInduLinkClient client)
    {
        return InduLink.Diagnostics.InduLinkDiagnosticsSnapshotExtensions.GetDiagnosticSnapshot(client);
    }
}
```

</details>

## InduLinkProtocolException

命名空间 `InduLink.Exceptions`。

### InduLinkProtocolException 构造函数 · 53

创建 InduLinkProtocolException 以保留失败原因，供上层区分故障类型。

`InduLinkProtocolException(string message, Exception innerException)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L98)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 描述协议错误的文本消息。 |
| `innerException` | `System.Exception` | 导致当前协议异常的内部异常。 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkProtocolException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkProtocolException(message, innerException);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkProtocolExceptionExample53
{
    public static InduLink.Exceptions.InduLinkProtocolException CreateInduLinkProtocolException(
        string message,
        System.Exception innerException)
    {
        return new InduLink.Exceptions.InduLinkProtocolException(message, innerException);
    }
}
```

</details>

### InduLinkProtocolException 构造函数 · 54

创建 InduLinkProtocolException 以保留失败原因，供上层区分故障类型。

`InduLinkProtocolException(string message)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L104)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 描述协议错误的文本消息。 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkProtocolException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkProtocolException(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkProtocolExceptionExample54
{
    public static InduLink.Exceptions.InduLinkProtocolException CreateInduLinkProtocolException(
        string message)
    {
        return new InduLink.Exceptions.InduLinkProtocolException(message);
    }
}
```

</details>

## InduLinkQueueTimeoutException

命名空间 `InduLink.Exceptions`。

### InduLinkQueueTimeoutException 构造函数 · 55

创建 InduLinkQueueTimeoutException 以保留失败原因，供上层区分故障类型。

`InduLinkQueueTimeoutException(string message)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L8)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 诊断内容，先脱敏 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkQueueTimeoutException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkQueueTimeoutException(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkQueueTimeoutExceptionExample55
{
    public static InduLink.Exceptions.InduLinkQueueTimeoutException CreateInduLinkQueueTimeoutException(
        string message)
    {
        return new InduLink.Exceptions.InduLinkQueueTimeoutException(message);
    }
}
```

</details>

## InduLinkTimeoutException

命名空间 `InduLink.Exceptions`。

### InduLinkTimeoutException 构造函数 · 56

创建 InduLinkTimeoutException 以保留失败原因，供上层区分故障类型。

`InduLinkTimeoutException(string message, Exception innerException)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L78)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 描述超时错误的文本消息。 |
| `innerException` | `System.Exception` | 导致当前超时异常的内部异常。 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkTimeoutException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkTimeoutException(message, innerException);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTimeoutExceptionExample56
{
    public static InduLink.Exceptions.InduLinkTimeoutException CreateInduLinkTimeoutException(
        string message,
        System.Exception innerException)
    {
        return new InduLink.Exceptions.InduLinkTimeoutException(message, innerException);
    }
}
```

</details>

### InduLinkTimeoutException 构造函数 · 57

创建 InduLinkTimeoutException 以保留失败原因，供上层区分故障类型。

`InduLinkTimeoutException(string message)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L84)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 描述超时错误的文本消息。 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkTimeoutException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkTimeoutException(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTimeoutExceptionExample57
{
    public static InduLink.Exceptions.InduLinkTimeoutException CreateInduLinkTimeoutException(
        string message)
    {
        return new InduLink.Exceptions.InduLinkTimeoutException(message);
    }
}
```

</details>

## InduLinkWriteUncertainException

命名空间 `InduLink.Exceptions`。

### InduLinkWriteUncertainException 构造函数 · 58

创建 InduLinkWriteUncertainException 以保留失败原因，供上层区分故障类型。

`InduLinkWriteUncertainException(string message, Exception innerException)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L61)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 诊断内容，先脱敏 |
| `innerException` | `System.Exception` | 保留原始异常链 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkWriteUncertainException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkWriteUncertainException(message, innerException);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWriteUncertainExceptionExample58
{
    public static InduLink.Exceptions.InduLinkWriteUncertainException CreateInduLinkWriteUncertainException(
        string message,
        System.Exception innerException)
    {
        return new InduLink.Exceptions.InduLinkWriteUncertainException(message, innerException);
    }
}
```

</details>

### InduLinkWriteUncertainException 构造函数 · 59

创建 InduLinkWriteUncertainException 以保留失败原因，供上层区分故障类型。

`InduLinkWriteUncertainException(string message)` · [源码](../../InduLink.Abstractions/Exceptions/InduLinkExceptions.cs#L64)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 诊断内容，先脱敏 |

**返回**　返回新建的 `InduLink.Exceptions.InduLinkWriteUncertainException` 实例。

**注意**　保留异常链。不要丢弃原始堆栈或将错误信息当作成功结果。

**直接调用**　`var result = new InduLinkWriteUncertainException(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkWriteUncertainExceptionExample59
{
    public static InduLink.Exceptions.InduLinkWriteUncertainException CreateInduLinkWriteUncertainException(
        string message)
    {
        return new InduLink.Exceptions.InduLinkWriteUncertainException(message);
    }
}
```

</details>

## IPollingScheduler

命名空间 `InduLink.Abstractions`。

### SubscribeAsync · 60

创建并启动一个轮询订阅。

`Task<string> SubscribeAsync(IInduLinkClient client, SubscriptionRequest request, EventHandler<SubscriptionEvent> handler, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/Interfaces.cs#L88)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 被轮询的客户端。 |
| `request` | `InduLink.Abstractions.SubscriptionRequest` | 订阅配置。 |
| `handler` | `System.EventHandler<InduLink.Abstractions.SubscriptionEvent>` | 数据回调。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 取消令牌。 |

**返回**　订阅标识。

**注意**　保存订阅标识或流实例，在停止时取消订阅并释放。回调不要直接写界面。

**直接调用**　`var result = await target.SubscribeAsync(client, request, handler, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IPollingSchedulerExample60
{
    public static System.Threading.Tasks.Task<string> SubscribeAsync(
        InduLink.Abstractions.IPollingScheduler target,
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

### UnsubscribeAsync · 61

停止并移除指定轮询订阅。

`Task UnsubscribeAsync(string subscriptionId, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/Interfaces.cs#L93)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `subscriptionId` | `string` | 订阅标识。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 取消令牌。 |

**返回**　表示异步取消订阅操作的任务。

**直接调用**　`await target.UnsubscribeAsync(subscriptionId, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IPollingSchedulerExample61
{
    public static System.Threading.Tasks.Task UnsubscribeAsync(
        InduLink.Abstractions.IPollingScheduler target,
        string subscriptionId,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.UnsubscribeAsync(subscriptionId, cancellationToken);
    }
}
```

</details>

## IRegisterClient

命名空间 `InduLink.Abstractions`。

### ReadAsync · 62

按请求读取设备数据。

`Task<DataValue> ReadAsync(ReadRequest request, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L32)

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
public static class IRegisterClientExample62
{
    public static System.Threading.Tasks.Task<InduLink.Abstractions.DataValue> ReadAsync(
        InduLink.Abstractions.IRegisterClient target,
        InduLink.Abstractions.ReadRequest request,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAsync(request, cancellationToken);
    }
}
```

</details>

### ReadManyAsync · 63

批量读取所选点位，按点核对返回值。

`Task<BatchReadResult> ReadManyAsync(IReadOnlyCollection<ReadRequest> requests, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L33)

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
public static class IRegisterClientExample63
{
    public static System.Threading.Tasks.Task<InduLink.Abstractions.BatchReadResult> ReadManyAsync(
        InduLink.Abstractions.IRegisterClient target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest> requests,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadManyAsync(requests, cancellationToken);
    }
}
```

</details>

### WriteAsync · 64

按目标点的数据类型提交写入。

`Task WriteAsync(WriteRequest request, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L34)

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
public static class IRegisterClientExample64
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Abstractions.IRegisterClient target,
        InduLink.Abstractions.WriteRequest request,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteAsync(request, cancellationToken);
    }
}
```

</details>

### WriteManyAsync · 65

批量提交写入，拆包后可能部分成功。

`Task WriteManyAsync(IReadOnlyCollection<WriteRequest> requests, CancellationToken cancellationToken)` · [源码](../../InduLink.Abstractions/Abstractions/CapabilityInterfaces.cs#L35)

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
public static class IRegisterClientExample65
{
    public static System.Threading.Tasks.Task WriteManyAsync(
        InduLink.Abstractions.IRegisterClient target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.WriteRequest> requests,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteManyAsync(requests, cancellationToken);
    }
}
```

</details>

## KeyValueValue

命名空间 `InduLink.Abstractions`。

### KeyValueValue 构造函数 · 66

创建 KeyValueValue 实例，按下表提供初始化数据。

`KeyValueValue(string key, byte[] value, bool exists, DateTimeOffset timestamp)` · [源码](../../InduLink.Abstractions/Abstractions/KeyValueModels.cs#L24)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `key` | `string` | 键名或主题 |
| `value` | `byte[]` | 与声明类型匹配的值 |
| `exists` | `bool` | 目标是否存在 |
| `timestamp` | `System.DateTimeOffset` | 采集或事件时间 |

**返回**　返回新建的 `InduLink.Abstractions.KeyValueValue` 实例。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`var result = new KeyValueValue(key, value, exists, timestamp);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class KeyValueValueExample66
{
    public static InduLink.Abstractions.KeyValueValue CreateKeyValueValue(
        string key,
        byte[] value,
        bool exists,
        System.DateTimeOffset timestamp)
    {
        return new InduLink.Abstractions.KeyValueValue(key, value, exists, timestamp);
    }
}
```

</details>

## KeyValueWrite

命名空间 `InduLink.Abstractions`。

### KeyValueWrite 构造函数 · 67

创建 KeyValueWrite 实例，按下表提供初始化数据。

`KeyValueWrite(string key, byte[] value)` · [源码](../../InduLink.Abstractions/Abstractions/KeyValueModels.cs#L9)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `key` | `string` | 键名或主题 |
| `value` | `byte[]` | 与声明类型匹配的值 |

**返回**　返回新建的 `InduLink.Abstractions.KeyValueWrite` 实例。

声明或方法体中可见的异常包括 `ArgumentException`、`ArgumentNullException`。

**直接调用**　`var result = new KeyValueWrite(key, value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class KeyValueWriteExample67
{
    public static InduLink.Abstractions.KeyValueWrite CreateKeyValueWrite(
        string key,
        byte[] value)
    {
        return new InduLink.Abstractions.KeyValueWrite(key, value);
    }
}
```

</details>

## NullInduLinkLogger

命名空间 `InduLink.Diagnostics`。

### Error · 68

错误日志 — 不执行任何操作。

`void Error(string message, Exception exception)` · [源码](../../InduLink.Abstractions/Diagnostics/Logging.cs#L101)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 被忽略的错误消息。 |
| `exception` | `System.Exception` | 被忽略的异常实例。 |

**返回**　同步执行，无返回值。

**直接调用**　`target.Error(message, exception);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class NullInduLinkLoggerExample68
{
    public static void Error(
        InduLink.Diagnostics.NullInduLinkLogger target,
        string message,
        System.Exception exception)
    {
        target.Error(message, exception);
    }
}
```

</details>

### Info · 69

信息日志 — 不执行任何操作。

`void Info(string message)` · [源码](../../InduLink.Abstractions/Diagnostics/Logging.cs#L84)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 被忽略的信息消息。 |

**返回**　同步执行，无返回值。

**直接调用**　`target.Info(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class NullInduLinkLoggerExample69
{
    public static void Info(
        InduLink.Diagnostics.NullInduLinkLogger target,
        string message)
    {
        target.Info(message);
    }
}
```

</details>

### Trace · 70

跟踪日志 — 不执行任何操作。

`void Trace(string message)` · [源码](../../InduLink.Abstractions/Diagnostics/Logging.cs#L76)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 被忽略的跟踪消息。 |

**返回**　同步执行，无返回值。

**直接调用**　`target.Trace(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class NullInduLinkLoggerExample70
{
    public static void Trace(
        InduLink.Diagnostics.NullInduLinkLogger target,
        string message)
    {
        target.Trace(message);
    }
}
```

</details>

### Warn · 71

警告日志 — 不执行任何操作。

`void Warn(string message)` · [源码](../../InduLink.Abstractions/Diagnostics/Logging.cs#L92)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 被忽略的警告消息。 |

**返回**　同步执行，无返回值。

**直接调用**　`target.Warn(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class NullInduLinkLoggerExample71
{
    public static void Warn(
        InduLink.Diagnostics.NullInduLinkLogger target,
        string message)
    {
        target.Warn(message);
    }
}
```

</details>

## OperationFailureSnapshot

命名空间 `InduLink.Diagnostics`。

### OperationFailureSnapshot 构造函数 · 72

只保留最近一次失败的分类和时序，避免长期持有驱动异常及报文。

`OperationFailureSnapshot(DateTimeOffset OccurredUtc, InduLinkFailureCategory Category, long ElapsedMilliseconds, bool IsTimeout, bool IsQueueTimeout)` · [源码](../../InduLink.Abstractions/Diagnostics/InduLinkDiagnosticSnapshot.cs#L19)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `OccurredUtc` | `System.DateTimeOffset` | 错误发生时间，UTC |
| `Category` | `InduLink.Diagnostics.InduLinkFailureCategory` | 故障分类 |
| `ElapsedMilliseconds` | `long` | 操作耗时，毫秒 |
| `IsTimeout` | `bool` | 是否发生超时 |
| `IsQueueTimeout` | `bool` | 是否在排队阶段超时 |

**返回**　返回新建的 `InduLink.Diagnostics.OperationFailureSnapshot` 实例。

**直接调用**　`var result = new OperationFailureSnapshot(OccurredUtc, Category, ElapsedMilliseconds, IsTimeout, IsQueueTimeout);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class OperationFailureSnapshotExample72
{
    public static InduLink.Diagnostics.OperationFailureSnapshot CreateOperationFailureSnapshot(
        System.DateTimeOffset OccurredUtc,
        InduLink.Diagnostics.InduLinkFailureCategory Category,
        long ElapsedMilliseconds,
        bool IsTimeout,
        bool IsQueueTimeout)
    {
        return new InduLink.Diagnostics.OperationFailureSnapshot(
            OccurredUtc,
            Category,
            ElapsedMilliseconds,
            IsTimeout,
            IsQueueTimeout);
    }
}
```

</details>

## ProtocolCapabilities

命名空间 `InduLink.Abstractions`。

### ProtocolCapabilities 构造函数 · 73

创建 ProtocolCapabilities 实例，按下表提供初始化数据。

`ProtocolCapabilities(ProtocolKind kind, string displayName, bool supportsRead = true, bool supportsWrite = true, bool supportsBatchRead = true, bool supportsBatchWrite = true, bool supportsOptimizedBatchRead = false, bool supportsOptimizedBatchWrite = false, bool supportsSubscriptions = true, bool supportsBitAddress = false, bool supportsString = false, bool supportsByteArray = false, bool supportsRawTransport = false, bool supportsConnectionDiagnostics = true, bool supportsNativeAsync = true, int maxReadItems = 1, int maxWriteItems = 1, int maxAddressSpan = 1, int maxPduBytes = 0, TimeSpan? recommendedMinPollingInterval = null, TimeSpan? defaultOperationTimeout = null, IReadOnlyDictionary<string, string> extensions = null, bool supportsNativeSubscriptions = false, ProtocolCapability? capabilityFlags = null)` · [源码](../../InduLink.Abstractions/Abstractions/ProtocolCapabilities.cs#L24)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `kind` | `InduLink.Abstractions.ProtocolKind` | 协议类型 |
| `displayName` | `string` | 供用户识别的显示名称 |
| `supportsRead` | `bool` | 标记 supportsRead 是否成立，依据实际能力或当前状态提供 |
| `supportsWrite` | `bool` | 标记 supportsWrite 是否成立，依据实际能力或当前状态提供 |
| `supportsBatchRead` | `bool` | 标记 supportsBatchRead 是否成立，依据实际能力或当前状态提供 |
| `supportsBatchWrite` | `bool` | 标记 supportsBatchWrite 是否成立，依据实际能力或当前状态提供 |
| `supportsOptimizedBatchRead` | `bool` | 标记 supportsOptimizedBatchRead 是否成立，依据实际能力或当前状态提供 |
| `supportsOptimizedBatchWrite` | `bool` | 标记 supportsOptimizedBatchWrite 是否成立，依据实际能力或当前状态提供 |
| `supportsSubscriptions` | `bool` | 标记 supportsSubscriptions 是否成立，依据实际能力或当前状态提供 |
| `supportsBitAddress` | `bool` | 标记 supportsBitAddress 是否成立，依据实际能力或当前状态提供 |
| `supportsString` | `bool` | 标记 supportsString 是否成立，依据实际能力或当前状态提供 |
| `supportsByteArray` | `bool` | 标记 supportsByteArray 是否成立，依据实际能力或当前状态提供 |
| `supportsRawTransport` | `bool` | 标记 supportsRawTransport 是否成立，依据实际能力或当前状态提供 |
| `supportsConnectionDiagnostics` | `bool` | 标记 supportsConnectionDiagnostics 是否成立，依据实际能力或当前状态提供 |
| `supportsNativeAsync` | `bool` | 标记 supportsNativeAsync 是否成立，依据实际能力或当前状态提供 |
| `maxReadItems` | `int` | 单次读取项数上限 |
| `maxWriteItems` | `int` | 单次写入项数上限 |
| `maxAddressSpan` | `int` | 单组允许的最大地址跨度 |
| `maxPduBytes` | `int` | 单报文 PDU 字节上限 |
| `recommendedMinPollingInterval` | `System.TimeSpan?` | 允许配置轮询时需核对的最小周期 |
| `defaultOperationTimeout` | `System.TimeSpan?` | 操作默认等待时间 |
| `extensions` | `System.Collections.Generic.IReadOnlyDictionary<string, string>` | 协议扩展设置 |
| `supportsNativeSubscriptions` | `bool` | 标记 supportsNativeSubscriptions 是否成立，依据实际能力或当前状态提供 |
| `capabilityFlags` | `InduLink.Abstractions.ProtocolCapability?` | 能力标记组合 |

**返回**　返回新建的 `InduLink.Abstractions.ProtocolCapabilities` 实例。

声明或方法体中可见的异常包括 `ArgumentException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new ProtocolCapabilities(kind, displayName, supportsRead, supportsWrite, supportsBatchRead, supportsBatchWrite, supportsOptimizedBatchRead, supportsOptimizedBatchWrite, supportsSubscriptions, supportsBitAddress, supportsString, supportsByteArray, supportsRawTransport, supportsConnectionDiagnostics, supportsNativeAsync, maxReadItems, maxWriteItems, maxAddressSpan, maxPduBytes, recommendedMinPollingInterval, defaultOperationTimeout, extensions, supportsNativeSubscriptions, capabilityFlags);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ProtocolCapabilitiesExample73
{
    public static InduLink.Abstractions.ProtocolCapabilities CreateProtocolCapabilities(
        InduLink.Abstractions.ProtocolKind kind,
        string displayName,
        bool supportsRead,
        bool supportsWrite,
        bool supportsBatchRead,
        bool supportsBatchWrite,
        bool supportsOptimizedBatchRead,
        bool supportsOptimizedBatchWrite,
        bool supportsSubscriptions,
        bool supportsBitAddress,
        bool supportsString,
        bool supportsByteArray,
        bool supportsRawTransport,
        bool supportsConnectionDiagnostics,
        bool supportsNativeAsync,
        int maxReadItems,
        int maxWriteItems,
        int maxAddressSpan,
        int maxPduBytes,
        System.TimeSpan? recommendedMinPollingInterval,
        System.TimeSpan? defaultOperationTimeout,
        System.Collections.Generic.IReadOnlyDictionary<string, string> extensions,
        bool supportsNativeSubscriptions,
        InduLink.Abstractions.ProtocolCapability? capabilityFlags)
    {
        return new InduLink.Abstractions.ProtocolCapabilities(
            kind,
            displayName,
            supportsRead,
            supportsWrite,
            supportsBatchRead,
            supportsBatchWrite,
            supportsOptimizedBatchRead,
            supportsOptimizedBatchWrite,
            supportsSubscriptions,
            supportsBitAddress,
            supportsString,
            supportsByteArray,
            supportsRawTransport,
            supportsConnectionDiagnostics,
            supportsNativeAsync,
            maxReadItems,
            maxWriteItems,
            maxAddressSpan,
            maxPduBytes,
            recommendedMinPollingInterval,
            defaultOperationTimeout,
            extensions,
            supportsNativeSubscriptions,
            capabilityFlags);
    }
}
```

</details>

### ForProtocol · 74

按协议取得默认能力描述，用于检查批量、订阅和最小推荐周期。

`static ProtocolCapabilities ForProtocol(ProtocolKind kind)` · [源码](../../InduLink.Abstractions/Abstractions/ProtocolCapabilities.cs#L124)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `kind` | `InduLink.Abstractions.ProtocolKind` | 协议类型 |

**返回**　返回 `InduLink.Abstractions.ProtocolCapabilities`。

**直接调用**　`var result = ProtocolCapabilities.ForProtocol(kind);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ProtocolCapabilitiesExample74
{
    public static InduLink.Abstractions.ProtocolCapabilities ForProtocol(
        InduLink.Abstractions.ProtocolKind kind)
    {
        return InduLink.Abstractions.ProtocolCapabilities.ForProtocol(kind);
    }
}
```

</details>

## ReadRequest

命名空间 `InduLink.Abstractions`。

### ReadRequest 构造函数 · 75

初始化读取请求。

`ReadRequest(string deviceId, string address, DataType dataType, ushort length = 1, TimeSpan? timeout = null)` · [源码](../../InduLink.Abstractions/Abstractions/Models.cs#L15)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceId` | `string` | 目标设备标识。 |
| `address` | `string` | 协议地址，例如 Modbus 的保持寄存器地址。 |
| `dataType` | `InduLink.Abstractions.DataType` | 期望解码成的数据类型。 |
| `length` | `ushort` | 字符串或字节数组等变长数据的读取长度。 |
| `timeout` | `System.TimeSpan?` | 本次操作的可选超时时间；为空时使用客户端默认值。 |

**返回**　返回新建的 `InduLink.Abstractions.ReadRequest` 实例。

声明或方法体中可见的异常包括 `ArgumentException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new ReadRequest(deviceId, address, dataType, length, timeout);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ReadRequestExample75
{
    public static InduLink.Abstractions.ReadRequest CreateReadRequest(
        string deviceId,
        string address,
        InduLink.Abstractions.DataType dataType,
        ushort length,
        System.TimeSpan? timeout)
    {
        return new InduLink.Abstractions.ReadRequest(deviceId, address, dataType, length, timeout);
    }
}
```

</details>

## SubscriptionEvent

命名空间 `InduLink.Abstractions`。

### SubscriptionEvent 构造函数 · 76

初始化订阅事件参数。

`SubscriptionEvent(string subscriptionId, IReadOnlyList<DataValue> values, DateTimeOffset timestamp)` · [源码](../../InduLink.Abstractions/Abstractions/Models.cs#L170)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `subscriptionId` | `string` | 订阅标识。 |
| `values` | `System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.DataValue>` | 本次轮询读取的数据值列表。 |
| `timestamp` | `System.DateTimeOffset` | 事件生成时间。 |

**返回**　返回新建的 `InduLink.Abstractions.SubscriptionEvent` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new SubscriptionEvent(subscriptionId, values, timestamp);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SubscriptionEventExample76
{
    public static InduLink.Abstractions.SubscriptionEvent CreateSubscriptionEvent(
        string subscriptionId,
        System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.DataValue> values,
        System.DateTimeOffset timestamp)
    {
        return new InduLink.Abstractions.SubscriptionEvent(subscriptionId, values, timestamp);
    }
}
```

</details>

## SubscriptionRequest

命名空间 `InduLink.Abstractions`。

### SubscriptionRequest 构造函数 · 77

初始化订阅请求。

`SubscriptionRequest(string subscriptionKey, string deviceId, IReadOnlyCollection<ReadRequest> items, TimeSpan interval, bool reportOnChangeOnly)` · [源码](../../InduLink.Abstractions/Abstractions/Models.cs#L88)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `subscriptionKey` | `string` | 调用方提供的订阅业务键。 |
| `deviceId` | `string` | 被轮询的设备标识。 |
| `items` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest>` | 每轮需要读取的项目。 |
| `interval` | `System.TimeSpan` | 两轮读取之间的时间间隔。 |
| `reportOnChangeOnly` | `bool` | 是否仅在读取结果变化时上报事件。 |

**返回**　返回新建的 `InduLink.Abstractions.SubscriptionRequest` 实例。

声明或方法体中可见的异常包括 `ArgumentException`、`ArgumentNullException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new SubscriptionRequest(subscriptionKey, deviceId, items, interval, reportOnChangeOnly);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SubscriptionRequestExample77
{
    public static InduLink.Abstractions.SubscriptionRequest CreateSubscriptionRequest(
        string subscriptionKey,
        string deviceId,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest> items,
        System.TimeSpan interval,
        bool reportOnChangeOnly)
    {
        return new InduLink.Abstractions.SubscriptionRequest(
            subscriptionKey,
            deviceId,
            items,
            interval,
            reportOnChangeOnly);
    }
}
```

</details>

## TraceInduLinkLogger

命名空间 `InduLink.Diagnostics`。

### Error · 78

记录错误日志，包含异常的详细信息。 委托给 Object[])， 将消息与异常组合输出，便于后续排查问题。

`void Error(string message, Exception exception)` · [源码](../../InduLink.Abstractions/Diagnostics/Logging.cs#L141)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 描述错误的文本消息。 |
| `exception` | `System.Exception` | 与错误关联的异常实例。 |

**返回**　同步执行，无返回值。

**直接调用**　`target.Error(message, exception);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TraceInduLinkLoggerExample78
{
    public static void Error(
        InduLink.Diagnostics.TraceInduLinkLogger target,
        string message,
        System.Exception exception)
    {
        target.Error(message, exception);
    }
}
```

</details>

### Info · 79

记录信息日志。 委托给 String)。

`void Info(string message)` · [源码](../../InduLink.Abstractions/Diagnostics/Logging.cs#L125)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 要记录的信息消息。 |

**返回**　同步执行，无返回值。

**直接调用**　`target.Info(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TraceInduLinkLoggerExample79
{
    public static void Info(
        InduLink.Diagnostics.TraceInduLinkLogger target,
        string message)
    {
        target.Info(message);
    }
}
```

</details>

### Trace · 80

记录跟踪日志。 委托给 String)。

`void Trace(string message)` · [源码](../../InduLink.Abstractions/Diagnostics/Logging.cs#L118)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 要记录的跟踪消息。 |

**返回**　同步执行，无返回值。

**直接调用**　`target.Trace(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TraceInduLinkLoggerExample80
{
    public static void Trace(
        InduLink.Diagnostics.TraceInduLinkLogger target,
        string message)
    {
        target.Trace(message);
    }
}
```

</details>

### Warn · 81

记录警告日志。 委托给 String)。

`void Warn(string message)` · [源码](../../InduLink.Abstractions/Diagnostics/Logging.cs#L132)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 要记录的警告消息。 |

**返回**　同步执行，无返回值。

**直接调用**　`target.Warn(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TraceInduLinkLoggerExample81
{
    public static void Warn(
        InduLink.Diagnostics.TraceInduLinkLogger target,
        string message)
    {
        target.Warn(message);
    }
}
```

</details>

## WriteRequest

命名空间 `InduLink.Abstractions`。

### WriteRequest 构造函数 · 82

初始化写入请求。

`WriteRequest(string deviceId, string address, DataType dataType, object value, ushort length = 1, TimeSpan? timeout = null)` · [源码](../../InduLink.Abstractions/Abstractions/Models.cs#L50)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceId` | `string` | 目标设备标识。 |
| `address` | `string` | 目标协议地址。 |
| `dataType` | `InduLink.Abstractions.DataType` | 写入值的数据类型。 |
| `value` | `object` | 待写入的值。 |
| `length` | `ushort` | 字符串或字节数组等变长数据的写入长度。 |
| `timeout` | `System.TimeSpan?` | 本次操作的可选超时时间；为空时使用客户端默认值。 |

**返回**　返回新建的 `InduLink.Abstractions.WriteRequest` 实例。

声明或方法体中可见的异常包括 `ArgumentException`、`ArgumentNullException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new WriteRequest(deviceId, address, dataType, value, length, timeout);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class WriteRequestExample82
{
    public static InduLink.Abstractions.WriteRequest CreateWriteRequest(
        string deviceId,
        string address,
        InduLink.Abstractions.DataType dataType,
        object value,
        ushort length,
        System.TimeSpan? timeout)
    {
        return new InduLink.Abstractions.WriteRequest(deviceId, address, dataType, value, length, timeout);
    }
}
```

</details>
