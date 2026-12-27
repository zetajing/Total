# InduLink 十批开发手册

[八批通信示例与中文手册](device-guide/README.md) · [TCP Server 与 Client 持续收发、重连及双窗体联调](tcp-messages.md)

初次使用先打开[完整程序](practice.md)，选择一个任务，复制对应的 C# 代码块。已有项目直接按下表查方法。想定位故障时先看[按症状查错](troubleshooting.md)。

## 01 至 10 使用顺序

| 批次 | 先复制哪段 | 再查哪些方法 |
| --- | --- | --- |
| 01 通用读写 | [离线检查数据质量](practice.md#01-通用读写) · [真实读写入口](../sdk-recipes.md#单点和批量读取) | [连接与单点](core.md#indulinkclientquickextensions) · [命名读取](core.md#readgroup) · [取值](core.md#indulinktagreadresult) · [写入结果](core.md#writesequence) |
| 02 西门子 S7 | [地址和字符串](practice.md#02-西门子-s7) · [控制台](../protocol-console.md#siemens-s7) | [创建客户端、读写 DB](protocols-s7.md#siemenss7client) · [地址解析](protocols-s7.md#s7addressparser) |
| 03 Modbus | [校验 RTU 帧](practice.md#03-modbus-tcp-与-rtu) · [TCP](../protocol-console.md#modbus-tcp) · [RTU](../protocol-console.md#modbus-rtu) | [地址与设备映射](protocols-modbus.md#modbusdeviceprofiles) · [寄存器编解码](protocols-common.md#registervaluecodec) |
| 04 三菱 MC | [核对设备区进制](practice.md#04-三菱-mc) · [读写程序](../protocol-console.md#mitsubishi-mc-3e) | [解析](protocols-mc.md#mcaddressparser) · [连接与分组](protocols-mc.md#mitsubishimcclient) |
| 05 倍福 ADS | [状态与数组](practice.md#05-倍福-ads) · [完整控制台](../protocols.md#ads-控制台实战) | [符号、数组及通知](protocols-ads.md#adsclient) · [独立路由](protocols-ads-router.md) |
| 06 OPC UA、MQTT、Redis | [节点解析、订阅和键查询](practice.md#06-opc-uamqtt-和-redis) | [OPC UA](protocols-opcua.md) · [MQTT 客户端和 Broker](protocols-mqtt.md) · [Redis](protocols-redis.md) |
| 07 WinForms | [多设备 Designer 窗体](winforms.md) · [单台 S7](../polling.md) · [设备监控](practice.md#07-界面与宿主) | [设备宿主](runtime.md#indulinkdevicehost) · [实时缓存](runtime.md#indulinkhosteddevice) · [网关](gateway.md) |
| 08 MES 和数据库 | [断库恢复演示](practice.md#08-mes-与数据库) · [MES](../sdk-recipes.md#mes-请求) · [数据库](../sdk-recipes.md#历史数据) | [发送和接收](mes-http.md) · [SQL Server](storage.md) · [MySQL](storage-mysql.md) · [待发队列](storage.md#productionoutbox) |
| 09 网络服务 | [HTTPS、WebSocket 和 FTPS](practice.md#09-httpwebsocket-与-ftp) · [TCP 回环](../sdk-recipes.md#socket-收发) | [Web](web.md) · [文件传输](filetransfer-ftp.md) · [Socket](protocols-socket.md) · [分帧](transport.md) |
| 10 故障排查 | [连接诊断](practice.md#10-连接和故障定位) · [症状和处置](troubleshooting.md) | [异常和诊断](abstractions.md) · [模拟设备](simulation.md) · [诊断扩展](core.md#indulinkdiagnosticsextensions) |

## 如何复制方法

1. **新建程序**　按[实战页首](practice.md)的 PowerShell 命令创建 .NET 8 项目，选择该代码块声明的项目引用。Windows 窗体按[专用建项命令](winforms.md#创建和运行)创建。
2. **已有客户端**　例如西门子已连接的变量叫 plc，引入 `using InduLink.Runtime;` 后可直接在异步方法里写 `float temperature = await plc.ReadFloatAsync("DB1.DBD8", token);`。地址必须是已核对的 REAL 点，token 是上层传入的 CancellationToken。
3. **定位具体重载**　打开对应程序集，在页面中搜索方法名。先看参数类型再看返回值。类名下的命名空间可直接添加到 using。签名中的 this 表示扩展方法接收者，实例调用时不用再传一次。默认值来自声明，业务代码按需要覆盖。
4. **复制完整方法**　每个方法都有直接调用行和可展开的 C# 类。直接调用行使用表中同名变量，target 代表已有对象，泛型参数换成实际类型。如果缺少上下文就复制展开的类到新 .cs 文件，传入方法要求的实例、地址、令牌和配置。无需把所有示例类加入业务项目。
5. **判读结果**　Task 和 ValueTask 应等待完成。遇到 Try 方法先检查 bool，批量结果逐点判断 Quality，收到取消后停止发起新请求。写入超时按[写入故障](troubleshooting.md#写入失败和结果不确定)处理。

SDK 的协议客户端继承 [InduLinkClientBase](core.md#indulinkclientbase) 并复用 [InduLinkClientQuickExtensions](core.md#indulinkclientquickextensions)。例如在 S7 类下找不到 ReadFloatAsync 时，应查 Core。接口、实现和扩展方法分别按实际声明位置列出。

## 方法目录与核对范围

下面按当前 22 个 SDK 程序集列出 **741 个显式公开声明**，包含普通方法、接口方法、扩展方法、构造函数及重载。按声明计数，不重复展开每个派生类的继承成员。属性和事件在相关流程中讲解，不单列属性访问器、自动生成的默认构造函数、记录类型自动生成的比较和解构方法、内部实现、Demo 私有窗体事件或第三方库 API。

| 程序集 | 声明数 | 核心内容 |
| --- | ---: | --- |
| [InduLink.Core](core.md) | 182 | 快捷读写、Tag、结果、轮询、计划 |
| [InduLink.Abstractions](abstractions.md) | 82 | 客户端契约、请求、结果、质量、异常、日志 |
| [InduLink](indulink.md) | 10 | 默认注册、配置加载、客户端和宿主创建 |
| [InduLink.Protocols.S7](protocols-s7.md) | 16 | DB、地址、字符串和类布局 |
| [InduLink.Protocols.Modbus](protocols-modbus.md) | 39 | TCP、串口、设备映射和 CRC |
| [InduLink.Protocols.Common](protocols-common.md) | 12 | 字节、寄存器、文本编码 |
| [InduLink.Protocols.Mc](protocols-mc.md) | 8 | MC 设备区、索引及客户端 |
| [InduLink.Protocols.Ads](protocols-ads.md) | 20 | 符号、数组、通知、批量错误 |
| [InduLink.Protocols.Ads.Router](protocols-ads-router.md) | 9 | 路由配置、校验、启停 |
| [InduLink.Protocols.OpcUa](protocols-opcua.md) | 4 | NodeId 和原生订阅 |
| [InduLink.Protocols.Mqtt](protocols-mqtt.md) | 24 | 消息、会话、客户端和 Broker |
| [InduLink.Protocols.Redis](protocols-redis.md) | 8 | 连接复用、单键和多键 |
| [InduLink.Runtime](runtime.md) | 90 | 配置、宿主、点表、监控、数据流 |
| [InduLink.Gateway](gateway.md) | 15 | Web 网关、MQTT 桥接 |
| [InduLink.Mes.Http](mes-http.md) | 13 | JSON 请求、响应解析和接收 |
| [InduLink.Storage](storage.md) | 49 | 历史库、日志、CSV、待发记录 |
| [InduLink.Storage.MySql](storage-mysql.md) | 12 | MySQL 历史查询与维护 |
| [InduLink.Web](web.md) | 42 | HTTP 和 WebSocket 客户端、服务端 |
| [InduLink.FileTransfer.Ftp](filetransfer-ftp.md) | 24 | FTP、FTPS、文件传输 |
| [InduLink.Protocols.Socket](protocols-socket.md) | 29 | Socket 适配器和服务端 |
| [InduLink.Transport](transport.md) | 41 | TCP 传输、会话及消息分帧 |
| [InduLink.Simulation](simulation.md) | 12 | 仿真点位及模拟服务 |

## 验证和维护

仓库根目录运行 `powershell -NoProfile -File ./tools/Test-DocExamples.ps1`。脚本提取完整示例和可展开的调用代码块，分别使用各自的项目引用编译。标为“直接调用”的语句会复用示例参数和对应命名空间单独编译。脚本不会运行设备程序。单台窗体使用设计器字段声明，多设备窗体使用完整 Designer 文件。其他行内片段、外部连接参数和协议响应需另行核实。

本次对照源文件和程序集中的公开声明。以后新增 API 时需要同步更新对应页面和上表，再运行检查。脚本能够发现文档代码的编译错误和示例数量变化，不会自动替新接口编写说明，也不能通过编译判断设备是否接受写入。
