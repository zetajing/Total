# Modbus TCP 批量读取基准

在解决方案目录单独运行，避免其他测试干扰进程分配计数。

~~~powershell
dotnet test InduLink.Tests -c Release --filter "FullyQualifiedName~MeasureModbusLoopbackReads" --logger "console;verbosity=normal"
~~~

测试使用本机回环地址和临时端口，读取模拟器中从 HR0 开始的连续 Int16 寄存器。
每组预热 10 次，复用同一批请求再读取 100 次。逐项核对质量和数值。
计时范围为一次 ReadManyAsync，包含分包和回填，不含测试断言及 CSV 写入。

输出的 modbus-*.csv 每行记录点数、轮次、耗时（微秒）和进程分配字节数。
P95 为耗时升序排列后的第 95 个样本。分配量包含模拟器和测试进程其他线程，
不能作为 SDK 独占内存、网络延迟或 PLC 扫描周期使用。

固定映射的 Generic、汇川 EasyPLC 和三菱配置按地址字符串对象复用解析结果，
弱键不延长地址对象的生命周期。重新创建等值字符串可能无法命中。
JSON 和外部自定义映射仍逐次解析。所有配置都会重新读取设备数据。
