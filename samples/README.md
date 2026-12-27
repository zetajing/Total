# InduLink · 单协议 WinForms 示例

[八批通信示例与中文手册](../docs/api/device-guide/README.md) · [TCP Server 与 Client 持续收发、重连及双窗体联调](../docs/api/tcp-messages.md)

Windows x64，.NET 8 Windows Desktop Runtime。解压选中的示例 ZIP，打开对应 csproj，
或运行 bin/Release/net8.0-windows 下的 EXE。先在隔离的测试环境确认端口、地址和数据类型。

| 项目 | 示例功能 |
| --- | --- |
| WebSocketServerWinForms / WebSocketClientWinForms | WebSocket 双端持续收发 |
| PlcMonitorWinForms | PLC 周期变量监控 |
| PlcEdgeWinForms | 布尔变化与边沿 |
| AdsNativeWinForms / OpcUaNativeWinForms | ADS 和 OPC UA 原生订阅 |
| SerialMessageWinForms | 通用串口消息收发 |
| DeviceDiagnosticsWinForms | 设备状态和通信诊断 |
| MultiDeviceWinForms | 两台 PLC 独立管理 |
| MqttEventsWinForms | MQTT 逐条接收和发布 |
| S7WinForms | S7-1200 / 1500，REAL，机架 0 槽 1，可选重连 |
| ModbusTcpWinForms | 通用零基地址 HR0，站号 1，端口 502 |
| ModbusRtuWinForms | HR0，站号可选，9600、8 位、偶校验、1 停止位 |
| McWinForms | 三菱 MC 3E，D100，Int16 |
| AdsWinForms | TwinCAT ADS，填写 AMS Net ID、端口及 DINT 符号，先配置路由 |
| OpcUaWinForms | 完整 opc.tcp 地址与 Float NodeId，需要可信证书 |
| MqttWinForms | 读取最新文本缓存，须有发布端。1883 明文匿名测试 |
| RedisWinForms | 读取文本键，数据库 0，6379 明文匿名测试 |
| TcpServerWinForms | 持续监听、多客户端列表、定向回复和广播 |
| TcpClientWinForms | 持续接收、文本与 HEX 收发、可选重连 |
| SocketWinForms | TCP 服务器主动发送定长帧，显示十六进制 |
| FtpWinForms | 显式 FTPS 列目录，环境变量 FTP_USERNAME、FTP_PASSWORD |
| HttpWinForms | HTTP(S) GET 单次查询 |
| WebSocketWinForms | ws 或 wss 等待服务端首条推送 |
| MesWinForms | 仅向本机测试端口的相对路径 POST 空 JSON，需自备测试服务 |

OpcUaWinForms 可通过 OPCUA_USERNAME 和 OPCUA_PASSWORD 提供凭据。OpcUaNativeWinForms 默认匿名访问安全终结点。请勿将生产凭据写入示例。
MQTT 和 Redis 示例仅适用于隔离测试网。设备示例不执行 PLC 写入。
原有单点轮询示例在读取完成后等待一秒。新变量监控示例默认请求 200 ms 周期，具体以驱动及服务端为准。
S7 和 TCP 客户端的重连开关由窗体提供。WebSocketClientWinForms、MqttEventsWinForms 和 SerialMessageWinForms 默认启用意外中断后的重连或重开。
MqttWinForms 读取最新缓存，不能用读取成功时间判定传感器数据新鲜度。需要每条消息时使用 MqttEventsWinForms。

## 阅读顺序

S7WinForms 直接看 MainForm.cs。新增的十个示例从 Protocol.cs 的 Configure 和 OpenAsync 开始，原有单点示例先看 ConfigureProtocol 和 RunProtocolAsync，
再看 MainForm.cs 中负责停止和关闭窗口的事件。源码仓库中两个 TCP 消息示例共用 SharedTcpWinForms，新增加的十个示例共用 SharedMonitorForms，其他示例共用 SharedWinForms 下的窗体文件，
独立 ZIP 已把这些文件和 lib 依赖放在各自项目中。
