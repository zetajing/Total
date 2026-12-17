# InduLink.Storage.MySql 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../sdk-recipes.md#历史数据) · [异常处理](troubleshooting.md)

引用 `InduLink.Storage.MySql`。下面按声明类型列出 12 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [MySqlInduLinkDataStore](#mysqlindulinkdatastore) · 12 项

## MySqlInduLinkDataStore

命名空间 `InduLink.Storage.MySql`。

### MySqlInduLinkDataStore 构造函数 · 1

创建存储实例。构造函数只校验本地配置，不访问数据库。

`MySqlInduLinkDataStore(MySqlDataStoreOptions options)` · [源码](../../InduLink.Storage.MySql/MySqlInduLinkDataStore.Core.cs#L18)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Storage.MySql.MySqlDataStoreOptions` | 本次操作的配置，见参数类型定义 |

**返回**　返回新建的 `InduLink.Storage.MySql.MySqlInduLinkDataStore` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new MySqlInduLinkDataStore(options);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MySqlInduLinkDataStoreExample1
{
    public static InduLink.Storage.MySql.MySqlInduLinkDataStore CreateMySqlInduLinkDataStore(
        InduLink.Storage.MySql.MySqlDataStoreOptions options)
    {
        return new InduLink.Storage.MySql.MySqlInduLinkDataStore(options);
    }
}
```

</details>

### DeleteAsync · 2

按条件删除历史记录。先用相同条件查询并核对范围。

`Task<int> DeleteAsync(HistoryQueryFilter filter, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage.MySql/MySqlInduLinkDataStore.History.cs#L37)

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
public static class MySqlInduLinkDataStoreExample2
{
    public static System.Threading.Tasks.Task<int> DeleteAsync(
        InduLink.Storage.MySql.MySqlInduLinkDataStore target,
        InduLink.Storage.HistoryQueryFilter filter,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DeleteAsync(filter, cancellationToken);
    }
}
```

</details>

### Dispose · 3

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Storage.MySql/MySqlInduLinkDataStore.Core.cs#L139)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MySqlInduLinkDataStoreExample3
{
    public static void DisposeTarget(
        InduLink.Storage.MySql.MySqlInduLinkDataStore target)
    {
        target.Dispose();
    }
}
```

</details>

### GetFilterOptionsAsync · 4

加载历史查询可选筛选项。

`Task<HistoryFilterOptions> GetFilterOptionsAsync(string deviceId, int maxItems, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage.MySql/MySqlInduLinkDataStore.History.cs#L185)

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
public static class MySqlInduLinkDataStoreExample4
{
    public static System.Threading.Tasks.Task<InduLink.Storage.HistoryFilterOptions> GetFilterOptionsAsync(
        InduLink.Storage.MySql.MySqlInduLinkDataStore target,
        string deviceId,
        int maxItems,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetFilterOptionsAsync(deviceId, maxItems, cancellationToken);
    }
}
```

</details>

### GetLatestValuesAsync · 5

读取各点最近记录，仍需判断采集时间和质量。

`Task<IReadOnlyList<InduLinkDataRecord>> GetLatestValuesAsync(HistoryQueryFilter filter, int maxRows, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage.MySql/MySqlInduLinkDataStore.History.cs#L233)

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
public static class MySqlInduLinkDataStoreExample5
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>> GetLatestValuesAsync(
        InduLink.Storage.MySql.MySqlInduLinkDataStore target,
        InduLink.Storage.HistoryQueryFilter filter,
        int maxRows,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetLatestValuesAsync(filter, maxRows, cancellationToken);
    }
}
```

</details>

### GetSummaryAsync · 6

按条件统计历史数据。

`Task<HistorySummary> GetSummaryAsync(HistoryQueryFilter filter, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage.MySql/MySqlInduLinkDataStore.History.cs#L132)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filter` | `InduLink.Storage.HistoryQueryFilter` | 查询条件，删除前先以同条件查询 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Storage.HistorySummary`。

**直接调用**　`var result = await target.GetSummaryAsync(filter, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MySqlInduLinkDataStoreExample6
{
    public static System.Threading.Tasks.Task<InduLink.Storage.HistorySummary> GetSummaryAsync(
        InduLink.Storage.MySql.MySqlInduLinkDataStore target,
        InduLink.Storage.HistoryQueryFilter filter,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetSummaryAsync(filter, cancellationToken);
    }
}
```

</details>

### InitializeAsync · 7

初始化历史存储，可能创建表和索引，先检查数据库权限。

`Task InitializeAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.Storage.MySql/MySqlInduLinkDataStore.Core.cs#L25)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.InitializeAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MySqlInduLinkDataStoreExample7
{
    public static System.Threading.Tasks.Task InitializeAsync(
        InduLink.Storage.MySql.MySqlInduLinkDataStore target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.InitializeAsync(cancellationToken);
    }
}
```

</details>

### QueryAsync · 8

按过滤条件查询历史记录。

`Task<IReadOnlyList<InduLinkDataRecord>> QueryAsync(HistoryQueryFilter filter, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage.MySql/MySqlInduLinkDataStore.History.cs#L15)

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
public static class MySqlInduLinkDataStoreExample8
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>> QueryAsync(
        InduLink.Storage.MySql.MySqlInduLinkDataStore target,
        InduLink.Storage.HistoryQueryFilter filter,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.QueryAsync(filter, cancellationToken);
    }
}
```

</details>

### QueryPageAsync · 9

按筛选和分页参数查询历史记录，检查页码和页大小。

`Task<HistoryPageResult> QueryPageAsync(HistoryPageRequest request, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage.MySql/MySqlInduLinkDataStore.History.cs#L61)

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
public static class MySqlInduLinkDataStoreExample9
{
    public static System.Threading.Tasks.Task<InduLink.Storage.HistoryPageResult> QueryPageAsync(
        InduLink.Storage.MySql.MySqlInduLinkDataStore target,
        InduLink.Storage.HistoryPageRequest request,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.QueryPageAsync(request, cancellationToken);
    }
}
```

</details>

### ReadAfterAsync · 10

读取指定 Id 之后的记录，结果按 Id 升序。

`Task<IReadOnlyList<InduLinkDataRecord>> ReadAfterAsync(long afterId, int maxRows, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage.MySql/MySqlInduLinkDataStore.Core.cs#L124)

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
public static class MySqlInduLinkDataStoreExample10
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>> ReadAfterAsync(
        InduLink.Storage.MySql.MySqlInduLinkDataStore target,
        long afterId,
        int maxRows,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAfterAsync(afterId, maxRows, cancellationToken);
    }
}
```

</details>

### ReadLatestAsync · 11

读取 Id 最大的若干条记录，结果按 Id 降序。

`Task<IReadOnlyList<InduLinkDataRecord>> ReadLatestAsync(int maxRows, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage.MySql/MySqlInduLinkDataStore.Core.cs#L110)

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
public static class MySqlInduLinkDataStoreExample11
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Storage.InduLinkDataRecord>> ReadLatestAsync(
        InduLink.Storage.MySql.MySqlInduLinkDataStore target,
        int maxRows,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadLatestAsync(maxRows, cancellationToken);
    }
}
```

</details>

### WriteAsync · 12

向已初始化的历史库写入记录。失败后按业务键核对是否已经落库。

`Task WriteAsync(IReadOnlyCollection<InduLinkDataRecord> records, CancellationToken cancellationToken)` · [源码](../../InduLink.Storage.MySql/MySqlInduLinkDataStore.Core.cs#L61)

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
public static class MySqlInduLinkDataStoreExample12
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Storage.MySql.MySqlInduLinkDataStore target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Storage.InduLinkDataRecord> records,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteAsync(records, cancellationToken);
    }
}
```

</details>
