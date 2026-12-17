# InduLink.FileTransfer.Ftp 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../api/practice.md#09-httpwebsocket-与-ftp) · [异常处理](troubleshooting.md)

引用 `InduLink.FileTransfer.Ftp`。下面按声明类型列出 24 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [FtpFileClient](#ftpfileclient) · 13 项
- [IFtpFileClient](#iftpfileclient) · 11 项

## FtpFileClient

命名空间 `InduLink.FileTransfer.Ftp`。

### FtpFileClient 构造函数 · 1

用给定参数构造 FtpFileClient，调用方负责管理实例的生命周期。

`FtpFileClient(FtpClientOptions options, IInduLinkLogger logger = null)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.cs#L33)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.FileTransfer.Ftp.FtpClientOptions` | 填写 Host、Port、Username 和 Password，显式 FTPS 用 SecurityMode = FtpSecurityMode.ExplicitTls |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回新建的 `InduLink.FileTransfer.Ftp.FtpFileClient` 实例。

**直接调用**　`var result = new FtpFileClient(options, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FtpFileClientExample1
{
    public static InduLink.FileTransfer.Ftp.FtpFileClient CreateFtpFileClient(
        InduLink.FileTransfer.Ftp.FtpClientOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return new InduLink.FileTransfer.Ftp.FtpFileClient(options, logger);
    }
}
```

</details>

### CheckHealthAsync · 2

检查 FTP 连接可用性。

`Task<FtpClientHealth> CheckHealthAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.cs#L168)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.FileTransfer.Ftp.FtpClientHealth`。

声明或方法体中可见的异常包括 `IOException`。

**直接调用**　`var result = await target.CheckHealthAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FtpFileClientExample2
{
    public static System.Threading.Tasks.Task<InduLink.FileTransfer.Ftp.FtpClientHealth> CheckHealthAsync(
        InduLink.FileTransfer.Ftp.FtpFileClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.CheckHealthAsync(cancellationToken);
    }
}
```

</details>

### ConnectAsync · 3

按 SecurityMode 与目标主机建立 FTP 控制连接并完成认证。

`Task ConnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.cs#L87)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

声明或方法体中可见的异常包括 `IOException`。

**直接调用**　`await target.ConnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FtpFileClientExample3
{
    public static System.Threading.Tasks.Task ConnectAsync(
        InduLink.FileTransfer.Ftp.FtpFileClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ConnectAsync(cancellationToken);
    }
}
```

</details>

### CreateDirectoryAsync · 4

在允许的远端目录内创建目录。

`Task CreateDirectoryAsync(string remotePath, bool createParents, CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.cs#L286)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `remotePath` | `string` | 相对于允许根目录的远端路径 |
| `createParents` | `bool` | 是否创建缺失的父目录 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

声明或方法体中可见的异常包括 `IOException`。

**直接调用**　`await target.CreateDirectoryAsync(remotePath, createParents, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FtpFileClientExample4
{
    public static System.Threading.Tasks.Task CreateDirectoryAsync(
        InduLink.FileTransfer.Ftp.FtpFileClient target,
        string remotePath,
        bool createParents,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.CreateDirectoryAsync(remotePath, createParents, cancellationToken);
    }
}
```

</details>

### DeleteFileAsync · 5

删除指定远端文件。只在确认目标后执行。

`Task DeleteFileAsync(string remotePath, CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.cs#L301)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `remotePath` | `string` | 相对于允许根目录的远端路径 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　此调用改变外部状态。执行前确认目标、权限和恢复方案。

**直接调用**　`await target.DeleteFileAsync(remotePath, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FtpFileClientExample5
{
    public static System.Threading.Tasks.Task DeleteFileAsync(
        InduLink.FileTransfer.Ftp.FtpFileClient target,
        string remotePath,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DeleteFileAsync(remotePath, cancellationToken);
    }
}
```

</details>

### DisconnectAsync · 6

主动断开连接，停止使用原会话的数据。

`Task DisconnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.cs#L135)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisconnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FtpFileClientExample6
{
    public static System.Threading.Tasks.Task DisconnectAsync(
        InduLink.FileTransfer.Ftp.FtpFileClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DisconnectAsync(cancellationToken);
    }
}
```

</details>

### Dispose · 7

释放此实例持有的资源，释放后不再调用其他方法。

`void Dispose()` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.cs#L554)

无需传入参数。

**返回**　同步执行，无返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`target.Dispose();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FtpFileClientExample7
{
    public static void DisposeTarget(
        InduLink.FileTransfer.Ftp.FtpFileClient target)
    {
        target.Dispose();
    }
}
```

</details>

### DownloadFileAsync · 8

下载到本地目标，核对 WasVerified 后再交付。

`Task<FtpTransferResult> DownloadFileAsync(string remotePath, string localFilePath, FtpDownloadOptions options, IProgress<FtpTransferProgress> progress, CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.Transfers.cs#L100)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `remotePath` | `string` | 相对于允许根目录的远端路径 |
| `localFilePath` | `string` | 本地文件完整路径 |
| `options` | `InduLink.FileTransfer.Ftp.FtpDownloadOptions` | 本次操作的配置，见参数类型定义 |
| `progress` | `System.IProgress<InduLink.FileTransfer.Ftp.FtpTransferProgress>` | 传输进度接收器 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.FileTransfer.Ftp.FtpTransferResult`。核对 WasVerified，区分完成与校验通过。

**注意**　先传远端路径再传本地路径。Resume 开启时会直接续写已有文件，先检查是否属于同一任务。

声明或方法体中可见的异常包括 `ArgumentException`、`IOException`、`DirectoryNotFoundException`。

**直接调用**　`var result = await target.DownloadFileAsync(remotePath, localFilePath, options, progress, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FtpFileClientExample8
{
    public static System.Threading.Tasks.Task<InduLink.FileTransfer.Ftp.FtpTransferResult> DownloadFileAsync(
        InduLink.FileTransfer.Ftp.FtpFileClient target,
        string remotePath,
        string localFilePath,
        InduLink.FileTransfer.Ftp.FtpDownloadOptions options,
        System.IProgress<InduLink.FileTransfer.Ftp.FtpTransferProgress> progress,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DownloadFileAsync(remotePath, localFilePath, options, progress, cancellationToken);
    }
}
```

</details>

### GetHealth · 9

取得连接状态与最近操作信息，不产生新的设备采样。

`FtpClientHealth GetHealth()` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.cs#L208)

无需传入参数。

**返回**　返回 `InduLink.FileTransfer.Ftp.FtpClientHealth`。

**直接调用**　`var result = target.GetHealth();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FtpFileClientExample9
{
    public static InduLink.FileTransfer.Ftp.FtpClientHealth GetHealth(
        InduLink.FileTransfer.Ftp.FtpFileClient target)
    {
        return target.GetHealth();
    }
}
```

</details>

### ListDirectoryAsync · 10

列出远端目录项，核对文件名及类型。

`Task<IReadOnlyList<FtpDirectoryItem>> ListDirectoryAsync(string remotePath, CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.cs#L250)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `remotePath` | `string` | 相对于允许根目录的远端路径 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.FileTransfer.Ftp.FtpDirectoryItem>`。

**直接调用**　`var result = await target.ListDirectoryAsync(remotePath, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FtpFileClientExample10
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.FileTransfer.Ftp.FtpDirectoryItem>> ListDirectoryAsync(
        InduLink.FileTransfer.Ftp.FtpFileClient target,
        string remotePath,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ListDirectoryAsync(remotePath, cancellationToken);
    }
}
```

</details>

### ProbeCapabilitiesAsync · 11

查询服务器支持的传输能力，按结果选择校验策略。

`Task<FtpServerCapabilities> ProbeCapabilitiesAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.cs#L223)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.FileTransfer.Ftp.FtpServerCapabilities`。

**直接调用**　`var result = await target.ProbeCapabilitiesAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FtpFileClientExample11
{
    public static System.Threading.Tasks.Task<InduLink.FileTransfer.Ftp.FtpServerCapabilities> ProbeCapabilitiesAsync(
        InduLink.FileTransfer.Ftp.FtpFileClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ProbeCapabilitiesAsync(cancellationToken);
    }
}
```

</details>

### RenameAsync · 12

将远端路径改名，先核对覆盖选项。

`Task RenameAsync(string sourceRemotePath, string destinationRemotePath, bool overwrite, CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.cs#L310)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `sourceRemotePath` | `string` | 原远端路径 |
| `destinationRemotePath` | `string` | 新远端路径 |
| `overwrite` | `bool` | 是否允许覆盖同名文件 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　此调用改变外部状态。执行前确认目标、权限和恢复方案。

声明或方法体中可见的异常包括 `IOException`。

**直接调用**　`await target.RenameAsync(sourceRemotePath, destinationRemotePath, overwrite, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FtpFileClientExample12
{
    public static System.Threading.Tasks.Task RenameAsync(
        InduLink.FileTransfer.Ftp.FtpFileClient target,
        string sourceRemotePath,
        string destinationRemotePath,
        bool overwrite,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.RenameAsync(sourceRemotePath, destinationRemotePath, overwrite, cancellationToken);
    }
}
```

</details>

### UploadFileAsync · 13

上传本地文件并返回传输结果。

`Task<FtpTransferResult> UploadFileAsync(string localFilePath, string remotePath, FtpUploadOptions options, IProgress<FtpTransferProgress> progress, CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/FtpFileClient.Transfers.cs#L13)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `localFilePath` | `string` | 本地文件完整路径 |
| `remotePath` | `string` | 相对于允许根目录的远端路径 |
| `options` | `InduLink.FileTransfer.Ftp.FtpUploadOptions` | 本次操作的配置，见参数类型定义 |
| `progress` | `System.IProgress<InduLink.FileTransfer.Ftp.FtpTransferProgress>` | 传输进度接收器 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.FileTransfer.Ftp.FtpTransferResult`。核对 WasVerified，区分完成与校验通过。

**注意**　先传本地路径再传远端路径。Overwrite 默认开启。按需要显式关闭覆盖，核对临时名和最终路径。

声明或方法体中可见的异常包括 `ArgumentException`、`FileNotFoundException`、`IOException`。

**直接调用**　`var result = await target.UploadFileAsync(localFilePath, remotePath, options, progress, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class FtpFileClientExample13
{
    public static System.Threading.Tasks.Task<InduLink.FileTransfer.Ftp.FtpTransferResult> UploadFileAsync(
        InduLink.FileTransfer.Ftp.FtpFileClient target,
        string localFilePath,
        string remotePath,
        InduLink.FileTransfer.Ftp.FtpUploadOptions options,
        System.IProgress<InduLink.FileTransfer.Ftp.FtpTransferProgress> progress,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.UploadFileAsync(localFilePath, remotePath, options, progress, cancellationToken);
    }
}
```

</details>

## IFtpFileClient

命名空间 `InduLink.FileTransfer.Ftp`。

### CheckHealthAsync · 14

检查 FTP 连接可用性。

`Task<FtpClientHealth> CheckHealthAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/IFtpFileClient.cs#L31)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.FileTransfer.Ftp.FtpClientHealth`。

**直接调用**　`var result = await target.CheckHealthAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IFtpFileClientExample14
{
    public static System.Threading.Tasks.Task<InduLink.FileTransfer.Ftp.FtpClientHealth> CheckHealthAsync(
        InduLink.FileTransfer.Ftp.IFtpFileClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.CheckHealthAsync(cancellationToken);
    }
}
```

</details>

### ConnectAsync · 15

建立连接。等待成功后再发起读写。

`Task ConnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/IFtpFileClient.cs#L25)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.ConnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IFtpFileClientExample15
{
    public static System.Threading.Tasks.Task ConnectAsync(
        InduLink.FileTransfer.Ftp.IFtpFileClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ConnectAsync(cancellationToken);
    }
}
```

</details>

### CreateDirectoryAsync · 16

在允许的远端目录内创建目录。

`Task CreateDirectoryAsync(string remotePath, bool createParents, CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/IFtpFileClient.cs#L45)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `remotePath` | `string` | 相对于允许根目录的远端路径 |
| `createParents` | `bool` | 是否创建缺失的父目录 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**直接调用**　`await target.CreateDirectoryAsync(remotePath, createParents, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IFtpFileClientExample16
{
    public static System.Threading.Tasks.Task CreateDirectoryAsync(
        InduLink.FileTransfer.Ftp.IFtpFileClient target,
        string remotePath,
        bool createParents,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.CreateDirectoryAsync(remotePath, createParents, cancellationToken);
    }
}
```

</details>

### DeleteFileAsync · 17

删除指定远端文件。只在确认目标后执行。

`Task DeleteFileAsync(string remotePath, CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/IFtpFileClient.cs#L69)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `remotePath` | `string` | 相对于允许根目录的远端路径 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　此调用改变外部状态。执行前确认目标、权限和恢复方案。

**直接调用**　`await target.DeleteFileAsync(remotePath, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IFtpFileClientExample17
{
    public static System.Threading.Tasks.Task DeleteFileAsync(
        InduLink.FileTransfer.Ftp.IFtpFileClient target,
        string remotePath,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DeleteFileAsync(remotePath, cancellationToken);
    }
}
```

</details>

### DisconnectAsync · 18

主动断开连接，停止使用原会话的数据。

`Task DisconnectAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/IFtpFileClient.cs#L28)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisconnectAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IFtpFileClientExample18
{
    public static System.Threading.Tasks.Task DisconnectAsync(
        InduLink.FileTransfer.Ftp.IFtpFileClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DisconnectAsync(cancellationToken);
    }
}
```

</details>

### DownloadFileAsync · 19

下载到本地目标，核对 WasVerified 后再交付。

`Task<FtpTransferResult> DownloadFileAsync(string remotePath, string localFilePath, FtpDownloadOptions options, IProgress<FtpTransferProgress> progress, CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/IFtpFileClient.cs#L61)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `remotePath` | `string` | 相对于允许根目录的远端路径 |
| `localFilePath` | `string` | 本地文件完整路径 |
| `options` | `InduLink.FileTransfer.Ftp.FtpDownloadOptions` | 本次操作的配置，见参数类型定义 |
| `progress` | `System.IProgress<InduLink.FileTransfer.Ftp.FtpTransferProgress>` | 传输进度接收器 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.FileTransfer.Ftp.FtpTransferResult`。核对 WasVerified，区分完成与校验通过。

**注意**　先传远端路径再传本地路径。Resume 开启时会直接续写已有文件，先检查是否属于同一任务。

**直接调用**　`var result = await target.DownloadFileAsync(remotePath, localFilePath, options, progress, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IFtpFileClientExample19
{
    public static System.Threading.Tasks.Task<InduLink.FileTransfer.Ftp.FtpTransferResult> DownloadFileAsync(
        InduLink.FileTransfer.Ftp.IFtpFileClient target,
        string remotePath,
        string localFilePath,
        InduLink.FileTransfer.Ftp.FtpDownloadOptions options,
        System.IProgress<InduLink.FileTransfer.Ftp.FtpTransferProgress> progress,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.DownloadFileAsync(remotePath, localFilePath, options, progress, cancellationToken);
    }
}
```

</details>

### GetHealth · 20

取得连接状态与最近操作信息，不产生新的设备采样。

`FtpClientHealth GetHealth()` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/IFtpFileClient.cs#L34)

无需传入参数。

**返回**　返回 `InduLink.FileTransfer.Ftp.FtpClientHealth`。

**直接调用**　`var result = target.GetHealth();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IFtpFileClientExample20
{
    public static InduLink.FileTransfer.Ftp.FtpClientHealth GetHealth(
        InduLink.FileTransfer.Ftp.IFtpFileClient target)
    {
        return target.GetHealth();
    }
}
```

</details>

### ListDirectoryAsync · 21

列出远端目录项，核对文件名及类型。

`Task<IReadOnlyList<FtpDirectoryItem>> ListDirectoryAsync(string remotePath, CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/IFtpFileClient.cs#L40)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `remotePath` | `string` | 相对于允许根目录的远端路径 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `System.Collections.Generic.IReadOnlyList<InduLink.FileTransfer.Ftp.FtpDirectoryItem>`。

**直接调用**　`var result = await target.ListDirectoryAsync(remotePath, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IFtpFileClientExample21
{
    public static System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<InduLink.FileTransfer.Ftp.FtpDirectoryItem>> ListDirectoryAsync(
        InduLink.FileTransfer.Ftp.IFtpFileClient target,
        string remotePath,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ListDirectoryAsync(remotePath, cancellationToken);
    }
}
```

</details>

### ProbeCapabilitiesAsync · 22

查询服务器支持的传输能力，按结果选择校验策略。

`Task<FtpServerCapabilities> ProbeCapabilitiesAsync(CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/IFtpFileClient.cs#L37)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.FileTransfer.Ftp.FtpServerCapabilities`。

**直接调用**　`var result = await target.ProbeCapabilitiesAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IFtpFileClientExample22
{
    public static System.Threading.Tasks.Task<InduLink.FileTransfer.Ftp.FtpServerCapabilities> ProbeCapabilitiesAsync(
        InduLink.FileTransfer.Ftp.IFtpFileClient target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.ProbeCapabilitiesAsync(cancellationToken);
    }
}
```

</details>

### RenameAsync · 23

将远端路径改名，先核对覆盖选项。

`Task RenameAsync(string sourceRemotePath, string destinationRemotePath, bool overwrite, CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/IFtpFileClient.cs#L72)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `sourceRemotePath` | `string` | 原远端路径 |
| `destinationRemotePath` | `string` | 新远端路径 |
| `overwrite` | `bool` | 是否允许覆盖同名文件 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　此调用改变外部状态。执行前确认目标、权限和恢复方案。

**直接调用**　`await target.RenameAsync(sourceRemotePath, destinationRemotePath, overwrite, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IFtpFileClientExample23
{
    public static System.Threading.Tasks.Task RenameAsync(
        InduLink.FileTransfer.Ftp.IFtpFileClient target,
        string sourceRemotePath,
        string destinationRemotePath,
        bool overwrite,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.RenameAsync(sourceRemotePath, destinationRemotePath, overwrite, cancellationToken);
    }
}
```

</details>

### UploadFileAsync · 24

上传本地文件并返回传输结果。

`Task<FtpTransferResult> UploadFileAsync(string localFilePath, string remotePath, FtpUploadOptions options, IProgress<FtpTransferProgress> progress, CancellationToken cancellationToken)` · [源码](../../InduLink.FileTransfer.Ftp/Ftp/IFtpFileClient.cs#L53)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `localFilePath` | `string` | 本地文件完整路径 |
| `remotePath` | `string` | 相对于允许根目录的远端路径 |
| `options` | `InduLink.FileTransfer.Ftp.FtpUploadOptions` | 本次操作的配置，见参数类型定义 |
| `progress` | `System.IProgress<InduLink.FileTransfer.Ftp.FtpTransferProgress>` | 传输进度接收器 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `InduLink.FileTransfer.Ftp.FtpTransferResult`。核对 WasVerified，区分完成与校验通过。

**注意**　先传本地路径再传远端路径。Overwrite 默认开启。按需要显式关闭覆盖，核对临时名和最终路径。

**直接调用**　`var result = await target.UploadFileAsync(localFilePath, remotePath, options, progress, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IFtpFileClientExample24
{
    public static System.Threading.Tasks.Task<InduLink.FileTransfer.Ftp.FtpTransferResult> UploadFileAsync(
        InduLink.FileTransfer.Ftp.IFtpFileClient target,
        string localFilePath,
        string remotePath,
        InduLink.FileTransfer.Ftp.FtpUploadOptions options,
        System.IProgress<InduLink.FileTransfer.Ftp.FtpTransferProgress> progress,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.UploadFileAsync(localFilePath, remotePath, options, progress, cancellationToken);
    }
}
```

</details>
