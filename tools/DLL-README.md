# InduLink · .NET 8 · Windows x64

选择 modules 中需要的目录，连同依赖一起复制到应用项目的 lib 下。
在项目文件的 Project 节点内加入下列导入，并将应用目标设为 x64。

```xml
<Import Project="lib/S7/InduLink.props" />
```

例如只连接西门子选 S7，三菱选 Mc，倍福选 Ads，Modbus TCP 和 RTU 共用 Modbus。
同一个项目需要多个协议时可分别导入同一批次的目录，避免混用不同版本。
InduLink 是聚合入口，独立 Ads.Router、MySQL 等扩展按需另行引用。
每个目录都包含独立依赖。请保留本机 DLL、资源子目录与 props 的相对路径。
运行 WinForms 示例需要 .NET 8 Windows Desktop Runtime x64，编译需要对应 SDK。
