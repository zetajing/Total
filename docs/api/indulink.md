# InduLink 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../sdk-recipes.md#单点和批量读取) · [异常处理](troubleshooting.md)

引用 `InduLink`。下面按声明类型列出 10 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [InduLinkSdk](#indulinksdk) · 10 项

## InduLinkSdk

命名空间 `InduLink`。

### InduLinkSdk 构造函数 · 1

创建 InduLinkSdk 实例，按下表提供初始化数据。

`InduLinkSdk(InduLinkProtocolRegistry protocols, IInduLinkLogger logger = null)` · [源码](../../InduLink/InduLinkSdk.cs#L21)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `protocols` | `InduLink.Runtime.Configuration.InduLinkProtocolRegistry` | 协议注册表 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回新建的 `InduLink.InduLinkSdk` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new InduLinkSdk(protocols, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkSdkExample1
{
    public static InduLink.InduLinkSdk CreateInduLinkSdk(
        InduLink.Runtime.Configuration.InduLinkProtocolRegistry protocols,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return new InduLink.InduLinkSdk(protocols, logger);
    }
}
```

</details>

### CreateClient · 2

使用设备配置构造通信客户端，调用方负责连接和释放。

`IInduLinkClient CreateClient(InduLinkDeviceConfig device)` · [源码](../../InduLink/InduLinkSdk.cs#L69)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `device` | `InduLink.Runtime.Configuration.InduLinkDeviceConfig` | 设备定义 |

**返回**　返回 `InduLink.Abstractions.IInduLinkClient`。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`。

**直接调用**　`var result = target.CreateClient(device);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkSdkExample2
{
    public static InduLink.Abstractions.IInduLinkClient CreateClient(
        InduLink.InduLinkSdk target,
        InduLink.Runtime.Configuration.InduLinkDeviceConfig device)
    {
        return target.CreateClient(device);
    }
}
```

</details>

### CreateDefault · 3

创建包含内置协议注册表的 SDK。

`static InduLinkSdk CreateDefault(IInduLinkLogger logger = null)` · [源码](../../InduLink/InduLinkSdk.cs#L31)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回 `InduLink.InduLinkSdk`。

**直接调用**　`var result = InduLinkSdk.CreateDefault(logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkSdkExample3
{
    public static InduLink.InduLinkSdk CreateDefault(
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return InduLink.InduLinkSdk.CreateDefault(logger);
    }
}
```

</details>

### CreateDeviceHost · 4

创建统一管理设备连接、重连和订阅的宿主，随后调用 StartAsync。

`InduLinkDeviceHost CreateDeviceHost(InduLinkSdkConfig config, string configDirectory, InduLinkDeviceHostOptions options = null)` · [源码](../../InduLink/InduLinkSdk.cs#L105)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `config` | `InduLink.Runtime.Configuration.InduLinkSdkConfig` | 已解析的配置 |
| `configDirectory` | `string` | 解析相对点表路径的基准目录 |
| `options` | `InduLink.Runtime.InduLinkDeviceHostOptions` | 本次操作的配置，见参数类型定义 |

**返回**　返回 `InduLink.Runtime.InduLinkDeviceHost`。

**直接调用**　`var result = target.CreateDeviceHost(config, configDirectory, options);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkSdkExample4
{
    public static InduLink.Runtime.InduLinkDeviceHost CreateDeviceHost(
        InduLink.InduLinkSdk target,
        InduLink.Runtime.Configuration.InduLinkSdkConfig config,
        string configDirectory,
        InduLink.Runtime.InduLinkDeviceHostOptions options)
    {
        return target.CreateDeviceHost(config, configDirectory, options);
    }
}
```

</details>

### CreateDeviceHost · 5

创建统一管理设备连接、重连和订阅的宿主，随后调用 StartAsync。

`InduLinkDeviceHost CreateDeviceHost(string configFilePath)` · [源码](../../InduLink/InduLinkSdk.cs#L99)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `configFilePath` | `string` | 设备配置文件路径 |

**返回**　返回 `InduLink.Runtime.InduLinkDeviceHost`。

**直接调用**　`var result = target.CreateDeviceHost(configFilePath);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkSdkExample5
{
    public static InduLink.Runtime.InduLinkDeviceHost CreateDeviceHost(
        InduLink.InduLinkSdk target,
        string configFilePath)
    {
        return target.CreateDeviceHost(configFilePath);
    }
}
```

</details>

### LoadConfiguration · 6

读取设备配置文件，随后以配置所在目录校验点表。

`InduLinkSdkConfig LoadConfiguration(string filePath)` · [源码](../../InduLink/InduLinkSdk.cs#L49)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filePath` | `string` | 目标文件路径 |

**返回**　返回 `InduLink.Runtime.Configuration.InduLinkSdkConfig`。

**直接调用**　`var result = target.LoadConfiguration(filePath);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkSdkExample6
{
    public static InduLink.Runtime.Configuration.InduLinkSdkConfig LoadConfiguration(
        InduLink.InduLinkSdk target,
        string filePath)
    {
        return target.LoadConfiguration(filePath);
    }
}
```

</details>

### Open · 7

从配置中按设备名创建带点表的客户端。

`InduLinkConfiguredClient Open(string configFilePath, string deviceName)` · [源码](../../InduLink/InduLinkSdk.cs#L89)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `configFilePath` | `string` | 设备配置文件路径 |
| `deviceName` | `string` | 配置中的设备名称 |

**返回**　返回 `InduLink.Runtime.InduLinkConfiguredClient`。

**直接调用**　`var result = target.Open(configFilePath, deviceName);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkSdkExample7
{
    public static InduLink.Runtime.InduLinkConfiguredClient Open(
        InduLink.InduLinkSdk target,
        string configFilePath,
        string deviceName)
    {
        return target.Open(configFilePath, deviceName);
    }
}
```

</details>

### ParseConfiguration · 8

从 JSON 字符串解析设备配置。

`InduLinkSdkConfig ParseConfiguration(string json)` · [源码](../../InduLink/InduLinkSdk.cs#L54)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `json` | `string` | JSON 文本，勿记录凭据 |

**返回**　返回 `InduLink.Runtime.Configuration.InduLinkSdkConfig`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

**直接调用**　`var result = target.ParseConfiguration(json);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkSdkExample8
{
    public static InduLink.Runtime.Configuration.InduLinkSdkConfig ParseConfiguration(
        InduLink.InduLinkSdk target,
        string json)
    {
        return target.ParseConfiguration(json);
    }
}
```

</details>

### SaveConfiguration · 9

将设备配置保存到指定文件，先核对目标路径。

`void SaveConfiguration(InduLinkSdkConfig config, string filePath)` · [源码](../../InduLink/InduLinkSdk.cs#L64)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `config` | `InduLink.Runtime.Configuration.InduLinkSdkConfig` | 已解析的配置 |
| `filePath` | `string` | 目标文件路径 |

**返回**　同步执行，无返回值。

**注意**　此调用改变外部状态。执行前确认目标、权限和恢复方案。

**直接调用**　`target.SaveConfiguration(config, filePath);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkSdkExample9
{
    public static void SaveConfiguration(
        InduLink.InduLinkSdk target,
        InduLink.Runtime.Configuration.InduLinkSdkConfig config,
        string filePath)
    {
        target.SaveConfiguration(config, filePath);
    }
}
```

</details>

### SerializeConfiguration · 10

将配置转换成 JSON 文本，不保存文件。

`string SerializeConfiguration(InduLinkSdkConfig config)` · [源码](../../InduLink/InduLinkSdk.cs#L59)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `config` | `InduLink.Runtime.Configuration.InduLinkSdkConfig` | 已解析的配置 |

**返回**　返回 `string`。

**直接调用**　`var result = target.SerializeConfiguration(config);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkSdkExample10
{
    public static string SerializeConfiguration(
        InduLink.InduLinkSdk target,
        InduLink.Runtime.Configuration.InduLinkSdkConfig config)
    {
        return target.SerializeConfiguration(config);
    }
}
```

</details>
