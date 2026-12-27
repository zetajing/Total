# InduLink.Protocols.Ads.Router 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../protocols.md#twincat-ads) · [异常处理](troubleshooting.md)

引用 `InduLink.Protocols.Ads.Router`。下面按声明类型列出 9 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [AdsRouterConfigurationValidator](#adsrouterconfigurationvalidator) · 2 项
- [AdsRouterOptions](#adsrouteroptions) · 1 项
- [AdsTcpRouterHost](#adstcprouterhost) · 4 项
- [IAdsRouterHost](#iadsrouterhost) · 2 项

## AdsRouterConfigurationValidator

命名空间 `InduLink.Protocols.Ads.Router`。

### Validate · 1

核对路由器配置，非法参数通过异常报告。此调用不启动路由。

`static AdsRouterOptions Validate(IConfiguration configuration)` · [源码](../../InduLink.Protocols.Ads.Router/AdsRouterModels.cs#L110)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `configuration` | `Microsoft.Extensions.Configuration.IConfiguration` | 运行配置 |

**返回**　返回 `InduLink.Protocols.Ads.Router.AdsRouterOptions`。

**直接调用**　`var result = AdsRouterConfigurationValidator.Validate(configuration);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsRouterConfigurationValidatorExample1
{
    public static InduLink.Protocols.Ads.Router.AdsRouterOptions Validate(
        Microsoft.Extensions.Configuration.IConfiguration configuration)
    {
        return InduLink.Protocols.Ads.Router.AdsRouterConfigurationValidator.Validate(configuration);
    }
}
```

</details>

### Validate · 2

核对路由器配置，非法参数通过异常报告。此调用不启动路由。

`static void Validate(AdsRouterOptions options)` · [源码](../../InduLink.Protocols.Ads.Router/AdsRouterModels.cs#L117)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Protocols.Ads.Router.AdsRouterOptions` | 本次操作的配置，见参数类型定义 |

**返回**　同步执行，无返回值。

声明或方法体中可见的异常包括 `InvalidOperationException`。

**直接调用**　`AdsRouterConfigurationValidator.Validate(options);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsRouterConfigurationValidatorExample2
{
    public static void Validate(
        InduLink.Protocols.Ads.Router.AdsRouterOptions options)
    {
        InduLink.Protocols.Ads.Router.AdsRouterConfigurationValidator.Validate(options);
    }
}
```

</details>

## AdsRouterOptions

命名空间 `InduLink.Protocols.Ads.Router`。

### FromConfiguration · 3

从现有配置生成运行选项。

`static AdsRouterOptions FromConfiguration(IConfiguration configuration)` · [源码](../../InduLink.Protocols.Ads.Router/AdsRouterModels.cs#L48)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `configuration` | `Microsoft.Extensions.Configuration.IConfiguration` | 运行配置 |

**返回**　返回 `InduLink.Protocols.Ads.Router.AdsRouterOptions`。

**直接调用**　`var result = AdsRouterOptions.FromConfiguration(configuration);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsRouterOptionsExample3
{
    public static InduLink.Protocols.Ads.Router.AdsRouterOptions FromConfiguration(
        Microsoft.Extensions.Configuration.IConfiguration configuration)
    {
        return InduLink.Protocols.Ads.Router.AdsRouterOptions.FromConfiguration(configuration);
    }
}
```

</details>

## AdsTcpRouterHost

命名空间 `InduLink.Protocols.Ads.Router`。

### AdsTcpRouterHost 构造函数 · 4

创建 AdsTcpRouterHost 实例，按下表提供初始化数据。

`AdsTcpRouterHost(IConfiguration configuration, ILoggerFactory loggerFactory)` · [源码](../../InduLink.Protocols.Ads.Router/AdsTcpRouterHost.cs#L16)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `configuration` | `Microsoft.Extensions.Configuration.IConfiguration` | 运行配置 |
| `loggerFactory` | `Microsoft.Extensions.Logging.ILoggerFactory` | 创建日志对象的工厂 |

**返回**　返回新建的 `InduLink.Protocols.Ads.Router.AdsTcpRouterHost` 实例。

**直接调用**　`var result = new AdsTcpRouterHost(configuration, loggerFactory);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsTcpRouterHostExample4
{
    public static InduLink.Protocols.Ads.Router.AdsTcpRouterHost CreateAdsTcpRouterHost(
        Microsoft.Extensions.Configuration.IConfiguration configuration,
        Microsoft.Extensions.Logging.ILoggerFactory loggerFactory)
    {
        return new InduLink.Protocols.Ads.Router.AdsTcpRouterHost(configuration, loggerFactory);
    }
}
```

</details>

### Dispose · 5

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Protocols.Ads.Router/AdsTcpRouterHost.cs#L82)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsTcpRouterHostExample5
{
    public static void DisposeTarget(
        InduLink.Protocols.Ads.Router.AdsTcpRouterHost target)
    {
        target.Dispose();
    }
}
```

</details>

### StartAsync · 6

启动服务或后台处理，停止前不要重复启动。

`Task StartAsync(CancellationToken cancellationToken = default)` · [源码](../../InduLink.Protocols.Ads.Router/AdsTcpRouterHost.cs#L35)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

声明或方法体中可见的异常包括 `InvalidOperationException`。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsTcpRouterHostExample6
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Protocols.Ads.Router.AdsTcpRouterHost target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 7

请求停止并等待本次清理完成。

`Task StopAsync(CancellationToken cancellationToken = default)` · [源码](../../InduLink.Protocols.Ads.Router/AdsTcpRouterHost.cs#L68)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class AdsTcpRouterHostExample7
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Protocols.Ads.Router.AdsTcpRouterHost target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## IAdsRouterHost

命名空间 `InduLink.Protocols.Ads.Router`。

### StartAsync · 8

启动服务或后台处理，停止前不要重复启动。

`Task StartAsync(CancellationToken cancellationToken = default)` · [源码](../../InduLink.Protocols.Ads.Router/AdsRouterModels.cs#L16)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IAdsRouterHostExample8
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Protocols.Ads.Router.IAdsRouterHost target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 9

请求停止并等待本次清理完成。

`Task StopAsync(CancellationToken cancellationToken = default)` · [源码](../../InduLink.Protocols.Ads.Router/AdsRouterModels.cs#L18)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IAdsRouterHostExample9
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Protocols.Ads.Router.IAdsRouterHost target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>
