# InduLink.Storage 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../sdk-recipes.md#历史数据) · [异常处理](troubleshooting.md)

引用 `InduLink.Storage`。下面按声明类型列出 49 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [BufferedInduLinkDataRecorder](#bufferedindulinkdatarecorder) · 6 项
- [CsvHistoryExporter](#csvhistoryexporter) · 3 项
- [IInduLinkDataStore](#iindulinkdatastore) · 4 项
- [IInduLinkHistoryManagementStore](#iindulinkhistorymanagementstore) · 4 项
- [IInduLinkHistoryStore](#iindulinkhistorystore) · 2 项
- [InduLinkDataRecord](#indulinkdatarecord) · 2 项
- [IProductionSink](#iproductionsink) · 1 项
- [LogDisplayEntry](#logdisplayentry) · 3 项
- [LogDisplayHelper](#logdisplayhelper) · 6 项
- [LogDisplayWarningEventArgs](#logdisplaywarningeventargs) · 1 项
- [ProductionOutbox](#productionoutbox) · 4 项
- [SqlServerInduLinkDataStore](#sqlserverindulinkdatastore) · 12 项
- [StoragePathProvider](#storagepathprovider) · 1 项

## BufferedInduLinkDataRecorder

命名空间 `InduLink.Storage`。

### BufferedInduLinkDataRecorder 构造函数 · 1

创建后台记录器，但此时还没有连接数据库或启动后台任务。 调用方必须继续调用 CancellationToken)。

`BufferedInduLinkDataRecorder(IInduLinkDataStore store, BufferedDataRecorderOptions options = null, IInduLinkLogger logger = null)` · [源码](../../InduLink.Storage/Storage/BufferedInduLinkDataRecorder.cs#L87)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `store` | `InduLink.Storage.IInduLinkDataStore` | 存储实例 |
| `options` | `InduLink.Storage.BufferedDataRecorderOptions` | 本次操作的配置，见参数类型定义 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回新建的 `InduLink.Storage.BufferedInduLinkDataRecorder` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new BufferedInduLinkDataRecorder(store, options, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BufferedInduLinkDataRecorderExample1
{
    public static InduLink.Storage.BufferedInduLinkDataRecorder CreateBufferedInduLinkDataRecorder(
        InduLink.Storage.IInduLinkDataStore store,
        InduLink.Storage.BufferedDataRecorderOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return new InduLink.Storage.BufferedInduLinkDataRecorder(store, options, logger);
    }
}
```

</details>

### Dispose · 2

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Storage/Storage/BufferedInduLinkDataRecorder.cs#L227)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BufferedInduLinkDataRecorderExample2
{
    public static void DisposeTarget(
        InduLink.Storage.BufferedInduLinkDataRecorder target)
    {
        target.Dispose();
    }
}
```

</details>

### GetSnapshot · 3

取得当前状态的只读视图。

`BufferedRecorderSnapshot GetSnapshot()` · [源码](../../InduLink.Storage/Storage/BufferedInduLinkDataRecorder.cs#L179)

无需传入参数。

**返回**　返回 `InduLink.Storage.BufferedRecorderSnapshot`。

**直接调用**　`var result = target.GetSnapshot();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BufferedInduLinkDataRecorderExample3
{
    public static InduLink.Storage.BufferedRecorderSnapshot GetSnapshot(
        InduLink.Storage.BufferedInduLinkDataRecorder target)
    {
        return target.GetSnapshot();
    }
}
```

</details>

### StartAsync · 4

检查数据库、创建表并启动后台写入任务。 只有初始化成功后才启动消费者，避免把数据放入一个永远无法写出的队列。

`Task StartAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/BufferedInduLinkDataRecorder.cs#L108)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

声明或方法体中可见的异常包括 `ObjectDisposedException`、`InvalidOperationException`。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BufferedInduLinkDataRecorderExample4
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Storage.BufferedInduLinkDataRecorder target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 5

停止接收新数据，并等待队列中的记录写完。 这叫“优雅停止”：应用退出时先禁止入队，再把已经采集的数据排空，减少停机丢数。

`Task StopAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/BufferedInduLinkDataRecorder.cs#L195)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BufferedInduLinkDataRecorderExample5
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Storage.BufferedInduLinkDataRecorder target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

### TryRecord · 6

非阻塞地把一批读取结果加入写库队列。 “非阻塞”是这里最重要的约束：该方法可能直接运行在 PLC 轮询回调中， 因此不能等待数据库，也不能在队列满时停住通信线程。

`bool TryRecord(ProtocolKind protocol, string deviceId, IReadOnlyCollection<DataValue> values)` · [源码](../../InduLink.Storage/Storage/BufferedInduLinkDataRecorder.cs#L141)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `protocol` | `InduLink.Abstractions.ProtocolKind` | 协议标识 |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `values` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.DataValue>` | 多个值或结果，核对顺序和类型 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**直接调用**　`var result = target.TryRecord(protocol, deviceId, values);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class BufferedInduLinkDataRecorderExample6
{
    public static bool TryRecord(
        InduLink.Storage.BufferedInduLinkDataRecorder target,
        InduLink.Abstractions.ProtocolKind protocol,
        string deviceId,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.DataValue> values)
    {
        return target.TryRecord(protocol, deviceId, values);
    }
}
```

</details>

## CsvHistoryExporter

命名空间 `InduLink.Storage`。

### ExportAsync · 7

将一组历史记录异步写入 CSV 文件流。

`static Task ExportAsync(IEnumerable<InduLinkDataRecord> records, Stream stream, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/CsvHistoryExporter.cs#L32)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `records` | `System.Collections.Generic.IEnumerable<InduLink.Storage.InduLinkDataRecord>` | 待导出的记录集合。 |
| `stream` | `System.IO.Stream` | 目标可写流（不负责关闭）。 |
| `cancellationToken` | `System.Threading.CancellationToken` | 取消令牌。 |

**返回**　在调用处 await，完成时没有额外返回值。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await CsvHistoryExporter.ExportAsync(records, stream, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class CsvHistoryExporterExample7
{
    public static System.Threading.Tasks.Task ExportAsync(
        System.Collections.Generic.IEnumerable<InduLink.Storage.InduLinkDataRecord> records,
        System.IO.Stream stream,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Storage.CsvHistoryExporter.ExportAsync(records, stream, cancellationToken);
    }
}
```

</details>

### ExportToBytes · 8

同步导出为 CSV 字节（适合小数据集或内存操作）。

`static byte[] ExportToBytes(IEnumerable<InduLinkDataRecord> records)` · [源码](../../InduLink.Storage/Storage/CsvHistoryExporter.cs#L86)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `records` | `System.Collections.Generic.IEnumerable<InduLink.Storage.InduLinkDataRecord>` | 一批历史或生产记录 |

**返回**　返回 `byte[]`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = CsvHistoryExporter.ExportToBytes(records);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class CsvHistoryExporterExample8
{
    public static byte[] ExportToBytes(
        System.Collections.Generic.IEnumerable<InduLink.Storage.InduLinkDataRecord> records)
    {
        return InduLink.Storage.CsvHistoryExporter.ExportToBytes(records);
    }
}
```

</details>

### WriteBatchAsync · 9

向同一流分批追加记录；首批设置 includeHeader=true，后续批次设置 false。

`static Task WriteBatchAsync(IEnumerable<InduLinkDataRecord> records, Stream stream, bool includeHeader, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/CsvHistoryExporter.cs#L44)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `records` | `System.Collections.Generic.IEnumerable<InduLink.Storage.InduLinkDataRecord>` | 一批历史或生产记录 |
| `stream` | `System.IO.Stream` | 读写数据流 |
| `includeHeader` | `bool` | 是否输出列名 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await CsvHistoryExporter.WriteBatchAsync(records, stream, includeHeader, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class CsvHistoryExporterExample9
{
    public static System.Threading.Tasks.Task WriteBatchAsync(
        System.Collections.Generic.IEnumerable<InduLink.Storage.InduLinkDataRecord> records,
        System.IO.Stream stream,
        bool includeHeader,
        System.Threading.CancellationToken cancellationToken)
    {
        return InduLink.Storage.CsvHistoryExporter.WriteBatchAsync(
            records,
            stream,
            includeHeader,
            cancellationToken);
    }
}
```

</details>

## IInduLinkDataStore

命名空间 `InduLink.Storage`。

### DeleteAsync · 10

按条件删除历史记录，返回实际删除的行数。

`Task<int> DeleteAsync(HistoryQueryFilter filter, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/DatabaseStorage.cs#L198)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filter` | `InduLink.Storage.HistoryQueryFilter` | 查询条件，删除前先以同条件查询 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `int`。

**注意**　此调用改变外部状态。执行前确认目标、权限和恢复方案。

**直接调用**　`var result = await target.DeleteAsync(filter, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkDataStoreExample10
{
    public static System.Threading.Tasks.Task<int> DeleteAsync(
        InduLink.Storage.IInduLinkDataStore target,
        InduLink.Storage.HistoryQueryFilter filter,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DeleteAsync(filter, cancellationToken);
    }
}
```

</details>

### InitializeAsync · 11

检查数据库连接并创建存储所需的数据表。 该方法可以重复调用；表已经存在时不会重复创建。

`Task InitializeAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/DatabaseStorage.cs#L182)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.InitializeAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkDataStoreExample11
{
    public static System.Threading.Tasks.Task InitializeAsync(
        InduLink.Storage.IInduLinkDataStore target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.InitializeAsync(cancellationToken);
    }
}
```

</details>

### QueryAsync · 12

按条件查询历史记录，结果按时间降序排列。

`Task<IReadOnlyList<InduLinkDataRecord>> QueryAsync(HistoryQueryFilter filter, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/DatabaseStorage.cs#L193)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filter` | `InduLink.Storage.HistoryQueryFilter` | 查询条件，删除前先以同条件查询 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>`。

**注意**　限制查询范围。数据库记录的采集时间可能早于当前连接会话。

**直接调用**　`var result = await target.QueryAsync(filter, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkDataStoreExample12
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>> QueryAsync(
        InduLink.Storage.IInduLinkDataStore target,
        InduLink.Storage.HistoryQueryFilter filter,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.QueryAsync(filter, cancellationToken);
    }
}
```

</details>

### WriteAsync · 13

向已初始化的历史库写入记录。失败后按业务键核对是否已经落库。

`Task WriteAsync(IReadOnlyCollection<InduLinkDataRecord> records, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/DatabaseStorage.cs#L188)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `records` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Storage.InduLinkDataRecord>` | 一批历史或生产记录 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.WriteAsync(records, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkDataStoreExample13
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Storage.IInduLinkDataStore target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Storage.InduLinkDataRecord> records,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteAsync(records, cancellationToken);
    }
}
```

</details>

## IInduLinkHistoryManagementStore

命名空间 `InduLink.Storage`。

### GetFilterOptionsAsync · 14

加载历史查询可选筛选项。

`Task<HistoryFilterOptions> GetFilterOptionsAsync(string deviceId, int maxItems, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/DatabaseStorage.cs#L164)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `maxItems` | `int` | 项目数上限 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Storage.HistoryFilterOptions`。

**直接调用**　`var result = await target.GetFilterOptionsAsync(deviceId, maxItems, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkHistoryManagementStoreExample14
{
    public static System.Threading.Tasks.Task<InduLink.Storage.HistoryFilterOptions> GetFilterOptionsAsync(
        InduLink.Storage.IInduLinkHistoryManagementStore target,
        string deviceId,
        int maxItems,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetFilterOptionsAsync(deviceId, maxItems, cancellationToken);
    }
}
```

</details>

### GetLatestValuesAsync · 15

读取各点最近记录，仍需判断采集时间和质量。

`Task<IReadOnlyList<InduLinkDataRecord>> GetLatestValuesAsync(HistoryQueryFilter filter, int maxRows, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/DatabaseStorage.cs#L165)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filter` | `InduLink.Storage.HistoryQueryFilter` | 查询条件，删除前先以同条件查询 |
| `maxRows` | `int` | 最多返回的行数 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>`。

**注意**　限制查询范围。数据库记录的采集时间可能早于当前连接会话。

**直接调用**　`var result = await target.GetLatestValuesAsync(filter, maxRows, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkHistoryManagementStoreExample15
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>> GetLatestValuesAsync(
        InduLink.Storage.IInduLinkHistoryManagementStore target,
        InduLink.Storage.HistoryQueryFilter filter,
        int maxRows,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetLatestValuesAsync(filter, maxRows, cancellationToken);
    }
}
```

</details>

### GetSummaryAsync · 16

按条件统计历史数据。

`Task<HistorySummary> GetSummaryAsync(HistoryQueryFilter filter, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/DatabaseStorage.cs#L163)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filter` | `InduLink.Storage.HistoryQueryFilter` | 查询条件，删除前先以同条件查询 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Storage.HistorySummary`。

**直接调用**　`var result = await target.GetSummaryAsync(filter, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkHistoryManagementStoreExample16
{
    public static System.Threading.Tasks.Task<InduLink.Storage.HistorySummary> GetSummaryAsync(
        InduLink.Storage.IInduLinkHistoryManagementStore target,
        InduLink.Storage.HistoryQueryFilter filter,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetSummaryAsync(filter, cancellationToken);
    }
}
```

</details>

### QueryPageAsync · 17

按筛选和分页参数查询历史记录，检查页码和页大小。

`Task<HistoryPageResult> QueryPageAsync(HistoryPageRequest request, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/DatabaseStorage.cs#L162)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Storage.HistoryPageRequest` | 包含目标和操作参数的请求 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Storage.HistoryPageResult`。

**注意**　限制查询范围。数据库记录的采集时间可能早于当前连接会话。

**直接调用**　`var result = await target.QueryPageAsync(request, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkHistoryManagementStoreExample17
{
    public static System.Threading.Tasks.Task<InduLink.Storage.HistoryPageResult> QueryPageAsync(
        InduLink.Storage.IInduLinkHistoryManagementStore target,
        InduLink.Storage.HistoryPageRequest request,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.QueryPageAsync(request, cancellationToken);
    }
}
```

</details>

## IInduLinkHistoryStore

命名空间 `InduLink.Storage`。

### ReadAfterAsync · 18

读取指定 Id 之后的记录，按 Id 升序，用于增量刷新。

`Task<IReadOnlyList<InduLinkDataRecord>> ReadAfterAsync(long afterId, int maxRows, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/DatabaseStorage.cs#L211)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `afterId` | `long` | 已处理记录的 ID，查询不含本条 |
| `maxRows` | `int` | 最多返回的行数 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>`。

**直接调用**　`var result = await target.ReadAfterAsync(afterId, maxRows, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkHistoryStoreExample18
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>> ReadAfterAsync(
        InduLink.Storage.IInduLinkHistoryStore target,
        long afterId,
        int maxRows,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAfterAsync(afterId, maxRows, cancellationToken);
    }
}
```

</details>

### ReadLatestAsync · 19

读取最新的若干条历史记录，按 Id 降序。

`Task<IReadOnlyList<InduLinkDataRecord>> ReadLatestAsync(int maxRows, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/DatabaseStorage.cs#L208)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `maxRows` | `int` | 最多返回的行数 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>`。

**注意**　限制查询范围。数据库记录的采集时间可能早于当前连接会话。

**直接调用**　`var result = await target.ReadLatestAsync(maxRows, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkHistoryStoreExample19
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>> ReadLatestAsync(
        InduLink.Storage.IInduLinkHistoryStore target,
        int maxRows,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadLatestAsync(maxRows, cancellationToken);
    }
}
```

</details>

## InduLinkDataRecord

命名空间 `InduLink.Storage`。

### FormatValueStatic · 20

将任意值对象转换为适合显示或存储的字符串。 这是 SDK 提供的统一格式化入口，供外部调用（例如 Demo 的 FormatHelper）。

`static string FormatValueStatic(object value)` · [源码](../../InduLink.Storage/Storage/DatabaseStorage.cs#L80)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `value` | `object` | 与声明类型匹配的值 |

**返回**　返回 `string`。

**直接调用**　`var result = InduLinkDataRecord.FormatValueStatic(value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDataRecordExample20
{
    public static string FormatValueStatic(
        object value)
    {
        return InduLink.Storage.InduLinkDataRecord.FormatValueStatic(value);
    }
}
```

</details>

### FromDataValue · 21

把 SDK 的读取结果转换为不依赖具体 PLC 类型的数据库记录。 这个转换在数据进入后台队列之前完成，后台写库线程只需要处理统一模型。

`static InduLinkDataRecord FromDataValue(ProtocolKind protocol, string deviceId, DataValue value)` · [源码](../../InduLink.Storage/Storage/DatabaseStorage.cs#L56)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `protocol` | `InduLink.Abstractions.ProtocolKind` | 协议标识 |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `value` | `InduLink.Abstractions.DataValue` | 与声明类型匹配的值 |

**返回**　返回 `InduLink.Storage.InduLinkDataRecord`。

声明或方法体中可见的异常包括 `ArgumentException`、`ArgumentNullException`。

**直接调用**　`var result = InduLinkDataRecord.FromDataValue(protocol, deviceId, value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDataRecordExample21
{
    public static InduLink.Storage.InduLinkDataRecord FromDataValue(
        InduLink.Abstractions.ProtocolKind protocol,
        string deviceId,
        InduLink.Abstractions.DataValue value)
    {
        return InduLink.Storage.InduLinkDataRecord.FromDataValue(protocol, deviceId, value);
    }
}
```

</details>

## IProductionSink

命名空间 `InduLink.Storage`。

### SaveOnceAsync · 22

按事件 ID 幂等保存一组生产记录，接收端必须防重。

`Task SaveOnceAsync(string event_id, IReadOnlyList<InduLinkDataRecord> records, CancellationToken token)` · [源码](../../InduLink.Storage/Storage/ProductionOutbox.cs#L15)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `event_id` | `string` | 业务事件唯一编号，重试沿用同一编号 |
| `records` | `System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>` | 一批历史或生产记录 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　事件 ID 必须稳定，重复投递时接收端仍需幂等。

**直接调用**　`await target.SaveOnceAsync(event_id, records, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IProductionSinkExample22
{
    public static System.Threading.Tasks.Task SaveOnceAsync(
        InduLink.Storage.IProductionSink target,
        string event_id,
        System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord> records,
        System.Threading.CancellationToken token)
    {
        return target.SaveOnceAsync(event_id, records, token);
    }
}
```

</details>

## LogDisplayEntry

命名空间 `InduLink.Storage`。

### LogDisplayEntry 构造函数 · 23

创建 LogDisplayEntry 实例，按下表提供初始化数据。

`LogDisplayEntry(DateTimeOffset timestamp, string channel, LogDisplayLevel level, string message, Exception exception = null)` · [源码](../../InduLink.Storage/Storage/LogDisplayHelper.cs#L25)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `timestamp` | `System.DateTimeOffset` | 采集或事件时间 |
| `channel` | `string` | 日志通道 |
| `level` | `InduLink.Storage.LogDisplayLevel` | 日志级别 |
| `message` | `string` | 诊断内容，先脱敏 |
| `exception` | `System.Exception` | 原始异常 |

**返回**　返回新建的 `InduLink.Storage.LogDisplayEntry` 实例。

**直接调用**　`var result = new LogDisplayEntry(timestamp, channel, level, message, exception);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class LogDisplayEntryExample23
{
    public static InduLink.Storage.LogDisplayEntry CreateLogDisplayEntry(
        System.DateTimeOffset timestamp,
        string channel,
        InduLink.Storage.LogDisplayLevel level,
        string message,
        System.Exception exception)
    {
        return new InduLink.Storage.LogDisplayEntry(timestamp, channel, level, message, exception);
    }
}
```

</details>

### FormatText · 24

生成文件和界面共用的文本格式。

`string FormatText()` · [源码](../../InduLink.Storage/Storage/LogDisplayHelper.cs#L59)

无需传入参数。

**返回**　返回 `string`。

**直接调用**　`var result = target.FormatText();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class LogDisplayEntryExample24
{
    public static string FormatText(
        InduLink.Storage.LogDisplayEntry target)
    {
        return target.FormatText();
    }
}
```

</details>

### ToString · 25

返回当前对象的文本表示。

`string ToString()` · [源码](../../InduLink.Storage/Storage/LogDisplayHelper.cs#L85)

无需传入参数。

**返回**　返回 `string`。

**直接调用**　`var result = target.ToString();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class LogDisplayEntryExample25
{
    public static string GetText(
        InduLink.Storage.LogDisplayEntry target)
    {
        return target.ToString();
    }
}
```

</details>

## LogDisplayHelper

命名空间 `InduLink.Storage`。

### GetLogDirectory · 26

获取指定通道的日志目录。

`static string GetLogDirectory(string channel)` · [源码](../../InduLink.Storage/Storage/LogDisplayHelper.cs#L182)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `channel` | `string` | 日志通道 |

**返回**　返回 `string`。

**直接调用**　`var result = LogDisplayHelper.GetLogDirectory(channel);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class LogDisplayHelperExample26
{
    public static string GetLogDirectory(
        string channel)
    {
        return InduLink.Storage.LogDisplayHelper.GetLogDirectory(channel);
    }
}
```

</details>

### ShowMsg · 27

兼容旧调用。旧文本被视为已经格式化的原始日志，不重复添加时间和级别。

`static void ShowMsg(string channel, string message)` · [源码](../../InduLink.Storage/Storage/LogDisplayHelper.cs#L147)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `channel` | `string` | 日志通道 |
| `message` | `string` | 诊断内容，先脱敏 |

**返回**　同步执行，无返回值。

**直接调用**　`LogDisplayHelper.ShowMsg(channel, message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class LogDisplayHelperExample27
{
    public static void ShowMsg(
        string channel,
        string message)
    {
        InduLink.Storage.LogDisplayHelper.ShowMsg(channel, message);
    }
}
```

</details>

### ShowMsg · 28

兼容旧调用，默认写入 APP 通道。

`static void ShowMsg(string message)` · [源码](../../InduLink.Storage/Storage/LogDisplayHelper.cs#L139)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `message` | `string` | 诊断内容，先脱敏 |

**返回**　同步执行，无返回值。

**直接调用**　`LogDisplayHelper.ShowMsg(message);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class LogDisplayHelperExample28
{
    public static void ShowMsg(
        string message)
    {
        InduLink.Storage.LogDisplayHelper.ShowMsg(message);
    }
}
```

</details>

### Shutdown · 29

关闭日志系统，返回是否在指定时间内完整落盘。

`static bool Shutdown(TimeSpan timeout)` · [源码](../../InduLink.Storage/Storage/LogDisplayHelper.cs#L176)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `timeout` | `System.TimeSpan` | 等待预算，按 TimeSpan 指定 |

**返回**　返回 `bool`。

**直接调用**　`var result = LogDisplayHelper.Shutdown(timeout);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class LogDisplayHelperExample29
{
    public static bool Shutdown(
        System.TimeSpan timeout)
    {
        return InduLink.Storage.LogDisplayHelper.Shutdown(timeout);
    }
}
```

</details>

### Shutdown · 30

关闭日志系统并等待最多 5 秒排空队列。

`static void Shutdown()` · [源码](../../InduLink.Storage/Storage/LogDisplayHelper.cs#L170)

无需传入参数。

**返回**　同步执行，无返回值。

**直接调用**　`LogDisplayHelper.Shutdown();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class LogDisplayHelperExample30
{
    public static void Shutdown()
    {
        InduLink.Storage.LogDisplayHelper.Shutdown();
    }
}
```

</details>

### TryWrite · 31

将结构化日志非阻塞地加入后台写入队列。

`static bool TryWrite(LogDisplayEntry entry)` · [源码](../../InduLink.Storage/Storage/LogDisplayHelper.cs#L164)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `entry` | `InduLink.Storage.LogDisplayEntry` | 日志记录 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**直接调用**　`var result = LogDisplayHelper.TryWrite(entry);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class LogDisplayHelperExample31
{
    public static bool TryWrite(
        InduLink.Storage.LogDisplayEntry entry)
    {
        return InduLink.Storage.LogDisplayHelper.TryWrite(entry);
    }
}
```

</details>

## LogDisplayWarningEventArgs

命名空间 `InduLink.Storage`。

### LogDisplayWarningEventArgs 构造函数 · 32

创建 LogDisplayWarningEventArgs 实例，按下表提供初始化数据。

`LogDisplayWarningEventArgs(LogDisplayWarningKind kind, string message, Exception exception = null, long affectedCount = 0)` · [源码](../../InduLink.Storage/Storage/LogDisplayHelper.cs#L103)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `kind` | `InduLink.Storage.LogDisplayWarningKind` | 协议类型 |
| `message` | `string` | 诊断内容，先脱敏 |
| `exception` | `System.Exception` | 原始异常 |
| `affectedCount` | `long` | 受影响的记录数 |

**返回**　返回新建的 `InduLink.Storage.LogDisplayWarningEventArgs` 实例。

**直接调用**　`var result = new LogDisplayWarningEventArgs(kind, message, exception, affectedCount);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class LogDisplayWarningEventArgsExample32
{
    public static InduLink.Storage.LogDisplayWarningEventArgs CreateLogDisplayWarningEventArgs(
        InduLink.Storage.LogDisplayWarningKind kind,
        string message,
        System.Exception exception,
        long affectedCount)
    {
        return new InduLink.Storage.LogDisplayWarningEventArgs(kind, message, exception, affectedCount);
    }
}
```

</details>

## ProductionOutbox

命名空间 `InduLink.Storage`。

### ProductionOutbox 构造函数 · 33

创建 ProductionOutbox 实例，按下表提供初始化数据。

`ProductionOutbox(string directory)` · [源码](../../InduLink.Storage/Storage/ProductionOutbox.cs#L28)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `directory` | `string` | 文件所属目录 |

**返回**　返回新建的 `InduLink.Storage.ProductionOutbox` 实例。

**直接调用**　`var result = new ProductionOutbox(directory);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ProductionOutboxExample33
{
    public static InduLink.Storage.ProductionOutbox CreateProductionOutbox(
        string directory)
    {
        return new InduLink.Storage.ProductionOutbox(directory);
    }
}
```

</details>

### DeliverPendingAsync · 34

尝试投递待发事件，成功确认后才可移出待发集合。

`Task<int> DeliverPendingAsync(IProductionSink sink, CancellationToken token = default)` · [源码](../../InduLink.Storage/Storage/ProductionOutbox.cs#L111)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `sink` | `InduLink.Storage.IProductionSink` | 负责幂等落库的接收端 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　等待后得到 `int`。

**注意**　事件 ID 必须稳定，重复投递时接收端仍需幂等。

声明或方法体中可见的异常包括 `InvalidDataException`。

**直接调用**　`var result = await target.DeliverPendingAsync(sink, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ProductionOutboxExample34
{
    public static System.Threading.Tasks.Task<int> DeliverPendingAsync(
        InduLink.Storage.ProductionOutbox target,
        InduLink.Storage.IProductionSink sink,
        System.Threading.CancellationToken token)
    {
        return target.DeliverPendingAsync(sink, token);
    }
}
```

</details>

### Enqueue · 35

将生产事件加入待发队列，保存原始事件编号。

`void Enqueue(string event_id, params InduLinkDataRecord[] records)` · [源码](../../InduLink.Storage/Storage/ProductionOutbox.cs#L34)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `event_id` | `string` | 业务事件唯一编号，重试沿用同一编号 |
| `records` | `InduLink.Storage.InduLinkDataRecord[]` | 一批历史或生产记录 |

**返回**　同步执行，无返回值。

**注意**　事件 ID 必须稳定，重复投递时接收端仍需幂等。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`target.Enqueue(event_id, records);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ProductionOutboxExample35
{
    public static void Enqueue(
        InduLink.Storage.ProductionOutbox target,
        string event_id,
        InduLink.Storage.InduLinkDataRecord[] records)
    {
        target.Enqueue(event_id, records);
    }
}
```

</details>

### RunDeliveryAsync · 36

由宿主等待并取消。仅对业务明确允许的临时故障退避重试。

`Task RunDeliveryAsync(IProductionSink sink, TimeSpan interval, Func<Exception, bool> can_retry, CancellationToken token)` · [源码](../../InduLink.Storage/Storage/ProductionOutbox.cs#L140)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `sink` | `InduLink.Storage.IProductionSink` | 负责幂等落库的接收端 |
| `interval` | `System.TimeSpan` | 重试间隔，避免无间隔重复访问存储 |
| `can_retry` | `System.Func<System.Exception, bool>` | 决定失败后是否允许重试 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　在调用处 await，完成时没有额外返回值。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`。

**直接调用**　`await target.RunDeliveryAsync(sink, interval, can_retry, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ProductionOutboxExample36
{
    public static System.Threading.Tasks.Task RunDeliveryAsync(
        InduLink.Storage.ProductionOutbox target,
        InduLink.Storage.IProductionSink sink,
        System.TimeSpan interval,
        System.Func<System.Exception, bool> can_retry,
        System.Threading.CancellationToken token)
    {
        return target.RunDeliveryAsync(sink, interval, can_retry, token);
    }
}
```

</details>

## SqlServerInduLinkDataStore

命名空间 `InduLink.Storage`。

### SqlServerInduLinkDataStore 构造函数 · 37

创建 SQL Server 存储，并立即校验连接字符串以外的本地配置。 构造函数不会访问数据库，真正连接发生在 CancellationToken)。

`SqlServerInduLinkDataStore(SqlServerDataStoreOptions options)` · [源码](../../InduLink.Storage/Storage/SqlServerInduLinkDataStore.Schema.cs#L25)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Storage.SqlServerDataStoreOptions` | 本次操作的配置，见参数类型定义 |

**返回**　返回新建的 `InduLink.Storage.SqlServerInduLinkDataStore` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new SqlServerInduLinkDataStore(options);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SqlServerInduLinkDataStoreExample37
{
    public static InduLink.Storage.SqlServerInduLinkDataStore CreateSqlServerInduLinkDataStore(
        InduLink.Storage.SqlServerDataStoreOptions options)
    {
        return new InduLink.Storage.SqlServerInduLinkDataStore(options);
    }
}
```

</details>

### DeleteAsync · 38

按条件删除历史记录。先用相同条件查询并核对范围。

`Task<int> DeleteAsync(HistoryQueryFilter filter, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/SqlServerInduLinkDataStore.History.cs#L76)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filter` | `InduLink.Storage.HistoryQueryFilter` | 查询条件，删除前先以同条件查询 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `int`。

**注意**　此调用改变外部状态。执行前确认目标、权限和恢复方案。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InvalidOperationException`。

**直接调用**　`var result = await target.DeleteAsync(filter, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SqlServerInduLinkDataStoreExample38
{
    public static System.Threading.Tasks.Task<int> DeleteAsync(
        InduLink.Storage.SqlServerInduLinkDataStore target,
        InduLink.Storage.HistoryQueryFilter filter,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DeleteAsync(filter, cancellationToken);
    }
}
```

</details>

### Dispose · 39

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Storage/Storage/SqlServerInduLinkDataStore.Internal.cs#L64)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SqlServerInduLinkDataStoreExample39
{
    public static void DisposeTarget(
        InduLink.Storage.SqlServerInduLinkDataStore target)
    {
        target.Dispose();
    }
}
```

</details>

### GetFilterOptionsAsync · 40

加载历史查询可选筛选项。

`Task<HistoryFilterOptions> GetFilterOptionsAsync(string deviceId, int maxItems, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/SqlServerInduLinkDataStore.History.cs#L200)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `maxItems` | `int` | 项目数上限 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Storage.HistoryFilterOptions`。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`。

**直接调用**　`var result = await target.GetFilterOptionsAsync(deviceId, maxItems, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SqlServerInduLinkDataStoreExample40
{
    public static System.Threading.Tasks.Task<InduLink.Storage.HistoryFilterOptions> GetFilterOptionsAsync(
        InduLink.Storage.SqlServerInduLinkDataStore target,
        string deviceId,
        int maxItems,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetFilterOptionsAsync(deviceId, maxItems, cancellationToken);
    }
}
```

</details>

### GetLatestValuesAsync · 41

读取各点最近记录，仍需判断采集时间和质量。

`Task<IReadOnlyList<InduLinkDataRecord>> GetLatestValuesAsync(HistoryQueryFilter filter, int maxRows, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/SqlServerInduLinkDataStore.History.cs#L216)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filter` | `InduLink.Storage.HistoryQueryFilter` | 查询条件，删除前先以同条件查询 |
| `maxRows` | `int` | 最多返回的行数 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>`。

**注意**　限制查询范围。数据库记录的采集时间可能早于当前连接会话。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`。

**直接调用**　`var result = await target.GetLatestValuesAsync(filter, maxRows, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SqlServerInduLinkDataStoreExample41
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>> GetLatestValuesAsync(
        InduLink.Storage.SqlServerInduLinkDataStore target,
        InduLink.Storage.HistoryQueryFilter filter,
        int maxRows,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetLatestValuesAsync(filter, maxRows, cancellationToken);
    }
}
```

</details>

### GetSummaryAsync · 42

按条件统计历史数据。

`Task<HistorySummary> GetSummaryAsync(HistoryQueryFilter filter, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/SqlServerInduLinkDataStore.History.cs#L173)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filter` | `InduLink.Storage.HistoryQueryFilter` | 查询条件，删除前先以同条件查询 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Storage.HistorySummary`。

**直接调用**　`var result = await target.GetSummaryAsync(filter, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SqlServerInduLinkDataStoreExample42
{
    public static System.Threading.Tasks.Task<InduLink.Storage.HistorySummary> GetSummaryAsync(
        InduLink.Storage.SqlServerInduLinkDataStore target,
        InduLink.Storage.HistoryQueryFilter filter,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetSummaryAsync(filter, cancellationToken);
    }
}
```

</details>

### InitializeAsync · 43

初始化历史存储，可能创建表和索引，先检查数据库权限。

`Task InitializeAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/SqlServerInduLinkDataStore.Schema.cs#L32)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.InitializeAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SqlServerInduLinkDataStoreExample43
{
    public static System.Threading.Tasks.Task InitializeAsync(
        InduLink.Storage.SqlServerInduLinkDataStore target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.InitializeAsync(cancellationToken);
    }
}
```

</details>

### QueryAsync · 44

按过滤条件查询历史记录。

`Task<IReadOnlyList<InduLinkDataRecord>> QueryAsync(HistoryQueryFilter filter, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/SqlServerInduLinkDataStore.History.cs#L17)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filter` | `InduLink.Storage.HistoryQueryFilter` | 查询条件，删除前先以同条件查询 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>`。

**注意**　限制查询范围。数据库记录的采集时间可能早于当前连接会话。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = await target.QueryAsync(filter, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SqlServerInduLinkDataStoreExample44
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>> QueryAsync(
        InduLink.Storage.SqlServerInduLinkDataStore target,
        InduLink.Storage.HistoryQueryFilter filter,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.QueryAsync(filter, cancellationToken);
    }
}
```

</details>

### QueryPageAsync · 45

按筛选和分页参数查询历史记录，检查页码和页大小。

`Task<HistoryPageResult> QueryPageAsync(HistoryPageRequest request, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/SqlServerInduLinkDataStore.History.cs#L118)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Storage.HistoryPageRequest` | 包含目标和操作参数的请求 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Storage.HistoryPageResult`。

**注意**　限制查询范围。数据库记录的采集时间可能早于当前连接会话。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = await target.QueryPageAsync(request, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SqlServerInduLinkDataStoreExample45
{
    public static System.Threading.Tasks.Task<InduLink.Storage.HistoryPageResult> QueryPageAsync(
        InduLink.Storage.SqlServerInduLinkDataStore target,
        InduLink.Storage.HistoryPageRequest request,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.QueryPageAsync(request, cancellationToken);
    }
}
```

</details>

### ReadAfterAsync · 46

读取指定 Id 之后的新记录，结果按 Id 从小到大排列，便于调用方连续推进增量游标。

`Task<IReadOnlyList<InduLinkDataRecord>> ReadAfterAsync(long afterId, int maxRows, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/SqlServerInduLinkDataStore.Schema.cs#L142)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `afterId` | `long` | 已处理记录的 ID，查询不含本条 |
| `maxRows` | `int` | 最多返回的行数 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>`。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`。

**直接调用**　`var result = await target.ReadAfterAsync(afterId, maxRows, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SqlServerInduLinkDataStoreExample46
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>> ReadAfterAsync(
        InduLink.Storage.SqlServerInduLinkDataStore target,
        long afterId,
        int maxRows,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAfterAsync(afterId, maxRows, cancellationToken);
    }
}
```

</details>

### ReadLatestAsync · 47

读取历史表中最新的若干条记录，结果按 Id 从大到小排列。

`Task<IReadOnlyList<InduLinkDataRecord>> ReadLatestAsync(int maxRows, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/SqlServerInduLinkDataStore.Schema.cs#L124)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `maxRows` | `int` | 最多返回的行数 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>`。

**注意**　限制查询范围。数据库记录的采集时间可能早于当前连接会话。

**直接调用**　`var result = await target.ReadLatestAsync(maxRows, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SqlServerInduLinkDataStoreExample47
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>> ReadLatestAsync(
        InduLink.Storage.SqlServerInduLinkDataStore target,
        int maxRows,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadLatestAsync(maxRows, cancellationToken);
    }
}
```

</details>

### WriteAsync · 48

向已初始化的历史库写入记录。失败后按业务键核对是否已经落库。

`Task WriteAsync(IReadOnlyCollection<InduLinkDataRecord> records, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage/Storage/SqlServerInduLinkDataStore.Schema.cs#L77)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `records` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Storage.InduLinkDataRecord>` | 一批历史或生产记录 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await target.WriteAsync(records, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SqlServerInduLinkDataStoreExample48
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Storage.SqlServerInduLinkDataStore target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Storage.InduLinkDataRecord> records,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteAsync(records, cancellationToken);
    }
}
```

</details>

## StoragePathProvider

命名空间 `InduLink.Storage`。

### SetDataRoot · 49

设置数据根目录，影响后续文件路径。

`static void SetDataRoot(string path)` · [源码](../../InduLink.Storage/Storage/StoragePathProvider.cs#L24)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `path` | `string` | 本地路径 |

**返回**　同步执行，无返回值。

**注意**　此调用改变外部状态。执行前确认目标、权限和恢复方案。

**直接调用**　`StoragePathProvider.SetDataRoot(path);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class StoragePathProviderExample49
{
    public static void SetDataRoot(
        string path)
    {
        InduLink.Storage.StoragePathProvider.SetDataRoot(path);
    }
}
```

</details>
