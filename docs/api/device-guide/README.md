# 持续通信与设备监控

从 [InduLink.Samples.sln](../../../samples/InduLink.Samples.sln) 选择启动项目。使用 Windows 和 .NET 8 SDK。每个章节都提供完整的控制台 Program.cs 和实际窗体源代码。默认地址供本机实验，接入现场前核对协议、点表、采样间隔、权限和网络边界。示例没有写 PLC 或控制设备动作。

| 顺序 | 中文手册 | 可直接打开的窗体逻辑 |
| --- | --- | --- |
| 01 | [WebSocket 双端持续收发](01.md) | [WebSocketServerWinForms](../../../samples/WebSocketServerWinForms/Protocol.cs) · [WebSocketClientWinForms](../../../samples/WebSocketClientWinForms/Protocol.cs) |
| 02 | [PLC 周期变量监控](02.md) | [PlcMonitorWinForms](../../../samples/PlcMonitorWinForms/Protocol.cs) |
| 03 | [布尔变化与边沿](03.md) | [PlcEdgeWinForms](../../../samples/PlcEdgeWinForms/Protocol.cs) |
| 04 | [ADS 和 OPC UA 原生订阅](04.md) | [AdsNativeWinForms](../../../samples/AdsNativeWinForms/Protocol.cs) · [OpcUaNativeWinForms](../../../samples/OpcUaNativeWinForms/Protocol.cs) |
| 05 | [通用串口消息收发](05.md) | [SerialMessageWinForms](../../../samples/SerialMessageWinForms/Protocol.cs) |
| 06 | [设备状态和通信诊断](06.md) | [DeviceDiagnosticsWinForms](../../../samples/DeviceDiagnosticsWinForms/Protocol.cs) |
| 07 | [两台 PLC 独立管理](07.md) | [MultiDeviceWinForms](../../../samples/MultiDeviceWinForms/Protocol.cs) |
| 08 | [MQTT 逐条接收和发布](08.md) | [MqttEventsWinForms](../../../samples/MqttEventsWinForms/Protocol.cs) |

## 打断点的顺序

1. 先看项目的 Protocol.cs。Configure 填充示例值并指定按钮功能，OpenAsync 注册回调并连接，ReleaseAsync 释放本次运行的资源。
2. 按 F12 查看 [MainForm.cs](../../../samples/SharedMonitorForms/MainForm.cs) 和 [设计器](../../../samples/SharedMonitorForms/MainForm.Designer.cs)。窗体持有设备字段，启动事件返回后对象继续工作。启动和操作期间禁用重复点击，关闭时取消当前操作并等待清理。15 秒是调用令牌的取消期限，底层不支持取消时仍要等待真实退出。
3. 把断点放在各自的消息或采样回调。回调运行于后台，不要直接操作控件，不要同步等待停止。CreateReporter 把预览切回 UI 线程，丢弃旧运行的回调。待显示队列和历史各限制 500 条，每条最多预览 512 个字符。高频时可能跳过界面预览，不可用日志行数充当生产计数。
4. 用停止按钮退出，修改参数后重新启动。操作超时或写入结果不确定时先核实对端，禁止自动补发生产命令。现场接入时请移除敏感内容预览。

## 如何使用发布包

解压单个 ZIP，打开根目录 csproj，或安装 .NET 8 Windows 桌面运行时后运行 bin/Release/net8.0-windows 下的程序。ZIP 内含共享窗体和 lib，无需从其他项目复制依赖。仓库源码使用项目引用，独立发布包使用 lib/InduLink.props。

[原有 API 索引](../README.md) · [回归测试源码](../../../InduLink.Tests/DeviceExperienceTests.cs) · [TCP 消息示例](../tcp-messages.md)
