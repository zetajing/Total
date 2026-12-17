# 从现场症状定位故障

[方法索引](README.md) · [连接诊断完整程序](practice.md#10-连接和故障定位) · [设备监控程序](practice.md#07-界面与宿主)

先记录时间、设备名、协议、操作、地址或业务编号、类型、长度、超时配置和异常类型。一次只改变一个测试条件。不要记录密码、令牌、完整敏感报文。本文的处理依据是当前 SDK 的返回值和异常类型。设备厂商的具体错误码以对应设备手册为准。

## 先判断错误发生在哪一层

| 现象 | 第一处断点 | 需要判断的内容 |
| --- | --- | --- |
| 配置无法加载 | [LoadConfiguration / ParseConfiguration](indulink.md#indulinksdk) | JSON 格式、协议键、设备名是否重复、点表相对路径 |
| 根本连接不上 | [TestAsync](core.md#indulinkdiagnosticsextensions) 返回后 | IsSuccess、Exception、ElapsedMilliseconds，区分取消和连接错误 |
| 已连接，读数始终为空 | [ReadAsync](core.md#indulinkclientbase) 返回后 | DataValue 的 Address、DataType、Quality、Timestamp、ErrorMessage |
| 单点正常，批量异常 | [分组计划](core.md#batchplandiagnostics) 和结果遍历 | 单批上限、区域跨度、地址空洞、单个坏点、总预算 |
| 设备在线，界面偶尔停顿 | [GetMonitoringSnapshot](runtime.md#indulinkhosteddevice) | ReceivedBatches 是否继续增长，LastReceivedUtc、ActiveStreams 与 DroppedBatches |
| 值突然回到 0 或 false | [TryGet 系列](core.md#indulinktagreadresult) 返回后 | 是否忽略 bool 返回值，是否混淆无效值和真实零 |
| 重新连接后短暂显示旧数据 | 重新订阅和第一轮有效回调 | 旧会话是否已停，页面是否仍持有旧快照，是否检查当前连接的质量 |
| 停止很慢 | [StopAsync](runtime.md#indulinkdevicehost) 及清理调用 | 是否仍在连接、读写、处理回调或等待底层驱动退出 |

**一次有效的排查记录**　例如目标周期 200 ms，某次读取耗时 250 ms，操作超时为 3000 ms。当前只说明超过目标节拍。继续看结果质量、排队计数和实际异常，不能仅据此认定设备掉线。

## 排队超时和通信超时

- WaitingOperations 持续增大时，先查同设备是否同时运行多个轮询、事件回调是否阻塞、业务是否重复发起刷新。
- QueueTimeoutCount 增加时，结合 InduLinkQueueTimeoutException 判断请求是否在派发前耗尽等待预算。它继承 InduLinkTimeoutException，捕获时应将子类型放在前面。
- ResponseTimeoutCount、FrameErrorCount 和 SerialPortOpenFailureCount 是不同维度，具体客户端可能只实现其中部分。零计数不代表物理通信一定正常。
- 使用相同客户端两次取得 [GetDiagnosticSnapshot](abstractions.md#indulinkdiagnosticssnapshotextensions)，比较增量。更换客户端后重新建立统计基准。未实现诊断接口的客户端可能返回空快照。
- 取消等待并不保证底层工作已退出。不要提前释放外部缓冲区，也不要立即绕过同设备队列再发一次命令。

## 写入失败和结果不确定

| 观察结果 | 判断 | 处理 |
| --- | --- | --- |
| 地址解析或数据转换失败 | 请求格式、长度或类型不符合 SDK 规则 | 先修正点表，用只读操作核对类型和范围 |
| 明确排队超时 | 本项尚未派发 | 检查积压原因。需要动作时仍需重新确认当前业务条件 |
| InduLinkWriteUncertainException | 缺少设备执行确认 | 停止自动补发，查设备应答、序号或历史记录 |
| 写入调用完成，回读不一致 | 有可能被 PLC 程序覆盖或其他来源修改 | 核对当次请求、设定值、实际反馈和授权写入方 |
| 批量中途失败 | 已执行和未执行项目可能同时存在 | 分项核对。使用 [WriteWithResultsAsync](core.md#writesequence) 时保留每项 Status 和 Error |

如果生产完成信号是短脉冲，显示缓存会覆盖中间状态。由 PLC 锁存或提供事件号，在上位机持久化后按双方协议确认。切勿用 UI 定时器的刷新次数统计产量。

## 各协议优先检查项

| 协议或服务 | 典型现象 | 先做的检查 |
| --- | --- | --- |
| [S7](protocols-s7.md) | 连接正常，但 DB 读取失败 | 核对 CPU、机架槽位、绝对偏移是否可访问、DB 实际布局。STRING 从头部开始，容量不加 2 |
| [Modbus TCP](protocols-modbus.md) | 数据总偏一个寄存器 | 选对 profile，再核对手册地址是否从 1 开始。不要同时在点表和业务代码减 1 |
| [Modbus RTU](protocols-modbus.md#modbusrtuframecodec) | 无回复或 CRC 错误 | 核对串口占用、波特率、校验、停止位、站号和帧长度。先用离线字节数组复核 CRC |
| [MC](protocols-mc.md) | D 区正常，X/Y 区结果错位 | 用 ParseTyped 检查 DeviceType、Index 和 IsBitDevice，确认编号进制 |
| [ADS](protocols-ads.md) | 找不到符号或数组长度异常 | 区分 AMS Net ID 和 IP，检查路由、运行时端口、符号导出、数组元素类型和上下界 |
| [OPC UA](protocols-opcua.md) | 能连接但读到坏质量 | 核对目标端点、证书、身份权限、实际命名空间索引和节点数据类型 |
| [MQTT](protocols-mqtt.md) | 订阅成功但没有实时值 | 确认发布端、主题大小写、过滤器、权限、客户端 ID 和首条消息。识别保留消息 |
| [Redis](protocols-redis.md) | 相同 Key 查不到 | 先核对目标数据库、键名、过期时间、编码和 Exists，区别空内容 |
| [Socket](transport.md) | 只得到部分正文，或者两条消息合在一起 | 先看每次接收字节数。逐会话保存残留片段，按帧长或结束符循环提取 |
| [MES](mes-http.md) | 连接断开，不知道是否上传 | 按生产唯一号查服务器记录。HTTP 2xx 后仍要确认业务码 |
| [SQL Server / MySQL](storage.md) | 断库恢复后重复记录 | 核对事件唯一键、事务提交、待发目录和接收端防重。不要直接删除 pending 文件 |
| [HTTP](web.md) | 请求成功，反序列化失败 | 检查状态、响应 Content-Type、编码、正文长度、对象和数组结构 |
| [WebSocket](web.md) | 连接后未收到第一条消息 | 核对是否需要先发送业务订阅，关闭回调是否触发，是否等待了过期会话 |
| [FTPS](filetransfer-ftp.md) | 能列目录但不能下载 | 检查 RootPath、数据连接、证书、本地临时空间、覆盖和续传设置。区分传输完成和校验完成 |

## 恢复后的验收

1. 先在模拟环境重现一次断开和恢复，观察单台故障是否影响其他设备。参考[模拟器文档](../protocol-simulators.md)。
2. 断开后确认失效值不再参与业务，报警显示未知。检查重连间隔，确认没有第二条重连循环。
3. 恢复后等待当前会话首次有效采样。确认回调次数没有翻倍，停止后不再更新旧窗体。
4. 若有待发数据，按事件 ID 核对源记录、待发条数及目标提交结果。提交已成功但应答丢失时仍需防重。
5. 实机验收另行记录设备型号、固件、点位、采集周期、运行时长以及未覆盖的异常。离线验证无法替代现场验收。
