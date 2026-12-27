# 从源码生成各协议 DLL

打开 Total.sln，选择 Release 并执行“重新生成解决方案”，或在仓库根目录运行
`dotnet build Total.sln -c Release -t:Rebuild`。生成成功后打开与解决方案同级的 DLL 文件夹。
Debug 和 Release 共用目录，切换配置时请重新生成整个解决方案。单独生成只更新参与构建的模块。

| 用途 | 子目录 |
| --- | --- |
| 西门子、三菱、倍福、Modbus | S7、MC、ADS、Modbus |
| 通信与集成 | Socket、OPCUA、MQTT、Redis、FTP、MES、Web、Gateway |
| 数据库 | SqlServer、MySql |
| 基础模块 | Abstractions、Core、Transport、Runtime |
| 聚合 SDK 和独立 ADS 路由扩展 | All（InduLink 及其依赖）、ADS.Router（按需另加） |

将 DLL/S7 整个目录复制到 .NET 8 Windows x64 应用的 lib/S7。
在应用的 .csproj 中，将以下内容放在 Project 节点内、PropertyGroup 节点外。

```xml
<Import Project="lib/S7/InduLink.props" />
```

其他模块同样导入对应目录的 InduLink.props。请保留本机依赖（如 SQL Server 的 sni.dll）。
DLL 是本地生成目录，不随 Git 同步。.generated.txt 用于清理上次生成的过期依赖，应用运行时无需读取。
