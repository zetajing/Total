# InduLink.Runtime 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../sdk-recipes.md#设备宿主) · [异常处理](troubleshooting.md)

引用 `InduLink.Runtime`。下面按声明类型列出 90 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [DeviceMonitoringSnapshot](#devicemonitoringsnapshot) · 1 项
- [DeviceValueStream](#devicevaluestream) · 2 项
- [DpapiSecretStore](#dpapisecretstore) · 6 项
- [IInduLinkTagGateway](#iindulinktaggateway) · 4 项
- [InduLinkConfigurationSerializer](#indulinkconfigurationserializer) · 7 项
- [InduLinkConfiguredClient](#indulinkconfiguredclient) · 12 项
- [InduLinkDeviceHost](#indulinkdevicehost) · 6 项
- [InduLinkDeviceStateChangedEventArgs](#indulinkdevicestatechangedeventargs) · 1 项
- [InduLinkDeviceValuesEventArgs](#indulinkdevicevalueseventargs) · 1 项
- [InduLinkHostedDevice](#indulinkhosteddevice) · 13 项
- [InduLinkSdkConfig](#indulinksdkconfig) · 2 项
- [InduLinkTagGateway](#indulinktaggateway) · 6 项
- [ISecretStore](#isecretstore) · 4 项
- [SecretRedactor](#secretredactor) · 2 项
- [TagGatewayDevice](#taggatewaydevice) · 1 项
- [TagGatewayDeviceStateChangedEventArgs](#taggatewaydevicestatechangedeventargs) · 1 项
- [TagGatewayRawReadItem](#taggatewayrawreaditem) · 1 项
- [TagGatewayReadItem](#taggatewayreaditem) · 1 项
- [TagGatewayTag](#taggatewaytag) · 1 项
- [TagGatewayValue](#taggatewayvalue) · 2 项
- [TagGatewayValuesChangedEventArgs](#taggatewayvalueschangedeventargs) · 1 项
- [TagGatewayWriteItem](#taggatewaywriteitem) · 1 项
- [TagGatewayWriteResult](#taggatewaywriteresult) · 4 项
- [TagTable](#tagtable) · 10 项

## DeviceMonitoringSnapshot

命名空间 `InduLink.Runtime`。

### DeviceMonitoringSnapshot 构造函数 · 1

创建 DeviceMonitoringSnapshot 实例，按下表提供初始化数据。

`DeviceMonitoringSnapshot(bool IsStarted, bool IsConnected, bool HasSubscription, long ReconnectAttempts, long ReceivedBatches, DateTimeOffset? LastReceivedUtc, int ActiveStreams, long DroppedBatches, string LastError, HealthSnapshot Health, InduLinkDiagnosticSnapshot Communication)` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.Monitoring.cs#L20)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `IsStarted` | `bool` | 宿主是否已启动 |
| `IsConnected` | `bool` | 客户端是否已连接 |
| `HasSubscription` | `bool` | 是否已建立订阅 |
| `ReconnectAttempts` | `long` | 累计重连尝试次数 |
| `ReceivedBatches` | `long` | 已接收批次数 |
| `LastReceivedUtc` | `System.DateTimeOffset?` | 最近接收时间，UTC |
| `ActiveStreams` | `int` | 当前活跃消费流数 |
| `DroppedBatches` | `long` | 丢弃的批次数 |
| `LastError` | `string` | 最近错误信息 |
| `Health` | `InduLink.Abstractions.HealthSnapshot` | 连接健康快照 |
| `Communication` | `InduLink.Diagnostics.InduLinkDiagnosticSnapshot` | 通信统计快照 |

**返回**　返回新建的 `InduLink.Runtime.DeviceMonitoringSnapshot` 实例。

**直接调用**　`var result = new DeviceMonitoringSnapshot(IsStarted, IsConnected, HasSubscription, ReconnectAttempts, ReceivedBatches, LastReceivedUtc, ActiveStreams, DroppedBatches, LastError, Health, Communication);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class DeviceMonitoringSnapshotExample1
{
    public static InduLink.Runtime.DeviceMonitoringSnapshot CreateDeviceMonitoringSnapshot(
        bool IsStarted,
        bool IsConnected,
        bool HasSubscription,
        long ReconnectAttempts,
        long ReceivedBatches,
        System.DateTimeOffset? LastReceivedUtc,
        int ActiveStreams,
        long DroppedBatches,
        string LastError,
        InduLink.Abstractions.HealthSnapshot Health,
        InduLink.Diagnostics.InduLinkDiagnosticSnapshot Communication)
    {
        return new InduLink.Runtime.DeviceMonitoringSnapshot(
            IsStarted,
            IsConnected,
            HasSubscription,
            ReconnectAttempts,
            ReceivedBatches,
            LastReceivedUtc,
            ActiveStreams,
            DroppedBatches,
            LastError,
            Health,
            Communication);
    }
}
```

</details>

## DeviceValueStream

命名空间 `InduLink.Runtime`。

### Dispose · 2

从宿主移除该消费流，停止继续接收。已入队的记录仍可排空。

`void Dispose()` · [源码](../../InduLink.Runtime/DeviceValueStream.cs#L52)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class DeviceValueStreamExample2
{
    public static void DisposeTarget(
        InduLink.Runtime.DeviceValueStream target)
    {
        target.Dispose();
    }
}
```

</details>

### ReadAllAsync · 3

异步枚举采样流，消费者退出时取消枚举并释放流。

`IAsyncEnumerable<InduLinkDeviceValuesEventArgs> ReadAllAsync(CancellationToken token = default)` · [源码](../../InduLink.Runtime/DeviceValueStream.cs#L32)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　返回 `System.Collections.Generic.IAsyncEnumerable<InduLink.Runtime.InduLinkDeviceValuesEventArgs>`。

**直接调用**　`var result = target.ReadAllAsync(token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class DeviceValueStreamExample3
{
    public static System.Collections.Generic.IAsyncEnumerable<InduLink.Runtime.InduLinkDeviceValuesEventArgs> ReadAllAsync(
        InduLink.Runtime.DeviceValueStream target,
        System.Threading.CancellationToken token)
    {
        return target.ReadAllAsync(token);
    }
}
```

</details>

## DpapiSecretStore

命名空间 `InduLink.Runtime.Security`。

### DpapiSecretStore 构造函数 · 4

创建 DpapiSecretStore 实例，按下表提供初始化数据。

`DpapiSecretStore(string directory, byte[] optionalEntropy = null)` · [源码](../../InduLink.Runtime/Security/SecretStore.cs#L31)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `directory` | `string` | 文件所属目录 |
| `optionalEntropy` | `byte[]` | 可选附加熵，读取时保持一致 |

**返回**　返回新建的 `InduLink.Runtime.Security.DpapiSecretStore` 实例。

**注意**　仅限 Windows。使用与保存时匹配的用户环境和附加熵。禁止输出解密内容。

声明或方法体中可见的异常包括 `PlatformNotSupportedException`、`ArgumentException`。

**直接调用**　`var result = new DpapiSecretStore(directory, optionalEntropy);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public static class DpapiSecretStoreExample4
{
    public static InduLink.Runtime.Security.DpapiSecretStore CreateDpapiSecretStore(
        string directory,
        byte[] optionalEntropy)
    {
        return new InduLink.Runtime.Security.DpapiSecretStore(directory, optionalEntropy);
    }
}
```

</details>

### Dispose · 5

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Runtime/Security/SecretStore.cs#L136)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　仅限 Windows。使用与保存时匹配的用户环境和附加熵。禁止输出解密内容。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public static class DpapiSecretStoreExample5
{
    public static void DisposeTarget(
        InduLink.Runtime.Security.DpapiSecretStore target)
    {
        target.Dispose();
    }
}
```

</details>

### Get · 6

按名称读取受保护的值，结果不可写入日志。

`string Get(string name)` · [源码](../../InduLink.Runtime/Security/SecretStore.cs#L72)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `string`。

**注意**　仅限 Windows。使用与保存时匹配的用户环境和附加熵。禁止输出解密内容。

声明或方法体中可见的异常包括 `KeyNotFoundException`。

**直接调用**　`var result = target.Get(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public static class DpapiSecretStoreExample6
{
    public static string Get(
        InduLink.Runtime.Security.DpapiSecretStore target,
        string name)
    {
        return target.Get(name);
    }
}
```

</details>

### Remove · 7

移除指定名称对应的记录。

`bool Remove(string name)` · [源码](../../InduLink.Runtime/Security/SecretStore.cs#L118)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `bool`。

**注意**　仅限 Windows。使用与保存时匹配的用户环境和附加熵。禁止输出解密内容。

**直接调用**　`var result = target.Remove(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public static class DpapiSecretStoreExample7
{
    public static bool Remove(
        InduLink.Runtime.Security.DpapiSecretStore target,
        string name)
    {
        return target.Remove(name);
    }
}
```

</details>

### Set · 8

按名称保存受保护的值。

`void Set(string name, string value)` · [源码](../../InduLink.Runtime/Security/SecretStore.cs#L40)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `string` | 需要保护的内容，不得记录明文 |

**返回**　同步执行，无返回值。

**注意**　仅限 Windows。使用与保存时匹配的用户环境和附加熵。禁止输出解密内容。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`target.Set(name, value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public static class DpapiSecretStoreExample8
{
    public static void Set(
        InduLink.Runtime.Security.DpapiSecretStore target,
        string name,
        string value)
    {
        target.Set(name, value);
    }
}
```

</details>

### TryGet · 9

按名称查找，成功时使用输出对象。

`bool TryGet(string name, out string value)` · [源码](../../InduLink.Runtime/Security/SecretStore.cs#L79)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `out string` | 需要保护的内容，不得记录明文 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　仅限 Windows。使用与保存时匹配的用户环境和附加熵。禁止输出解密内容。

声明或方法体中可见的异常包括 `InvalidDataException`。

**直接调用**　`var result = target.TryGet(name, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public static class DpapiSecretStoreExample9
{
    public static bool TryGet(
        InduLink.Runtime.Security.DpapiSecretStore target,
        string name,
        out string value)
    {
        return target.TryGet(name, out value);
    }
}
```

</details>

## IInduLinkTagGateway

命名空间 `InduLink.Runtime`。

### GetTags · 10

查询点表中可用的标签定义。

`IReadOnlyList<TagGatewayTag> GetTags(string deviceName)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L33)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |

**返回**　返回 `System.Collections.Generic.IReadOnlyList<InduLink.Runtime.TagGatewayTag>`。

**直接调用**　`var result = target.GetTags(deviceName);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkTagGatewayExample10
{
    public static System.Collections.Generic.IReadOnlyList<InduLink.Runtime.TagGatewayTag> GetTags(
        InduLink.Runtime.IInduLinkTagGateway target,
        string deviceName)
    {
        return target.GetTags(deviceName);
    }
}
```

</details>

### ReadAddressAsync · 11

按原始协议地址直接读取，核对类型与数据长度。

`Task<TagGatewayValue> ReadAddressAsync(TagGatewayRawReadItem item, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L36)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `item` | `InduLink.Runtime.TagGatewayRawReadItem` | 当前项目 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Runtime.TagGatewayValue`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await target.ReadAddressAsync(item, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkTagGatewayExample11
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.TagGatewayValue> ReadAddressAsync(
        InduLink.Runtime.IInduLinkTagGateway target,
        InduLink.Runtime.TagGatewayRawReadItem item,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAddressAsync(item, cancellationToken);
    }
}
```

</details>

### ReadAsync · 12

按请求读取设备数据。

`Task<IReadOnlyList<TagGatewayValue>> ReadAsync(IReadOnlyCollection<TagGatewayReadItem> items, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L34)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `items` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Runtime.TagGatewayReadItem>` | 本次处理的项目列表 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Runtime.TagGatewayValue>`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await target.ReadAsync(items, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkTagGatewayExample12
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Runtime.TagGatewayValue>> ReadAsync(
        InduLink.Runtime.IInduLinkTagGateway target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Runtime.TagGatewayReadItem> items,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAsync(items, cancellationToken);
    }
}
```

</details>

### WriteAsync · 13

按目标点的数据类型提交写入。

`Task<IReadOnlyList<TagGatewayWriteResult>> WriteAsync(IReadOnlyCollection<TagGatewayWriteItem> items, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L35)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `items` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Runtime.TagGatewayWriteItem>` | 本次处理的项目列表 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Runtime.TagGatewayWriteResult>`。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`var result = await target.WriteAsync(items, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IInduLinkTagGatewayExample13
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Runtime.TagGatewayWriteResult>> WriteAsync(
        InduLink.Runtime.IInduLinkTagGateway target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Runtime.TagGatewayWriteItem> items,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteAsync(items, cancellationToken);
    }
}
```

</details>

## InduLinkConfigurationSerializer

命名空间 `InduLink.Runtime.Configuration`。

### InduLinkConfigurationSerializer 构造函数 · 14

创建 InduLinkConfigurationSerializer 实例，按下表提供初始化数据。

`InduLinkConfigurationSerializer(InduLinkProtocolRegistry registry)` · [源码](../../InduLink.Runtime/Configuration/InduLinkConfiguration.cs#L97)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `registry` | `InduLink.Runtime.Configuration.InduLinkProtocolRegistry` | 注册表实例 |

**返回**　返回新建的 `InduLink.Runtime.Configuration.InduLinkConfigurationSerializer` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new InduLinkConfigurationSerializer(registry);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfigurationSerializerExample14
{
    public static InduLink.Runtime.Configuration.InduLinkConfigurationSerializer CreateInduLinkConfigurationSerializer(
        InduLink.Runtime.Configuration.InduLinkProtocolRegistry registry)
    {
        return new InduLink.Runtime.Configuration.InduLinkConfigurationSerializer(registry);
    }
}
```

</details>

### Load · 15

从文件加载配置。

`InduLinkSdkConfig Load(string filePath)` · [源码](../../InduLink.Runtime/Configuration/InduLinkConfiguration.cs#L108)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filePath` | `string` | 目标文件路径 |

**返回**　返回 `InduLink.Runtime.Configuration.InduLinkSdkConfig`。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`var result = target.Load(filePath);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfigurationSerializerExample15
{
    public static InduLink.Runtime.Configuration.InduLinkSdkConfig Load(
        InduLink.Runtime.Configuration.InduLinkConfigurationSerializer target,
        string filePath)
    {
        return target.Load(filePath);
    }
}
```

</details>

### Parse · 16

将地址或配置文本解析成内部对象。

`InduLinkSdkConfig Parse(string json)` · [源码](../../InduLink.Runtime/Configuration/InduLinkConfiguration.cs#L114)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `json` | `string` | JSON 文本，勿记录凭据 |

**返回**　返回 `InduLink.Runtime.Configuration.InduLinkSdkConfig`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `ArgumentException`、`JsonSerializationException`。

**直接调用**　`var result = target.Parse(json);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfigurationSerializerExample16
{
    public static InduLink.Runtime.Configuration.InduLinkSdkConfig Parse(
        InduLink.Runtime.Configuration.InduLinkConfigurationSerializer target,
        string json)
    {
        return target.Parse(json);
    }
}
```

</details>

### ParseSettings · 17

按注册的协议类型解析设置。

`IProtocolSettings ParseSettings(string protocol, string json)` · [源码](../../InduLink.Runtime/Configuration/InduLinkConfiguration.cs#L161)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `protocol` | `string` | 协议标识 |
| `json` | `string` | JSON 文本，勿记录凭据 |

**返回**　返回 `InduLink.Runtime.Configuration.IProtocolSettings`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`var result = target.ParseSettings(protocol, json);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfigurationSerializerExample17
{
    public static InduLink.Runtime.Configuration.IProtocolSettings ParseSettings(
        InduLink.Runtime.Configuration.InduLinkConfigurationSerializer target,
        string protocol,
        string json)
    {
        return target.ParseSettings(protocol, json);
    }
}
```

</details>

### Save · 18

保存配置到指定路径。

`void Save(InduLinkSdkConfig config, string filePath)` · [源码](../../InduLink.Runtime/Configuration/InduLinkConfiguration.cs#L134)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `config` | `InduLink.Runtime.Configuration.InduLinkSdkConfig` | 已解析的配置 |
| `filePath` | `string` | 目标文件路径 |

**返回**　同步执行，无返回值。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`target.Save(config, filePath);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfigurationSerializerExample18
{
    public static void Save(
        InduLink.Runtime.Configuration.InduLinkConfigurationSerializer target,
        InduLink.Runtime.Configuration.InduLinkSdkConfig config,
        string filePath)
    {
        target.Save(config, filePath);
    }
}
```

</details>

### Serialize · 19

生成配置文本。

`string Serialize(InduLinkSdkConfig config)` · [源码](../../InduLink.Runtime/Configuration/InduLinkConfiguration.cs#L126)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `config` | `InduLink.Runtime.Configuration.InduLinkSdkConfig` | 已解析的配置 |

**返回**　返回 `string`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = target.Serialize(config);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfigurationSerializerExample19
{
    public static string Serialize(
        InduLink.Runtime.Configuration.InduLinkConfigurationSerializer target,
        InduLink.Runtime.Configuration.InduLinkSdkConfig config)
    {
        return target.Serialize(config);
    }
}
```

</details>

### SerializeSettings · 20

序列化指定协议的设置。

`string SerializeSettings(IProtocolSettings settings)` · [源码](../../InduLink.Runtime/Configuration/InduLinkConfiguration.cs#L155)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `settings` | `InduLink.Runtime.Configuration.IProtocolSettings` | 与所选协议匹配的参数 |

**返回**　返回 `string`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = target.SerializeSettings(settings);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfigurationSerializerExample20
{
    public static string SerializeSettings(
        InduLink.Runtime.Configuration.InduLinkConfigurationSerializer target,
        InduLink.Runtime.Configuration.IProtocolSettings settings)
    {
        return target.SerializeSettings(settings);
    }
}
```

</details>

## InduLinkConfiguredClient

命名空间 `InduLink.Runtime`。

### InduLinkConfiguredClient 构造函数 · 21

用给定参数构造 InduLinkConfiguredClient，调用方负责管理实例的生命周期。

`InduLinkConfiguredClient(string deviceName, IInduLinkClient client, TagTable tags)` · [源码](../../InduLink.Runtime/InduLinkConfiguredClient.cs#L11)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |
| `client` | `InduLink.Abstractions.IInduLinkClient` | 使用的通信客户端 |
| `tags` | `InduLink.Runtime.TagTable` | 点位集合，顺序与结果对应 |

**返回**　返回新建的 `InduLink.Runtime.InduLinkConfiguredClient` 实例。

声明或方法体中可见的异常包括 `ArgumentException`、`ArgumentNullException`。

**直接调用**　`var result = new InduLinkConfiguredClient(deviceName, client, tags);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfiguredClientExample21
{
    public static InduLink.Runtime.InduLinkConfiguredClient CreateInduLinkConfiguredClient(
        string deviceName,
        InduLink.Abstractions.IInduLinkClient client,
        InduLink.Runtime.TagTable tags)
    {
        return new InduLink.Runtime.InduLinkConfiguredClient(deviceName, client, tags);
    }
}
```

</details>

### ConnectAsync · 22

建立连接。等待成功后再发起读写。

`Task ConnectAsync(CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkConfiguredClient.cs#L23)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.ConnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfiguredClientExample22
{
    public static System.Threading.Tasks.Task ConnectAsync(
        InduLink.Runtime.InduLinkConfiguredClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ConnectAsync(cancellationToken);
    }
}
```

</details>

### DisconnectAsync · 23

主动断开连接，停止使用原会话的数据。

`Task DisconnectAsync(CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkConfiguredClient.cs#L28)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisconnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfiguredClientExample23
{
    public static System.Threading.Tasks.Task DisconnectAsync(
        InduLink.Runtime.InduLinkConfiguredClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DisconnectAsync(cancellationToken);
    }
}
```

</details>

### Dispose · 24

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Runtime/InduLinkConfiguredClient.cs#L101)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfiguredClientExample24
{
    public static void DisposeTarget(
        InduLink.Runtime.InduLinkConfiguredClient target)
    {
        target.Dispose();
    }
}
```

</details>

### DisposeAsync · 25

异步释放资源，退出前等待完成。

`ValueTask DisposeAsync()` · [源码](../../InduLink.Runtime/InduLinkConfiguredClient.cs#L106)

无需传入参数。

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisposeAsync();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfiguredClientExample25
{
    public static System.Threading.Tasks.ValueTask DisposeAsync(
        InduLink.Runtime.InduLinkConfiguredClient target)
    {
        return target.DisposeAsync();
    }
}
```

</details>

### ReadAsync · 26

按请求读取设备数据。

`Task<DataValue> ReadAsync(string tagName, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkConfiguredClient.cs#L33)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tagName` | `string` | 点表名称，区别于物理地址 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Abstractions.DataValue`。先检查 Quality 和 ErrorMessage，再读取 Value。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await target.ReadAsync(tagName, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfiguredClientExample26
{
    public static System.Threading.Tasks.Task<InduLink.Abstractions.DataValue> ReadAsync(
        InduLink.Runtime.InduLinkConfiguredClient target,
        string tagName,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAsync(tagName, cancellationToken);
    }
}
```

</details>

### ReadAsync · 27

按请求读取设备数据。

`Task<T> ReadAsync<T>(string tagName, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkConfiguredClient.cs#L39)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tagName` | `string` | 点表名称，区别于物理地址 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `T`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await target.ReadAsync<T>(tagName, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfiguredClientExample27
{
    public static System.Threading.Tasks.Task<T> ReadAsync<T>(
        InduLink.Runtime.InduLinkConfiguredClient target,
        string tagName,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAsync<T>(tagName, cancellationToken);
    }
}
```

</details>

### ReadManyAsync · 28

按业务名称读取指定点位，并允许取消本次读取；保留名称首次出现的顺序。

`Task<InduLinkTagReadResult> ReadManyAsync(IReadOnlyCollection<string> tagNames, CancellationToken cancellationToken)` · [源码](../../InduLink.Runtime/InduLinkConfiguredClient.cs#L60)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tagNames` | `System.Collections.Generic.IReadOnlyCollection<string>` | 待选点名列表 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Runtime.InduLinkTagReadResult`。

**注意**　读取完成后按名称使用 TryGetByName 或遍历 Values。多报文不保证对应同一 PLC 扫描周期。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`。

**直接调用**　`var result = await target.ReadManyAsync(tagNames, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfiguredClientExample28
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.InduLinkTagReadResult> ReadManyAsync(
        InduLink.Runtime.InduLinkConfiguredClient target,
        System.Collections.Generic.IReadOnlyCollection<string> tagNames,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadManyAsync(tagNames, cancellationToken);
    }
}
```

</details>

### ReadManyAsync · 29

批量读取所选点位，按点核对返回值。

`Task<InduLinkTagReadResult> ReadManyAsync(CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkConfiguredClient.cs#L45)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Runtime.InduLinkTagReadResult`。

**注意**　读取完成后按名称使用 TryGetByName 或遍历 Values。多报文不保证对应同一 PLC 扫描周期。

**直接调用**　`var result = await target.ReadManyAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfiguredClientExample29
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.InduLinkTagReadResult> ReadManyAsync(
        InduLink.Runtime.InduLinkConfiguredClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadManyAsync(cancellationToken);
    }
}
```

</details>

### ReadManyAsync · 30

按业务名称读取至少两个点位；名称不区分大小写，重复名称只读取一次。单个名称可用集合重载。

`Task<InduLinkTagReadResult> ReadManyAsync(string firstTagName, string secondTagName, params string[] additionalTagNames)` · [源码](../../InduLink.Runtime/InduLinkConfiguredClient.cs#L51)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `firstTagName` | `string` | 第一项点名 |
| `secondTagName` | `string` | 第二项点名 |
| `additionalTagNames` | `string[]` | 其余点名，按传入顺序读取 |

**返回**　等待后得到 `InduLink.Runtime.InduLinkTagReadResult`。

**注意**　读取完成后按名称使用 TryGetByName 或遍历 Values。多报文不保证对应同一 PLC 扫描周期。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = await target.ReadManyAsync(firstTagName, secondTagName, additionalTagNames);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfiguredClientExample30
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.InduLinkTagReadResult> ReadManyAsync(
        InduLink.Runtime.InduLinkConfiguredClient target,
        string firstTagName,
        string secondTagName,
        string[] additionalTagNames)
    {
        return target.ReadManyAsync(firstTagName, secondTagName, additionalTagNames);
    }
}
```

</details>

### WriteAsync · 31

按目标点的数据类型提交写入。

`Task WriteAsync(string tagName, object value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkConfiguredClient.cs#L79)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tagName` | `string` | 点表名称，区别于物理地址 |
| `value` | `object` | 与声明类型匹配的值 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.WriteAsync(tagName, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfiguredClientExample31
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Runtime.InduLinkConfiguredClient target,
        string tagName,
        object value,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteAsync(tagName, value, cancellationToken);
    }
}
```

</details>

### WriteManyAsync · 32

批量提交写入，拆包后可能部分成功。

`Task WriteManyAsync(IReadOnlyDictionary<string, object> values, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkConfiguredClient.cs#L85)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `values` | `System.Collections.Generic.IReadOnlyDictionary<string, object>` | 多个值或结果，核对顺序和类型 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`await target.WriteManyAsync(values, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkConfiguredClientExample32
{
    public static System.Threading.Tasks.Task WriteManyAsync(
        InduLink.Runtime.InduLinkConfiguredClient target,
        System.Collections.Generic.IReadOnlyDictionary<string, object> values,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteManyAsync(values, cancellationToken);
    }
}
```

</details>

## InduLinkDeviceHost

命名空间 `InduLink.Runtime`。

### InduLinkDeviceHost 构造函数 · 33

使用已解析配置创建设备主机，clientFactory 可用于自定义协议客户端或测试。

`InduLinkDeviceHost(InduLinkSdkConfig config, string configDirectory, Func<InduLinkDeviceConfig, IInduLinkClient> clientFactory, IInduLinkLogger logger = null, InduLinkDeviceHostOptions options = null)` · [源码](../../InduLink.Runtime/InduLinkDeviceHost.cs#L38)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `config` | `InduLink.Runtime.Configuration.InduLinkSdkConfig` | 已解析的配置 |
| `configDirectory` | `string` | 解析相对点表路径的基准目录 |
| `clientFactory` | `System.Func<InduLink.Runtime.Configuration.InduLinkDeviceConfig, InduLink.Abstractions.IInduLinkClient>` | 按设备配置创建客户端的委托 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |
| `options` | `InduLink.Runtime.InduLinkDeviceHostOptions` | 本次操作的配置，见参数类型定义 |

**返回**　返回新建的 `InduLink.Runtime.InduLinkDeviceHost` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`、`ArgumentOutOfRangeException`、`InvalidOperationException`。

**直接调用**　`var result = new InduLinkDeviceHost(config, configDirectory, clientFactory, logger, options);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDeviceHostExample33
{
    public static InduLink.Runtime.InduLinkDeviceHost CreateInduLinkDeviceHost(
        InduLink.Runtime.Configuration.InduLinkSdkConfig config,
        string configDirectory,
        System.Func<InduLink.Runtime.Configuration.InduLinkDeviceConfig, InduLink.Abstractions.IInduLinkClient> clientFactory,
        InduLink.Diagnostics.IInduLinkLogger logger,
        InduLink.Runtime.InduLinkDeviceHostOptions options)
    {
        return new InduLink.Runtime.InduLinkDeviceHost(config, configDirectory, clientFactory, logger, options);
    }
}
```

</details>

### Dispose · 34

停止设备主机并释放所有底层协议客户端。

`void Dispose()` · [源码](../../InduLink.Runtime/InduLinkDeviceHost.cs#L255)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDeviceHostExample34
{
    public static void DisposeTarget(
        InduLink.Runtime.InduLinkDeviceHost target)
    {
        target.Dispose();
    }
}
```

</details>

### DisposeAsync · 35

异步停止设备主机并释放全部底层协议客户端。

`ValueTask DisposeAsync()` · [源码](../../InduLink.Runtime/InduLinkDeviceHost.cs#L261)

无需传入参数。

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisposeAsync();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDeviceHostExample35
{
    public static System.Threading.Tasks.ValueTask DisposeAsync(
        InduLink.Runtime.InduLinkDeviceHost target)
    {
        return target.DisposeAsync();
    }
}
```

</details>

### Get · 36

按配置的设备名取得宿主已管理的设备。不会创建第二个连接。

`InduLinkHostedDevice Get(string deviceName)` · [源码](../../InduLink.Runtime/InduLinkDeviceHost.cs#L241)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |

**返回**　返回 `InduLink.Runtime.InduLinkHostedDevice`。

声明或方法体中可见的异常包括 `ArgumentException`、`KeyNotFoundException`。

**直接调用**　`var result = target.Get(deviceName);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDeviceHostExample36
{
    public static InduLink.Runtime.InduLinkHostedDevice Get(
        InduLink.Runtime.InduLinkDeviceHost target,
        string deviceName)
    {
        return target.Get(deviceName);
    }
}
```

</details>

### StartAsync · 37

启动所有已启用设备。单台连接失败可独立恢复，启动返回不代表全部设备在线。

`Task StartAsync(CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkDeviceHost.cs#L133)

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
public static class InduLinkDeviceHostExample37
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Runtime.InduLinkDeviceHost target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 38

停止全部设备的轮询与重连任务并断开连接。

`Task StopAsync(CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkDeviceHost.cs#L210)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

声明或方法体中可见的异常包括 `TimeoutException`。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDeviceHostExample38
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Runtime.InduLinkDeviceHost target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## InduLinkDeviceStateChangedEventArgs

命名空间 `InduLink.Runtime`。

### InduLinkDeviceStateChangedEventArgs 构造函数 · 39

创建设备状态变化事件。

`InduLinkDeviceStateChangedEventArgs(string deviceName, HealthSnapshot health, string errorMessage)` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.cs#L524)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |
| `health` | `InduLink.Abstractions.HealthSnapshot` | 当次连接健康快照 |
| `errorMessage` | `string` | 失败原因，勿包含凭据 |

**返回**　返回新建的 `InduLink.Runtime.InduLinkDeviceStateChangedEventArgs` 实例。

**直接调用**　`var result = new InduLinkDeviceStateChangedEventArgs(deviceName, health, errorMessage);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDeviceStateChangedEventArgsExample39
{
    public static InduLink.Runtime.InduLinkDeviceStateChangedEventArgs CreateInduLinkDeviceStateChangedEventArgs(
        string deviceName,
        InduLink.Abstractions.HealthSnapshot health,
        string errorMessage)
    {
        return new InduLink.Runtime.InduLinkDeviceStateChangedEventArgs(deviceName, health, errorMessage);
    }
}
```

</details>

## InduLinkDeviceValuesEventArgs

命名空间 `InduLink.Runtime`。

### InduLinkDeviceValuesEventArgs 构造函数 · 40

创建设备批量读取事件。

`InduLinkDeviceValuesEventArgs(string deviceName, IReadOnlyList<InduLinkTag> tags, IReadOnlyList<DataValue> values, DateTimeOffset timestamp)` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.cs#L545)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |
| `tags` | `System.Collections.Generic.IReadOnlyList<InduLink.Runtime.InduLinkTag>` | 点位集合，顺序与结果对应 |
| `values` | `System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.DataValue>` | 多个值或结果，核对顺序和类型 |
| `timestamp` | `System.DateTimeOffset` | 采集或事件时间 |

**返回**　返回新建的 `InduLink.Runtime.InduLinkDeviceValuesEventArgs` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new InduLinkDeviceValuesEventArgs(deviceName, tags, values, timestamp);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkDeviceValuesEventArgsExample40
{
    public static InduLink.Runtime.InduLinkDeviceValuesEventArgs CreateInduLinkDeviceValuesEventArgs(
        string deviceName,
        System.Collections.Generic.IReadOnlyList<InduLink.Runtime.InduLinkTag> tags,
        System.Collections.Generic.IReadOnlyList<InduLink.Abstractions.DataValue> values,
        System.DateTimeOffset timestamp)
    {
        return new InduLink.Runtime.InduLinkDeviceValuesEventArgs(deviceName, tags, values, timestamp);
    }
}
```

</details>

## InduLinkHostedDevice

命名空间 `InduLink.Runtime`。

### Dispose · 41

停止后台任务并释放底层协议客户端。

`void Dispose()` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.cs#L250)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkHostedDeviceExample41
{
    public static void DisposeTarget(
        InduLink.Runtime.InduLinkHostedDevice target)
    {
        target.Dispose();
    }
}
```

</details>

### DisposeAsync · 42

异步停止后台任务并释放底层协议客户端。

`ValueTask DisposeAsync()` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.cs#L256)

无需传入参数。

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisposeAsync();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkHostedDeviceExample42
{
    public static System.Threading.Tasks.ValueTask DisposeAsync(
        InduLink.Runtime.InduLinkHostedDevice target)
    {
        return target.DisposeAsync();
    }
}
```

</details>

### GetMonitoringSnapshot · 43

取得宿主监控快照，排查掉线和慢消费者。

`DeviceMonitoringSnapshot GetMonitoringSnapshot()` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.Monitoring.cs#L70)

无需传入参数。

**返回**　返回 `InduLink.Runtime.DeviceMonitoringSnapshot`。

**注意**　State 表示设备总体状态。逐点判断是否有效仍要调用 TryGetFresh。

**直接调用**　`var result = target.GetMonitoringSnapshot();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkHostedDeviceExample43
{
    public static InduLink.Runtime.DeviceMonitoringSnapshot GetMonitoringSnapshot(
        InduLink.Runtime.InduLinkHostedDevice target)
    {
        return target.GetMonitoringSnapshot();
    }
}
```

</details>

### OpenValueStream · 44

流跨设备重连保留，调用方释放流或宿主时结束，允许排空已接收样本。

`DeviceValueStream OpenValueStream(int capacity)` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.Monitoring.cs#L58)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `capacity` | `int` | 容量上限 |

**返回**　返回 `InduLink.Runtime.DeviceValueStream`。

**注意**　保存订阅标识或流实例，在停止时取消订阅并释放。回调不要直接写界面。

**直接调用**　`var result = target.OpenValueStream(capacity);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkHostedDeviceExample44
{
    public static InduLink.Runtime.DeviceValueStream OpenValueStream(
        InduLink.Runtime.InduLinkHostedDevice target,
        int capacity)
    {
        return target.OpenValueStream(capacity);
    }
}
```

</details>

### ReadAsync · 45

按点位名称读取原始数据值。

`Task<DataValue> ReadAsync(string tagName, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.cs#L106)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tagName` | `string` | 点表名称，区别于物理地址 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Abstractions.DataValue`。先检查 Quality 和 ErrorMessage，再读取 Value。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await target.ReadAsync(tagName, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkHostedDeviceExample45
{
    public static System.Threading.Tasks.Task<InduLink.Abstractions.DataValue> ReadAsync(
        InduLink.Runtime.InduLinkHostedDevice target,
        string tagName,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAsync(tagName, cancellationToken);
    }
}
```

</details>

### ReadAsync · 46

按点名访问设备并转换为 T。只读缓存请用 TryGetFresh。

`Task<T> ReadAsync<T>(string tagName, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.cs#L112)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tagName` | `string` | 点表名称，区别于物理地址 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `T`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

**直接调用**　`var result = await target.ReadAsync<T>(tagName, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkHostedDeviceExample46
{
    public static System.Threading.Tasks.Task<T> ReadAsync<T>(
        InduLink.Runtime.InduLinkHostedDevice target,
        string tagName,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAsync<T>(tagName, cancellationToken);
    }
}
```

</details>

### ReadCachedOrRefreshAsync · 47

优先使用有效样本，未命中时同一连接的同一点位只刷新一次。

`Task<TValue> ReadCachedOrRefreshAsync<TValue>(string name, TimeSpan max_age, CancellationToken token = default)` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.cs#L88)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `max_age` | `System.TimeSpan` | 允许的最大缓存年龄，应大于零 |
| `token` | `System.Threading.CancellationToken` | 本次操作的取消令牌 |

**返回**　等待后得到 `TValue`。

**注意**　过期后可能发起网络通信。界面 Timer 只显示数据时使用 TryGetFresh。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`、`InduLinkConnectionException`。

**直接调用**　`var result = await target.ReadCachedOrRefreshAsync<TValue>(name, max_age, token);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkHostedDeviceExample47
{
    public static System.Threading.Tasks.Task<TValue> ReadCachedOrRefreshAsync<TValue>(
        InduLink.Runtime.InduLinkHostedDevice target,
        string name,
        System.TimeSpan max_age,
        System.Threading.CancellationToken token)
    {
        return target.ReadCachedOrRefreshAsync<TValue>(name, max_age, token);
    }
}
```

</details>

### ReadManyAsync · 48

按业务名称读取指定点位，并允许取消本次读取。

`Task<InduLinkTagReadResult> ReadManyAsync(IReadOnlyCollection<string> tagNames, CancellationToken cancellationToken)` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.cs#L130)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tagNames` | `System.Collections.Generic.IReadOnlyCollection<string>` | 待选点名列表 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Runtime.InduLinkTagReadResult`。

**注意**　读取完成后按名称使用 TryGetByName 或遍历 Values。多报文不保证对应同一 PLC 扫描周期。

**直接调用**　`var result = await target.ReadManyAsync(tagNames, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkHostedDeviceExample48
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.InduLinkTagReadResult> ReadManyAsync(
        InduLink.Runtime.InduLinkHostedDevice target,
        System.Collections.Generic.IReadOnlyCollection<string> tagNames,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadManyAsync(tagNames, cancellationToken);
    }
}
```

</details>

### ReadManyAsync · 49

读取该设备点位表中的全部点位。

`Task<InduLinkTagReadResult> ReadManyAsync(CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.cs#L118)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Runtime.InduLinkTagReadResult`。

**注意**　读取完成后按名称使用 TryGetByName 或遍历 Values。多报文不保证对应同一 PLC 扫描周期。

**直接调用**　`var result = await target.ReadManyAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkHostedDeviceExample49
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.InduLinkTagReadResult> ReadManyAsync(
        InduLink.Runtime.InduLinkHostedDevice target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadManyAsync(cancellationToken);
    }
}
```

</details>

### ReadManyAsync · 50

按业务名称读取至少两个点位；单个名称可用集合重载。

`Task<InduLinkTagReadResult> ReadManyAsync(string firstTagName, string secondTagName, params string[] additionalTagNames)` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.cs#L124)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `firstTagName` | `string` | 第一项点名 |
| `secondTagName` | `string` | 第二项点名 |
| `additionalTagNames` | `string[]` | 其余点名，按传入顺序读取 |

**返回**　等待后得到 `InduLink.Runtime.InduLinkTagReadResult`。

**注意**　读取完成后按名称使用 TryGetByName 或遍历 Values。多报文不保证对应同一 PLC 扫描周期。

**直接调用**　`var result = await target.ReadManyAsync(firstTagName, secondTagName, additionalTagNames);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkHostedDeviceExample50
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.InduLinkTagReadResult> ReadManyAsync(
        InduLink.Runtime.InduLinkHostedDevice target,
        string firstTagName,
        string secondTagName,
        string[] additionalTagNames)
    {
        return target.ReadManyAsync(firstTagName, secondTagName, additionalTagNames);
    }
}
```

</details>

### TryGetFresh · 51

只取本次连接的有效样本，不发起通信。变化订阅长时间无新样本会过期。

`bool TryGetFresh<TValue>(string name, TimeSpan max_age, out TValue value)` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.cs#L74)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `max_age` | `System.TimeSpan` | 允许的最大缓存年龄，应大于零 |
| `value` | `out TValue` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　只查当前连接缓存。返回 false 时检查首次采样、质量、过期和断线，不显示旧值。

**直接调用**　`var result = target.TryGetFresh<TValue>(name, max_age, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkHostedDeviceExample51
{
    public static bool TryGetFresh<TValue>(
        InduLink.Runtime.InduLinkHostedDevice target,
        string name,
        System.TimeSpan max_age,
        out TValue value)
    {
        return target.TryGetFresh<TValue>(name, max_age, out value);
    }
}
```

</details>

### WriteAsync · 52

按点位名称写入一个值。

`Task WriteAsync(string tagName, object value, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.cs#L138)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tagName` | `string` | 点表名称，区别于物理地址 |
| `value` | `object` | 与声明类型匹配的值 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.WriteAsync(tagName, value, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkHostedDeviceExample52
{
    public static System.Threading.Tasks.Task WriteAsync(
        InduLink.Runtime.InduLinkHostedDevice target,
        string tagName,
        object value,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteAsync(tagName, value, cancellationToken);
    }
}
```

</details>

### WriteManyAsync · 53

按点位名称批量写入值。

`Task WriteManyAsync(IReadOnlyDictionary<string, object> values, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkHostedDevice.cs#L144)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `values` | `System.Collections.Generic.IReadOnlyDictionary<string, object>` | 多个值或结果，核对顺序和类型 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

**直接调用**　`await target.WriteManyAsync(values, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkHostedDeviceExample53
{
    public static System.Threading.Tasks.Task WriteManyAsync(
        InduLink.Runtime.InduLinkHostedDevice target,
        System.Collections.Generic.IReadOnlyDictionary<string, object> values,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteManyAsync(values, cancellationToken);
    }
}
```

</details>

## InduLinkSdkConfig

命名空间 `InduLink.Runtime.Configuration`。

### FindDevice · 54

在设备配置中按名称查找目标。

`InduLinkDeviceConfig FindDevice(string name)` · [源码](../../InduLink.Runtime/Configuration/InduLinkConfiguration.cs#L25)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.Configuration.InduLinkDeviceConfig`。

声明或方法体中可见的异常包括 `ArgumentException`、`KeyNotFoundException`。

**直接调用**　`var result = target.FindDevice(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkSdkConfigExample54
{
    public static InduLink.Runtime.Configuration.InduLinkDeviceConfig FindDevice(
        InduLink.Runtime.Configuration.InduLinkSdkConfig target,
        string name)
    {
        return target.FindDevice(name);
    }
}
```

</details>

### Validate · 55

检查配置并收集校验结果，不能据此判断设备在线。

`InduLinkConfigValidationResult Validate(string configDirectory, InduLinkProtocolRegistry registry, IInduLinkLogger logger = null)` · [源码](../../InduLink.Runtime/Configuration/InduLinkConfiguration.cs#L33)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `configDirectory` | `string` | 解析相对点表路径的基准目录 |
| `registry` | `InduLink.Runtime.Configuration.InduLinkProtocolRegistry` | 注册表实例 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回 `InduLink.Runtime.Configuration.InduLinkConfigValidationResult`。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = target.Validate(configDirectory, registry, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkSdkConfigExample55
{
    public static InduLink.Runtime.Configuration.InduLinkConfigValidationResult Validate(
        InduLink.Runtime.Configuration.InduLinkSdkConfig target,
        string configDirectory,
        InduLink.Runtime.Configuration.InduLinkProtocolRegistry registry,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return target.Validate(configDirectory, registry, logger);
    }
}
```

</details>

## InduLinkTagGateway

命名空间 `InduLink.Runtime`。

### InduLinkTagGateway 构造函数 · 56

创建 InduLinkTagGateway 实例，按下表提供初始化数据。

`InduLinkTagGateway(InduLinkDeviceHost host, InduLinkTagGatewayOptions options = null)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L47)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `host` | `InduLink.Runtime.InduLinkDeviceHost` | 目标主机名或 IP |
| `options` | `InduLink.Runtime.InduLinkTagGatewayOptions` | 本次操作的配置，见参数类型定义 |

**返回**　返回新建的 `InduLink.Runtime.InduLinkTagGateway` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new InduLinkTagGateway(host, options);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagGatewayExample56
{
    public static InduLink.Runtime.InduLinkTagGateway CreateInduLinkTagGateway(
        InduLink.Runtime.InduLinkDeviceHost host,
        InduLink.Runtime.InduLinkTagGatewayOptions options)
    {
        return new InduLink.Runtime.InduLinkTagGateway(host, options);
    }
}
```

</details>

### Dispose · 57

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L273)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagGatewayExample57
{
    public static void DisposeTarget(
        InduLink.Runtime.InduLinkTagGateway target)
    {
        target.Dispose();
    }
}
```

</details>

### GetTags · 58

查询点表中可用的标签定义。

`IReadOnlyList<TagGatewayTag> GetTags(string deviceName)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L73)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |

**返回**　返回 `System.Collections.Generic.IReadOnlyList<InduLink.Runtime.TagGatewayTag>`。

**直接调用**　`var result = target.GetTags(deviceName);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagGatewayExample58
{
    public static System.Collections.Generic.IReadOnlyList<InduLink.Runtime.TagGatewayTag> GetTags(
        InduLink.Runtime.InduLinkTagGateway target,
        string deviceName)
    {
        return target.GetTags(deviceName);
    }
}
```

</details>

### ReadAddressAsync · 59

按原始协议地址直接读取，核对类型与数据长度。

`Task<TagGatewayValue> ReadAddressAsync(TagGatewayRawReadItem item, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L247)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `item` | `InduLink.Runtime.TagGatewayRawReadItem` | 当前项目 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.Runtime.TagGatewayValue`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

声明或方法体中可见的异常包括 `UnauthorizedAccessException`。

**直接调用**　`var result = await target.ReadAddressAsync(item, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagGatewayExample59
{
    public static System.Threading.Tasks.Task<InduLink.Runtime.TagGatewayValue> ReadAddressAsync(
        InduLink.Runtime.InduLinkTagGateway target,
        InduLink.Runtime.TagGatewayRawReadItem item,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAddressAsync(item, cancellationToken);
    }
}
```

</details>

### ReadAsync · 60

按请求读取设备数据。

`Task<IReadOnlyList<TagGatewayValue>> ReadAsync(IReadOnlyCollection<TagGatewayReadItem> items, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L89)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `items` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Runtime.TagGatewayReadItem>` | 本次处理的项目列表 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Runtime.TagGatewayValue>`。

**注意**　核对地址、类型和长度。将用户取消、通信超时和数据无效分开处理。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = await target.ReadAsync(items, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagGatewayExample60
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Runtime.TagGatewayValue>> ReadAsync(
        InduLink.Runtime.InduLinkTagGateway target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Runtime.TagGatewayReadItem> items,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ReadAsync(items, cancellationToken);
    }
}
```

</details>

### WriteAsync · 61

按目标点的数据类型提交写入。

`Task<IReadOnlyList<TagGatewayWriteResult>> WriteAsync(IReadOnlyCollection<TagGatewayWriteItem> items, CancellationToken cancellationToken = default)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L163)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `items` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Runtime.TagGatewayWriteItem>` | 本次处理的项目列表 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.Runtime.TagGatewayWriteResult>`。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`、`UnauthorizedAccessException`。

**直接调用**　`var result = await target.WriteAsync(items, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InduLinkTagGatewayExample61
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.Runtime.TagGatewayWriteResult>> WriteAsync(
        InduLink.Runtime.InduLinkTagGateway target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Runtime.TagGatewayWriteItem> items,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.WriteAsync(items, cancellationToken);
    }
}
```

</details>

## ISecretStore

命名空间 `InduLink.Runtime.Security`。

### Get · 62

按名称读取受保护的值，结果不可写入日志。

`string Get(string name)` · [源码](../../InduLink.Runtime/Security/SecretStore.cs#L16)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `string`。

**注意**　保密值不要写入日志或源代码。

**直接调用**　`var result = target.Get(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ISecretStoreExample62
{
    public static string Get(
        InduLink.Runtime.Security.ISecretStore target,
        string name)
    {
        return target.Get(name);
    }
}
```

</details>

### Remove · 63

移除指定名称对应的记录。

`bool Remove(string name)` · [源码](../../InduLink.Runtime/Security/SecretStore.cs#L18)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `bool`。

**注意**　此调用改变外部状态。执行前确认目标、权限和恢复方案。

**直接调用**　`var result = target.Remove(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ISecretStoreExample63
{
    public static bool Remove(
        InduLink.Runtime.Security.ISecretStore target,
        string name)
    {
        return target.Remove(name);
    }
}
```

</details>

### Set · 64

按名称保存受保护的值。

`void Set(string name, string value)` · [源码](../../InduLink.Runtime/Security/SecretStore.cs#L15)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `string` | 与声明类型匹配的值 |

**返回**　同步执行，无返回值。

**注意**　保密值不要写入日志或源代码。

**直接调用**　`target.Set(name, value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ISecretStoreExample64
{
    public static void Set(
        InduLink.Runtime.Security.ISecretStore target,
        string name,
        string value)
    {
        target.Set(name, value);
    }
}
```

</details>

### TryGet · 65

按名称查找，成功时使用输出对象。

`bool TryGet(string name, out string value)` · [源码](../../InduLink.Runtime/Security/SecretStore.cs#L17)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `value` | `out string` | 输出参数，仅在方法返回 true 时使用 |

**返回**　成功返回 true。失败时不能把输出参数的默认值当成真实数据。

**注意**　保密值不要写入日志或源代码。

**直接调用**　`var result = target.TryGet(name, out value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ISecretStoreExample65
{
    public static bool TryGet(
        InduLink.Runtime.Security.ISecretStore target,
        string name,
        out string value)
    {
        return target.TryGet(name, out value);
    }
}
```

</details>

## SecretRedactor

命名空间 `InduLink.Runtime.Security`。

### IsSensitiveName · 66

判断字段名是否需要脱敏。

`static bool IsSensitiveName(string name)` · [源码](../../InduLink.Runtime/Security/SecretStore.cs#L216)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `bool`。

**注意**　保密值不要写入日志或源代码。

**直接调用**　`var result = SecretRedactor.IsSensitiveName(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SecretRedactorExample66
{
    public static bool IsSensitiveName(
        string name)
    {
        return InduLink.Runtime.Security.SecretRedactor.IsSensitiveName(name);
    }
}
```

</details>

### Redact · 67

替换文本中的敏感信息，日志仍应避免包含原始凭据。

`static string Redact(string text, IEnumerable<string> secrets)` · [源码](../../InduLink.Runtime/Security/SecretStore.cs#L222)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `text` | `string` | 输入文本 |
| `secrets` | `System.Collections.Generic.IEnumerable<string>` | 待保护或脱敏的值 |

**返回**　返回 `string`。

**注意**　保密值不要写入日志或源代码。

**直接调用**　`var result = SecretRedactor.Redact(text, secrets);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SecretRedactorExample67
{
    public static string Redact(
        string text,
        System.Collections.Generic.IEnumerable<string> secrets)
    {
        return InduLink.Runtime.Security.SecretRedactor.Redact(text, secrets);
    }
}
```

</details>

## TagGatewayDevice

命名空间 `InduLink.Runtime`。

### TagGatewayDevice 构造函数 · 68

创建 TagGatewayDevice 实例，按下表提供初始化数据。

`TagGatewayDevice(string name, ConnectionStatus status, DateTimeOffset? lastSuccessUtc, int consecutiveFailures, string lastError)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L428)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `status` | `InduLink.Abstractions.ConnectionStatus` | 连接或操作当前状态 |
| `lastSuccessUtc` | `System.DateTimeOffset?` | 最近成功的 UTC 时间 |
| `consecutiveFailures` | `int` | 连续失败次数 |
| `lastError` | `string` | 最近一次错误摘要 |

**返回**　返回新建的 `InduLink.Runtime.TagGatewayDevice` 实例。

**直接调用**　`var result = new TagGatewayDevice(name, status, lastSuccessUtc, consecutiveFailures, lastError);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagGatewayDeviceExample68
{
    public static InduLink.Runtime.TagGatewayDevice CreateTagGatewayDevice(
        string name,
        InduLink.Abstractions.ConnectionStatus status,
        System.DateTimeOffset? lastSuccessUtc,
        int consecutiveFailures,
        string lastError)
    {
        return new InduLink.Runtime.TagGatewayDevice(name, status, lastSuccessUtc, consecutiveFailures, lastError);
    }
}
```

</details>

## TagGatewayDeviceStateChangedEventArgs

命名空间 `InduLink.Runtime`。

### TagGatewayDeviceStateChangedEventArgs 构造函数 · 69

创建 TagGatewayDeviceStateChangedEventArgs 实例，按下表提供初始化数据。

`TagGatewayDeviceStateChangedEventArgs(TagGatewayDevice device)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L606)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `device` | `InduLink.Runtime.TagGatewayDevice` | 设备定义 |

**返回**　返回新建的 `InduLink.Runtime.TagGatewayDeviceStateChangedEventArgs` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new TagGatewayDeviceStateChangedEventArgs(device);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagGatewayDeviceStateChangedEventArgsExample69
{
    public static InduLink.Runtime.TagGatewayDeviceStateChangedEventArgs CreateTagGatewayDeviceStateChangedEventArgs(
        InduLink.Runtime.TagGatewayDevice device)
    {
        return new InduLink.Runtime.TagGatewayDeviceStateChangedEventArgs(device);
    }
}
```

</details>

## TagGatewayRawReadItem

命名空间 `InduLink.Runtime`。

### TagGatewayRawReadItem 构造函数 · 70

创建 TagGatewayRawReadItem 实例，按下表提供初始化数据。

`TagGatewayRawReadItem(string deviceName, string address, DataType dataType, ushort length = 1)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L490)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `dataType` | `InduLink.Abstractions.DataType` | 协议数据类型，核对位宽和符号 |
| `length` | `ushort` | 按协议和类型指定长度，注意字节与元素的区别 |

**返回**　返回新建的 `InduLink.Runtime.TagGatewayRawReadItem` 实例。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`。

**直接调用**　`var result = new TagGatewayRawReadItem(deviceName, address, dataType, length);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagGatewayRawReadItemExample70
{
    public static InduLink.Runtime.TagGatewayRawReadItem CreateTagGatewayRawReadItem(
        string deviceName,
        string address,
        InduLink.Abstractions.DataType dataType,
        ushort length)
    {
        return new InduLink.Runtime.TagGatewayRawReadItem(deviceName, address, dataType, length);
    }
}
```

</details>

## TagGatewayReadItem

命名空间 `InduLink.Runtime`。

### TagGatewayReadItem 构造函数 · 71

创建 TagGatewayReadItem 实例，按下表提供初始化数据。

`TagGatewayReadItem(string deviceName, string tagName)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L464)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |
| `tagName` | `string` | 点表名称，区别于物理地址 |

**返回**　返回新建的 `InduLink.Runtime.TagGatewayReadItem` 实例。

**直接调用**　`var result = new TagGatewayReadItem(deviceName, tagName);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagGatewayReadItemExample71
{
    public static InduLink.Runtime.TagGatewayReadItem CreateTagGatewayReadItem(
        string deviceName,
        string tagName)
    {
        return new InduLink.Runtime.TagGatewayReadItem(deviceName, tagName);
    }
}
```

</details>

## TagGatewayTag

命名空间 `InduLink.Runtime`。

### TagGatewayTag 构造函数 · 72

创建 TagGatewayTag 实例，按下表提供初始化数据。

`TagGatewayTag(string name, DataType dataType, ushort length, bool writable, string address)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L446)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |
| `dataType` | `InduLink.Abstractions.DataType` | 协议数据类型，核对位宽和符号 |
| `length` | `ushort` | 按协议和类型指定长度，注意字节与元素的区别 |
| `writable` | `bool` | 是否允许写入 |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回新建的 `InduLink.Runtime.TagGatewayTag` 实例。

**直接调用**　`var result = new TagGatewayTag(name, dataType, length, writable, address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagGatewayTagExample72
{
    public static InduLink.Runtime.TagGatewayTag CreateTagGatewayTag(
        string name,
        InduLink.Abstractions.DataType dataType,
        ushort length,
        bool writable,
        string address)
    {
        return new InduLink.Runtime.TagGatewayTag(name, dataType, length, writable, address);
    }
}
```

</details>

## TagGatewayValue

命名空间 `InduLink.Runtime`。

### TagGatewayValue 构造函数 · 73

创建 TagGatewayValue 实例，按下表提供初始化数据。

`TagGatewayValue(string deviceName, string tagName, DataType? dataType, object value, QualityStatus quality, DateTimeOffset timestamp, string errorMessage, string address)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L507)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |
| `tagName` | `string` | 点表名称，区别于物理地址 |
| `dataType` | `InduLink.Abstractions.DataType?` | 协议数据类型，核对位宽和符号 |
| `value` | `object` | 与声明类型匹配的值 |
| `quality` | `InduLink.Abstractions.QualityStatus` | 当前数据质量 |
| `timestamp` | `System.DateTimeOffset` | 采集或事件时间 |
| `errorMessage` | `string` | 失败原因，勿包含凭据 |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回新建的 `InduLink.Runtime.TagGatewayValue` 实例。

**直接调用**　`var result = new TagGatewayValue(deviceName, tagName, dataType, value, quality, timestamp, errorMessage, address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagGatewayValueExample73
{
    public static InduLink.Runtime.TagGatewayValue CreateTagGatewayValue(
        string deviceName,
        string tagName,
        InduLink.Abstractions.DataType? dataType,
        object value,
        InduLink.Abstractions.QualityStatus quality,
        System.DateTimeOffset timestamp,
        string errorMessage,
        string address)
    {
        return new InduLink.Runtime.TagGatewayValue(
            deviceName,
            tagName,
            dataType,
            value,
            quality,
            timestamp,
            errorMessage,
            address);
    }
}
```

</details>

### Failure · 74

封装失败结果并保留错误原因。

`static TagGatewayValue Failure(string deviceName, string tagName, DataType? dataType, string errorMessage)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L536)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |
| `tagName` | `string` | 点表名称，区别于物理地址 |
| `dataType` | `InduLink.Abstractions.DataType?` | 协议数据类型，核对位宽和符号 |
| `errorMessage` | `string` | 失败原因，勿包含凭据 |

**返回**　返回 `InduLink.Runtime.TagGatewayValue`。

**直接调用**　`var result = TagGatewayValue.Failure(deviceName, tagName, dataType, errorMessage);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagGatewayValueExample74
{
    public static InduLink.Runtime.TagGatewayValue Failure(
        string deviceName,
        string tagName,
        InduLink.Abstractions.DataType? dataType,
        string errorMessage)
    {
        return InduLink.Runtime.TagGatewayValue.Failure(deviceName, tagName, dataType, errorMessage);
    }
}
```

</details>

## TagGatewayValuesChangedEventArgs

命名空间 `InduLink.Runtime`。

### TagGatewayValuesChangedEventArgs 构造函数 · 75

创建 TagGatewayValuesChangedEventArgs 实例，按下表提供初始化数据。

`TagGatewayValuesChangedEventArgs(IReadOnlyList<TagGatewayValue> values, DateTimeOffset timestamp)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L594)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `values` | `System.Collections.Generic.IReadOnlyList<InduLink.Runtime.TagGatewayValue>` | 多个值或结果，核对顺序和类型 |
| `timestamp` | `System.DateTimeOffset` | 采集或事件时间 |

**返回**　返回新建的 `InduLink.Runtime.TagGatewayValuesChangedEventArgs` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new TagGatewayValuesChangedEventArgs(values, timestamp);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagGatewayValuesChangedEventArgsExample75
{
    public static InduLink.Runtime.TagGatewayValuesChangedEventArgs CreateTagGatewayValuesChangedEventArgs(
        System.Collections.Generic.IReadOnlyList<InduLink.Runtime.TagGatewayValue> values,
        System.DateTimeOffset timestamp)
    {
        return new InduLink.Runtime.TagGatewayValuesChangedEventArgs(values, timestamp);
    }
}
```

</details>

## TagGatewayWriteItem

命名空间 `InduLink.Runtime`。

### TagGatewayWriteItem 构造函数 · 76

创建 TagGatewayWriteItem 实例，按下表提供初始化数据。

`TagGatewayWriteItem(string deviceName, string tagName, object value)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L476)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |
| `tagName` | `string` | 点表名称，区别于物理地址 |
| `value` | `object` | 与声明类型匹配的值 |

**返回**　返回新建的 `InduLink.Runtime.TagGatewayWriteItem` 实例。

**直接调用**　`var result = new TagGatewayWriteItem(deviceName, tagName, value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagGatewayWriteItemExample76
{
    public static InduLink.Runtime.TagGatewayWriteItem CreateTagGatewayWriteItem(
        string deviceName,
        string tagName,
        object value)
    {
        return new InduLink.Runtime.TagGatewayWriteItem(deviceName, tagName, value);
    }
}
```

</details>

## TagGatewayWriteResult

命名空间 `InduLink.Runtime`。

### Failure · 77

封装失败结果并保留错误原因。

`static TagGatewayWriteResult Failure(string deviceName, string tagName, string errorMessage)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L574)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |
| `tagName` | `string` | 点表名称，区别于物理地址 |
| `errorMessage` | `string` | 失败原因，勿包含凭据 |

**返回**　返回 `InduLink.Runtime.TagGatewayWriteResult`。

**直接调用**　`var result = TagGatewayWriteResult.Failure(deviceName, tagName, errorMessage);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagGatewayWriteResultExample77
{
    public static InduLink.Runtime.TagGatewayWriteResult Failure(
        string deviceName,
        string tagName,
        string errorMessage)
    {
        return InduLink.Runtime.TagGatewayWriteResult.Failure(deviceName, tagName, errorMessage);
    }
}
```

</details>

### NotAttempted · 78

标记本项尚未执行，区别于发送后失败。

`static TagGatewayWriteResult NotAttempted(string deviceName, string tagName)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L585)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |
| `tagName` | `string` | 点表名称，区别于物理地址 |

**返回**　返回 `InduLink.Runtime.TagGatewayWriteResult`。

**直接调用**　`var result = TagGatewayWriteResult.NotAttempted(deviceName, tagName);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagGatewayWriteResultExample78
{
    public static InduLink.Runtime.TagGatewayWriteResult NotAttempted(
        string deviceName,
        string tagName)
    {
        return InduLink.Runtime.TagGatewayWriteResult.NotAttempted(deviceName, tagName);
    }
}
```

</details>

### Success · 79

封装成功结果。

`static TagGatewayWriteResult Success(string deviceName, string tagName)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L569)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |
| `tagName` | `string` | 点表名称，区别于物理地址 |

**返回**　返回 `InduLink.Runtime.TagGatewayWriteResult`。

**直接调用**　`var result = TagGatewayWriteResult.Success(deviceName, tagName);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagGatewayWriteResultExample79
{
    public static InduLink.Runtime.TagGatewayWriteResult Success(
        string deviceName,
        string tagName)
    {
        return InduLink.Runtime.TagGatewayWriteResult.Success(deviceName, tagName);
    }
}
```

</details>

### Uncertain · 80

标记写入结果不确定，需先核对设备。

`static TagGatewayWriteResult Uncertain(string deviceName, string tagName)` · [源码](../../InduLink.Runtime/InduLinkTagGateway.cs#L579)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceName` | `string` | 配置中的设备名称 |
| `tagName` | `string` | 点表名称，区别于物理地址 |

**返回**　返回 `InduLink.Runtime.TagGatewayWriteResult`。

**直接调用**　`var result = TagGatewayWriteResult.Uncertain(deviceName, tagName);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagGatewayWriteResultExample80
{
    public static InduLink.Runtime.TagGatewayWriteResult Uncertain(
        string deviceName,
        string tagName)
    {
        return InduLink.Runtime.TagGatewayWriteResult.Uncertain(deviceName, tagName);
    }
}
```

</details>

## TagTable

命名空间 `InduLink.Runtime`。

### TagTable 构造函数 · 81

使用给定点位集合创建点位表。

`TagTable(IReadOnlyList<InduLinkTag> tags, StringComparer addressComparer = null)` · [源码](../../InduLink.Runtime/TagTable.cs#L23)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `tags` | `System.Collections.Generic.IReadOnlyList<InduLink.Runtime.InduLinkTag>` | 点位集合，顺序与结果对应 |
| `addressComparer` | `System.StringComparer` | 按协议选择的地址比较规则 |

**返回**　返回新建的 `InduLink.Runtime.TagTable` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`。

**直接调用**　`var result = new TagTable(tags, addressComparer);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagTableExample81
{
    public static InduLink.Runtime.TagTable CreateTagTable(
        System.Collections.Generic.IReadOnlyList<InduLink.Runtime.InduLinkTag> tags,
        System.StringComparer addressComparer)
    {
        return new InduLink.Runtime.TagTable(tags, addressComparer);
    }
}
```

</details>

### FromJson · 82

从 JSON 文本解析点位表。

`static TagTable FromJson(string json, StringComparer addressComparer = null)` · [源码](../../InduLink.Runtime/TagTable.cs#L87)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `json` | `string` | JSON 文本，勿记录凭据 |
| `addressComparer` | `System.StringComparer` | 按协议选择的地址比较规则 |

**返回**　返回 `InduLink.Runtime.TagTable`。

声明或方法体中可见的异常包括 `ArgumentException`、`FormatException`。

**直接调用**　`var result = TagTable.FromJson(json, addressComparer);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagTableExample82
{
    public static InduLink.Runtime.TagTable FromJson(
        string json,
        System.StringComparer addressComparer)
    {
        return InduLink.Runtime.TagTable.FromJson(json, addressComparer);
    }
}
```

</details>

### Get · 83

按点位名称查找，名称匹配不区分大小写。

`InduLinkTag Get(string name)` · [源码](../../InduLink.Runtime/TagTable.cs#L204)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `name` | `string` | 当前集合内的名称 |

**返回**　返回 `InduLink.Runtime.InduLinkTag`。

声明或方法体中可见的异常包括 `ArgumentException`、`KeyNotFoundException`。

**直接调用**　`var result = target.Get(name);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagTableExample83
{
    public static InduLink.Runtime.InduLinkTag Get(
        InduLink.Runtime.TagTable target,
        string name)
    {
        return target.Get(name);
    }
}
```

</details>

### GetByAddress · 84

按设备地址查找，地址匹配使用构造时选择的协议比较规则。

`InduLinkTag GetByAddress(string address)` · [源码](../../InduLink.Runtime/TagTable.cs#L218)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回 `InduLink.Runtime.InduLinkTag`。

声明或方法体中可见的异常包括 `ArgumentException`、`KeyNotFoundException`。

**直接调用**　`var result = target.GetByAddress(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagTableExample84
{
    public static InduLink.Runtime.InduLinkTag GetByAddress(
        InduLink.Runtime.TagTable target,
        string address)
    {
        return target.GetByAddress(address);
    }
}
```

</details>

### Load · 85

根据文件扩展名自动加载 JSON 或 CSV 点位表。

`static TagTable Load(string filePath, StringComparer addressComparer = null)` · [源码](../../InduLink.Runtime/TagTable.cs#L54)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filePath` | `string` | 目标文件路径 |
| `addressComparer` | `System.StringComparer` | 按协议选择的地址比较规则 |

**返回**　返回 `InduLink.Runtime.TagTable`。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`var result = TagTable.Load(filePath, addressComparer);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagTableExample85
{
    public static InduLink.Runtime.TagTable Load(
        string filePath,
        System.StringComparer addressComparer)
    {
        return InduLink.Runtime.TagTable.Load(filePath, addressComparer);
    }
}
```

</details>

### LoadCsv · 86

从 UTF-8 CSV 文件加载点位表。

`static TagTable LoadCsv(string filePath, StringComparer addressComparer = null)` · [源码](../../InduLink.Runtime/TagTable.cs#L164)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filePath` | `string` | 目标文件路径 |
| `addressComparer` | `System.StringComparer` | 按协议选择的地址比较规则 |

**返回**　返回 `InduLink.Runtime.TagTable`。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`var result = TagTable.LoadCsv(filePath, addressComparer);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagTableExample86
{
    public static InduLink.Runtime.TagTable LoadCsv(
        string filePath,
        System.StringComparer addressComparer)
    {
        return InduLink.Runtime.TagTable.LoadCsv(filePath, addressComparer);
    }
}
```

</details>

### LoadJson · 87

从 JSON 文件加载点位表。

`static TagTable LoadJson(string filePath, StringComparer addressComparer = null)` · [源码](../../InduLink.Runtime/TagTable.cs#L68)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filePath` | `string` | 目标文件路径 |
| `addressComparer` | `System.StringComparer` | 按协议选择的地址比较规则 |

**返回**　返回 `InduLink.Runtime.TagTable`。

声明或方法体中可见的异常包括 `ArgumentException`、`FormatException`。

**直接调用**　`var result = TagTable.LoadJson(filePath, addressComparer);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagTableExample87
{
    public static InduLink.Runtime.TagTable LoadJson(
        string filePath,
        System.StringComparer addressComparer)
    {
        return InduLink.Runtime.TagTable.LoadJson(filePath, addressComparer);
    }
}
```

</details>

### ParseCsv · 88

从 CSV 文本解析点位表，支持带引号和逗号的字段。

`static TagTable ParseCsv(string csv, StringComparer addressComparer = null)` · [源码](../../InduLink.Runtime/TagTable.cs#L172)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `csv` | `string` | CSV 原文 |
| `addressComparer` | `System.StringComparer` | 按协议选择的地址比较规则 |

**返回**　返回 `InduLink.Runtime.TagTable`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `ArgumentException`、`InvalidOperationException`。

**直接调用**　`var result = TagTable.ParseCsv(csv, addressComparer);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagTableExample88
{
    public static InduLink.Runtime.TagTable ParseCsv(
        string csv,
        System.StringComparer addressComparer)
    {
        return InduLink.Runtime.TagTable.ParseCsv(csv, addressComparer);
    }
}
```

</details>

### SaveJson · 89

将点位表保存为 UTF-8 JSON 文件。

`void SaveJson(string filePath)` · [源码](../../InduLink.Runtime/TagTable.cs#L132)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filePath` | `string` | 目标文件路径 |

**返回**　同步执行，无返回值。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`target.SaveJson(filePath);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagTableExample89
{
    public static void SaveJson(
        InduLink.Runtime.TagTable target,
        string filePath)
    {
        target.SaveJson(filePath);
    }
}
```

</details>

### ToJson · 90

将点位表序列化为便于人工维护的 JSON 文本。

`string ToJson()` · [源码](../../InduLink.Runtime/TagTable.cs#L106)

无需传入参数。

**返回**　返回 `string`。

**直接调用**　`var result = target.ToJson();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TagTableExample90
{
    public static string ToJson(
        InduLink.Runtime.TagTable target)
    {
        return target.ToJson();
    }
}
```

</details>
