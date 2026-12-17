# InduLink.Simulation 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../protocol-simulators.md) · [异常处理](troubleshooting.md)

引用 `InduLink.Simulation`。下面按声明类型列出 12 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [ModbusTcpSimulator](#modbustcpsimulator) · 1 项
- [OpcUaSimulator](#opcuasimulator) · 2 项
- [ProtocolSimulator](#protocolsimulator) · 5 项
- [SimulationPoint](#simulationpoint) · 3 项
- [SimulationPointValue](#simulationpointvalue) · 1 项

## ModbusTcpSimulator

命名空间 `InduLink.Simulation`。

### ModbusTcpSimulator 构造函数 · 1

创建 ModbusTcpSimulator 实例，按下表提供初始化数据。

`ModbusTcpSimulator(IEnumerable<SimulationPoint> points, string address = "127.0.0.1", int port = 1502, byte slaveId = 1, TimeSpan? interval = null)` · [源码](../../InduLink.Simulation/ModbusTcpSimulator.cs#L28)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `points` | `System.Collections.Generic.IEnumerable<InduLink.Simulation.SimulationPoint>` | 模拟点定义集合 |
| `address` | `string` | 协议地址，按设备点表填写 |
| `port` | `int` | 服务端口 |
| `slaveId` | `byte` | 从站编号，须与设备配置一致 |
| `interval` | `System.TimeSpan?` | 时间间隔，需符合协议下限 |

**返回**　返回新建的 `InduLink.Simulation.ModbusTcpSimulator` 实例。

声明或方法体中可见的异常包括 `ArgumentOutOfRangeException`、`ArgumentException`。

**直接调用**　`var result = new ModbusTcpSimulator(points, address, port, slaveId, interval);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusTcpSimulatorExample1
{
    public static InduLink.Simulation.ModbusTcpSimulator CreateModbusTcpSimulator(
        System.Collections.Generic.IEnumerable<InduLink.Simulation.SimulationPoint> points,
        string address,
        int port,
        byte slaveId,
        System.TimeSpan? interval)
    {
        return new InduLink.Simulation.ModbusTcpSimulator(points, address, port, slaveId, interval);
    }
}
```

</details>

## OpcUaSimulator

命名空间 `InduLink.Simulation`。

### OpcUaSimulator 构造函数 · 2

创建 OpcUaSimulator 实例，按下表提供初始化数据。

`OpcUaSimulator(IEnumerable<SimulationPoint> points, string endpoint = "opc.tcp://localhost:4840/InduLinkSimulator", bool useSecurity = false, string certificateStoreDirectory = null, TimeSpan? interval = null)` · [源码](../../InduLink.Simulation/OpcUaSimulator.cs#L30)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `points` | `System.Collections.Generic.IEnumerable<InduLink.Simulation.SimulationPoint>` | 模拟点定义集合 |
| `endpoint` | `string` | 服务相对端点 |
| `useSecurity` | `bool` | 是否启用安全策略 |
| `certificateStoreDirectory` | `string` | 证书存储目录 |
| `interval` | `System.TimeSpan?` | 时间间隔，需符合协议下限 |

**返回**　返回新建的 `InduLink.Simulation.OpcUaSimulator` 实例。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`var result = new OpcUaSimulator(points, endpoint, useSecurity, certificateStoreDirectory, interval);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class OpcUaSimulatorExample2
{
    public static InduLink.Simulation.OpcUaSimulator CreateOpcUaSimulator(
        System.Collections.Generic.IEnumerable<InduLink.Simulation.SimulationPoint> points,
        string endpoint,
        bool useSecurity,
        string certificateStoreDirectory,
        System.TimeSpan? interval)
    {
        return new InduLink.Simulation.OpcUaSimulator(
            points,
            endpoint,
            useSecurity,
            certificateStoreDirectory,
            interval);
    }
}
```

</details>

### GetNodeId · 3

取得模拟点对应的节点标识。

`string GetNodeId(string address)` · [源码](../../InduLink.Simulation/OpcUaSimulator.cs#L60)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回 `string`。

**直接调用**　`var result = target.GetNodeId(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class OpcUaSimulatorExample3
{
    public static string GetNodeId(
        InduLink.Simulation.OpcUaSimulator target,
        string address)
    {
        return target.GetNodeId(address);
    }
}
```

</details>

## ProtocolSimulator

命名空间 `InduLink.Simulation`。

### DisposeAsync · 4

异步释放资源，退出前等待完成。

`ValueTask DisposeAsync()` · [源码](../../InduLink.Simulation/ProtocolSimulator.cs#L123)

无需传入参数。

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.DisposeAsync();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ProtocolSimulatorExample4
{
    public static System.Threading.Tasks.ValueTask DisposeAsync(
        InduLink.Simulation.ProtocolSimulator target)
    {
        return target.DisposeAsync();
    }
}
```

</details>

### ReadValues · 5

读取模拟点当前值，仅供离线演示。

`IReadOnlyList<SimulationPointValue> ReadValues()` · [源码](../../InduLink.Simulation/ProtocolSimulator.cs#L90)

无需传入参数。

**返回**　返回 `System.Collections.Generic.IReadOnlyList<InduLink.Simulation.SimulationPointValue>`。

**直接调用**　`var result = target.ReadValues();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ProtocolSimulatorExample5
{
    public static System.Collections.Generic.IReadOnlyList<InduLink.Simulation.SimulationPointValue> ReadValues(
        InduLink.Simulation.ProtocolSimulator target)
    {
        return target.ReadValues();
    }
}
```

</details>

### SetValue · 6

修改模拟器点值，不能作为实机反馈。

`void SetValue(string address, string value)` · [源码](../../InduLink.Simulation/ProtocolSimulator.cs#L96)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `value` | `string` | 与声明类型匹配的值 |

**返回**　同步执行，无返回值。

声明或方法体中可见的异常包括 `ArgumentException`。

**直接调用**　`target.SetValue(address, value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ProtocolSimulatorExample6
{
    public static void SetValue(
        InduLink.Simulation.ProtocolSimulator target,
        string address,
        string value)
    {
        target.SetValue(address, value);
    }
}
```

</details>

### StartAsync · 7

启动服务或后台处理，停止前不要重复启动。

`Task StartAsync(CancellationToken cancellationToken = default)` · [源码](../../InduLink.Simulation/ProtocolSimulator.cs#L43)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　等待启动完成后再使用，避免重复启动。连接成功不等于首轮数据已有效。

**直接调用**　`await target.StartAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ProtocolSimulatorExample7
{
    public static System.Threading.Tasks.Task StartAsync(
        InduLink.Simulation.ProtocolSimulator target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StartAsync(cancellationToken);
    }
}
```

</details>

### StopAsync · 8

请求停止并等待本次清理完成。

`Task StopAsync(CancellationToken cancellationToken = default)` · [源码](../../InduLink.Simulation/ProtocolSimulator.cs#L70)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　在调用处 await，完成时没有额外返回值。

**注意**　由拥有者协调关闭。先停止新增工作，避免旧回调继续更新界面。

**直接调用**　`await target.StopAsync(cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ProtocolSimulatorExample8
{
    public static System.Threading.Tasks.Task StopAsync(
        InduLink.Simulation.ProtocolSimulator target,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.StopAsync(cancellationToken);
    }
}
```

</details>

## SimulationPoint

命名空间 `InduLink.Simulation`。

### SimulationPoint 构造函数 · 9

创建 SimulationPoint 实例，按下表提供初始化数据。

`SimulationPoint(string address, DataType dataType, string initialValue, SimulationBehavior behavior = SimulationBehavior.Fixed, double step = 1)` · [源码](../../InduLink.Simulation/SimulationPoint.cs#L12)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |
| `dataType` | `InduLink.Abstractions.DataType` | 协议数据类型，核对位宽和符号 |
| `initialValue` | `string` | 模拟起始值 |
| `behavior` | `InduLink.Simulation.SimulationBehavior` | 模拟变化模式 |
| `step` | `double` | 每次更新的步长 |

**返回**　返回新建的 `InduLink.Simulation.SimulationPoint` 实例。

声明或方法体中可见的异常包括 `ArgumentException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new SimulationPoint(address, dataType, initialValue, behavior, step);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SimulationPointExample9
{
    public static InduLink.Simulation.SimulationPoint CreateSimulationPoint(
        string address,
        InduLink.Abstractions.DataType dataType,
        string initialValue,
        InduLink.Simulation.SimulationBehavior behavior,
        double step)
    {
        return new InduLink.Simulation.SimulationPoint(address, dataType, initialValue, behavior, step);
    }
}
```

</details>

### FormatValue · 10

将值转换为显示文本。

`static string FormatValue(object value)` · [源码](../../InduLink.Simulation/SimulationPoint.cs#L70)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `value` | `object` | 与声明类型匹配的值 |

**返回**　返回 `string`。

**直接调用**　`var result = SimulationPoint.FormatValue(value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SimulationPointExample10
{
    public static string FormatValue(
        object value)
    {
        return InduLink.Simulation.SimulationPoint.FormatValue(value);
    }
}
```

</details>

### ParseValue · 11

按模拟点声明类型解析文本。

`object ParseValue(string text)` · [源码](../../InduLink.Simulation/SimulationPoint.cs#L38)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `text` | `string` | 输入文本 |

**返回**　返回 `object`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `FormatException`、`ArgumentException`。

**直接调用**　`var result = target.ParseValue(text);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SimulationPointExample11
{
    public static object ParseValue(
        InduLink.Simulation.SimulationPoint target,
        string text)
    {
        return target.ParseValue(text);
    }
}
```

</details>

## SimulationPointValue

命名空间 `InduLink.Simulation`。

### SimulationPointValue 构造函数 · 12

创建 SimulationPointValue 实例，按下表提供初始化数据。

`SimulationPointValue(SimulationPoint point, object value)` · [源码](../../InduLink.Simulation/SimulationPoint.cs#L75)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `point` | `InduLink.Simulation.SimulationPoint` | 模拟点配置 |
| `value` | `object` | 与声明类型匹配的值 |

**返回**　返回新建的 `InduLink.Simulation.SimulationPointValue` 实例。

**直接调用**　`var result = new SimulationPointValue(point, value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class SimulationPointValueExample12
{
    public static InduLink.Simulation.SimulationPointValue CreateSimulationPointValue(
        InduLink.Simulation.SimulationPoint point,
        object value)
    {
        return new InduLink.Simulation.SimulationPointValue(point, value);
    }
}
```

</details>
