# InduLink.Protocols.Redis 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../protocol-console.md#redis) · [异常处理](troubleshooting.md)

引用 `InduLink.Protocols.Redis`。下面按声明类型列出 8 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [IRedisConnectionProvider](#iredisconnectionprovider) · 1 项
- [RedisClient](#redisclient) · 5 项
- [RedisConnectionProvider](#redisconnectionprovider) · 2 项

## IRedisConnectionProvider

命名空间 `InduLink.Protocols.Redis`。

### GetOrCreateAsync · 1

取得或按配置建立复用的 Redis 连接。

`Task<ConnectionMultiplexer> GetOrCreateAsync(string key, Func<Task<ConnectionMultiplexer>> connectAsync, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Redis/Redis/RedisConnectionProvider.cs#L17)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `key` | `string` | 键名或主题 |
| `connectAsync` | `System.Func<System.Threading.Tasks.Task<StackExchange.Redis.ConnectionMultiplexer>>` | 异步建立连接的委托 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `StackExchange.Redis.ConnectionMultiplexer`。

**直接调用**　`var result = await target.GetOrCreateAsync(key, connectAsync, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IRedisConnectionProviderExample1
{
    public static System.Threading.Tasks.Task<StackExchange.Redis.ConnectionMultiplexer> GetOrCreateAsync(
        InduLink.Protocols.Redis.IRedisConnectionProvider target,
        string key,
        System.Func<System.Threading.Tasks.Task<StackExchange.Redis.ConnectionMultiplexer>> connectAsync,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetOrCreateAsync(key, connectAsync, cancellationToken);
    }
}
```

</details>

## RedisClient

命名空间 `InduLink.Protocols.Redis`。

### RedisClient 构造函数 · 2

用给定参数构造 RedisClient，调用方负责管理实例的生命周期。

`RedisClient(RedisClientOptions options, IInduLinkLogger logger = null, IPollingScheduler pollingScheduler = null, IRedisConnectionProvider connectionProvider = null)` · [源码](../../InduLink.Protocols.Redis/Redis/RedisClient.cs#L39)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Protocols.Redis.RedisClientOptions` | 本次操作的配置，见参数类型定义 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |
| `pollingScheduler` | `InduLink.Abstractions.IPollingScheduler` | 调度订阅的轮询器 |
| `connectionProvider` | `InduLink.Protocols.Redis.IRedisConnectionProvider` | 提供连接复用和生命周期管理的实例 |

**返回**　返回新建的 `InduLink.Protocols.Redis.RedisClient` 实例。

声明或方法体中可见的异常包括 `ArgumentException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new RedisClient(options, logger, pollingScheduler, connectionProvider);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RedisClientExample2
{
    public static InduLink.Protocols.Redis.RedisClient CreateRedisClient(
        InduLink.Protocols.Redis.RedisClientOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger,
        InduLink.Abstractions.IPollingScheduler pollingScheduler,
        InduLink.Protocols.Redis.IRedisConnectionProvider connectionProvider)
    {
        return new InduLink.Protocols.Redis.RedisClient(options, logger, pollingScheduler, connectionProvider);
    }
}
```

</details>

### GetAsync · 3

从所选数据库按键读取字节内容。先查 Exists，再根据业务编码解释值。

`Task<KeyValueValue> GetAsync(string key, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Redis/Redis/RedisClient.cs#L62)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `key` | `string` | 键名或主题 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Abstractions.KeyValueValue`。

**直接调用**　`var result = await target.GetAsync(key, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RedisClientExample3
{
    public static System.Threading.Tasks.Task<InduLink.Abstractions.KeyValueValue> GetAsync(
        InduLink.Protocols.Redis.RedisClient target,
        string key,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetAsync(key, cancellationToken);
    }
}
```

</details>

### GetManyAsync · 4

按键集合取得多项结果，逐项判断缺失值。

`Task<IReadOnlyList<KeyValueValue>> GetManyAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Redis/Redis/RedisClient.cs#L74)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `keys` | `System.Collections.Generic.IReadOnlyCollection<string>` | 键集合 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.KeyValueValue>`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = await target.GetManyAsync(keys, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RedisClientExample4
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.KeyValueValue>> GetManyAsync(
        InduLink.Protocols.Redis.RedisClient target,
        System.Collections.Generic.IReadOnlyCollection<string> keys,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetManyAsync(keys, cancellationToken);
    }
}
```

</details>

### SetAsync · 5

把字节内容写到指定 Redis 键。先核对数据库编号和覆盖范围。

`Task SetAsync(string key, byte[] value, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Redis/Redis/RedisClient.cs#L93)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `key` | `string` | 键名或主题 |
| `value` | `byte[]` | 与声明类型匹配的值 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkProtocolException`。

**直接调用**　`await target.SetAsync(key, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RedisClientExample5
{
    public static System.Threading.Tasks.Task SetAsync(
        InduLink.Protocols.Redis.RedisClient target,
        string key,
        byte[] value,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SetAsync(key, value, cancellationToken);
    }
}
```

</details>

### SetManyAsync · 6

提交多组键值，核对每个业务键。

`Task SetManyAsync(IReadOnlyCollection<KeyValueWrite> entries, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Redis/Redis/RedisClient.cs#L107)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `entries` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.KeyValueWrite>` | 键值集合 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`、`InduLinkProtocolException`。

**直接调用**　`await target.SetManyAsync(entries, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RedisClientExample6
{
    public static System.Threading.Tasks.Task SetManyAsync(
        InduLink.Protocols.Redis.RedisClient target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.KeyValueWrite> entries,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.SetManyAsync(entries, cancellationToken);
    }
}
```

</details>

## RedisConnectionProvider

命名空间 `InduLink.Protocols.Redis`。

### Dispose · 7

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Protocols.Redis/Redis/RedisConnectionProvider.cs#L101)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

声明或方法体中可见的异常包括 `ObjectDisposedException`。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RedisConnectionProviderExample7
{
    public static void DisposeTarget(
        InduLink.Protocols.Redis.RedisConnectionProvider target)
    {
        target.Dispose();
    }
}
```

</details>

### GetOrCreateAsync · 8

取得或按配置建立复用的 Redis 连接。

`Task<ConnectionMultiplexer> GetOrCreateAsync(string key, Func<Task<ConnectionMultiplexer>> connectAsync, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Redis/Redis/RedisConnectionProvider.cs#L39)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `key` | `string` | 键名或主题 |
| `connectAsync` | `System.Func<System.Threading.Tasks.Task<StackExchange.Redis.ConnectionMultiplexer>>` | 异步建立连接的委托 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `StackExchange.Redis.ConnectionMultiplexer`。

**直接调用**　`var result = await target.GetOrCreateAsync(key, connectAsync, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RedisConnectionProviderExample8
{
    public static System.Threading.Tasks.Task<StackExchange.Redis.ConnectionMultiplexer> GetOrCreateAsync(
        InduLink.Protocols.Redis.RedisConnectionProvider target,
        string key,
        System.Func<System.Threading.Tasks.Task<StackExchange.Redis.ConnectionMultiplexer>> connectAsync,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.GetOrCreateAsync(key, connectAsync, cancellationToken);
    }
}
```

</details>
