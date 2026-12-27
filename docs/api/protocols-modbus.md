# InduLink.Protocols.Modbus 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../protocol-console.md#modbus-tcp) · [异常处理](troubleshooting.md)

引用 `InduLink.Protocols.Modbus`。下面按声明类型列出 39 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [GenericModbusProfile](#genericmodbusprofile) · 3 项
- [IModbusDeviceProfile](#imodbusdeviceprofile) · 3 项
- [InovanceEasyPlcModbusProfile](#inovanceeasyplcmodbusprofile) · 3 项
- [JsonModbusProfile](#jsonmodbusprofile) · 5 项
- [MitsubishiModbusTcpProfile](#mitsubishimodbustcpprofile) · 3 项
- [ModbusAddress](#modbusaddress) · 4 项
- [ModbusAddressParser](#modbusaddressparser) · 3 项
- [ModbusClientBase](#modbusclientbase) · 2 项
- [ModbusDeviceProfiles](#modbusdeviceprofiles) · 3 项
- [ModbusRtuClient](#modbusrtuclient) · 3 项
- [ModbusRtuFrameCodec](#modbusrtuframecodec) · 4 项
- [ModbusRtuFrameEventArgs](#modbusrtuframeeventargs) · 1 项
- [ModbusTcpClient](#modbustcpclient) · 2 项

## GenericModbusProfile

命名空间 `InduLink.Protocols.Modbus`。

### NormalizeRegistersForRead · 1

将设备返回的寄存器序列转换为解码使用的顺序。

`ushort[] NormalizeRegistersForRead(DataType dataType, ushort[] registers)` · [源码](../../InduLink.Protocols.Modbus/Modbus/GenericModbusProfile.cs#L53)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `dataType` | `InduLink.Abstractions.DataType` | 协议数据类型，核对位宽和符号 |
| `registers` | `ushort[]` | 寄存器数组，确认字序 |

**返回**　返回 `ushort[]`。

**直接调用**　`var result = target.NormalizeRegistersForRead(dataType, registers);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class GenericModbusProfileExample1
{
    public static ushort[] NormalizeRegistersForRead(
        InduLink.Protocols.Modbus.GenericModbusProfile target,
        InduLink.Abstractions.DataType dataType,
        ushort[] registers)
    {
        return target.NormalizeRegistersForRead(dataType, registers);
    }
}
```

</details>

### NormalizeRegistersForWrite · 2

按设备映射规则调整待写寄存器次序。

`ushort[] NormalizeRegistersForWrite(DataType dataType, ushort[] registers)` · [源码](../../InduLink.Protocols.Modbus/Modbus/GenericModbusProfile.cs#L54)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `dataType` | `InduLink.Abstractions.DataType` | 协议数据类型，核对位宽和符号 |
| `registers` | `ushort[]` | 寄存器数组，确认字序 |

**返回**　返回 `ushort[]`。

**直接调用**　`var result = target.NormalizeRegistersForWrite(dataType, registers);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class GenericModbusProfileExample2
{
    public static ushort[] NormalizeRegistersForWrite(
        InduLink.Protocols.Modbus.GenericModbusProfile target,
        InduLink.Abstractions.DataType dataType,
        ushort[] registers)
    {
        return target.NormalizeRegistersForWrite(dataType, registers);
    }
}
```

</details>

### ParseAddress · 3

支持零基地址 HR0/IR0/C0/DI0，以及一基引用地址 4xxxx/3xxxx/0xxxx/1xxxx。

`ModbusAddress ParseAddress(string address)` · [源码](../../InduLink.Protocols.Modbus/Modbus/GenericModbusProfile.cs#L26)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回 `InduLink.Protocols.Modbus.ModbusAddress`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `InduLinkAddressParseException`。

**直接调用**　`var result = target.ParseAddress(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class GenericModbusProfileExample3
{
    public static InduLink.Protocols.Modbus.ModbusAddress ParseAddress(
        InduLink.Protocols.Modbus.GenericModbusProfile target,
        string address)
    {
        return target.ParseAddress(address);
    }
}
```

</details>

## IModbusDeviceProfile

命名空间 `InduLink.Protocols.Modbus`。

### NormalizeRegistersForRead · 4

将从设备读取的原始寄存器数据规范化为当前平台所需的字节序。

`ushort[] NormalizeRegistersForRead(DataType dataType, ushort[] registers)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusDeviceProfile.cs#L85)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `dataType` | `InduLink.Abstractions.DataType` | 读取操作的目标数据类型。 |
| `registers` | `ushort[]` | 从设备读取的原始寄存器数组（16 位无符号整数数组）。 |

**返回**　规范化后的寄存器数组，适用于当前平台的字节序。 对于不需要字节序转换的数据类型，直接返回原始数组。

**直接调用**　`var result = target.NormalizeRegistersForRead(dataType, registers);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IModbusDeviceProfileExample4
{
    public static ushort[] NormalizeRegistersForRead(
        InduLink.Protocols.Modbus.IModbusDeviceProfile target,
        InduLink.Abstractions.DataType dataType,
        ushort[] registers)
    {
        return target.NormalizeRegistersForRead(dataType, registers);
    }
}
```

</details>

### NormalizeRegistersForWrite · 5

将写入设备的寄存器数据从当前平台字节序规范化为设备所需的字节序。

`ushort[] NormalizeRegistersForWrite(DataType dataType, ushort[] registers)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusDeviceProfile.cs#L104)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `dataType` | `InduLink.Abstractions.DataType` | 写入操作的目标数据类型。 |
| `registers` | `ushort[]` | 当前平台上的寄存器数组（16 位无符号整数数组），准备写入设备。 |

**返回**　规范化后的寄存器数组，适用于目标设备的字节序。 对于不需要字节序转换的数据类型，直接返回原始数组。

**直接调用**　`var result = target.NormalizeRegistersForWrite(dataType, registers);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IModbusDeviceProfileExample5
{
    public static ushort[] NormalizeRegistersForWrite(
        InduLink.Protocols.Modbus.IModbusDeviceProfile target,
        InduLink.Abstractions.DataType dataType,
        ushort[] registers)
    {
        return target.NormalizeRegistersForWrite(dataType, registers);
    }
}
```

</details>

### ParseAddress · 6

将设备特定的地址字符串解析为 ModbusAddress 对象。

`ModbusAddress ParseAddress(string address)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusDeviceProfile.cs#L67)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 设备特定的地址字符串，例如 "D100"、"M0"、"X17" 等。 格式由设备配置文件的具体实现定义。 |

**返回**　解析后的 ModbusAddress 对象，包含 Modbus 区域和基于零的偏移地址。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `InduLinkAddressParseException`。

**直接调用**　`var result = target.ParseAddress(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class IModbusDeviceProfileExample6
{
    public static InduLink.Protocols.Modbus.ModbusAddress ParseAddress(
        InduLink.Protocols.Modbus.IModbusDeviceProfile target,
        string address)
    {
        return target.ParseAddress(address);
    }
}
```

</details>

## InovanceEasyPlcModbusProfile

命名空间 `InduLink.Protocols.Modbus`。

### NormalizeRegistersForRead · 7

将从汇川 EasyPLC 读取的寄存器数据规范化为当前平台所需的字节序。

`ushort[] NormalizeRegistersForRead(DataType dataType, ushort[] registers)` · [源码](../../InduLink.Protocols.Modbus/Modbus/InovanceEasyPlcModbusProfile.cs#L184)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `dataType` | `InduLink.Abstractions.DataType` | 读取操作的目标数据类型。 |
| `registers` | `ushort[]` | 从设备读取的原始寄存器数组（16 位无符号整数数组）。 |

**返回**　规范化后的寄存器数组。对于需要低字在前（Low-Word First）转换的数据类型 （Int32、UInt32、Float、Double），返回反转后的寄存器数组； 其他数据类型直接返回原始数组。

**直接调用**　`var result = target.NormalizeRegistersForRead(dataType, registers);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InovanceEasyPlcModbusProfileExample7
{
    public static ushort[] NormalizeRegistersForRead(
        InduLink.Protocols.Modbus.InovanceEasyPlcModbusProfile target,
        InduLink.Abstractions.DataType dataType,
        ushort[] registers)
    {
        return target.NormalizeRegistersForRead(dataType, registers);
    }
}
```

</details>

### NormalizeRegistersForWrite · 8

将写入汇川 EasyPLC 的寄存器数据从当前平台字节序规范化为设备所需的字节序。

`ushort[] NormalizeRegistersForWrite(DataType dataType, ushort[] registers)` · [源码](../../InduLink.Protocols.Modbus/Modbus/InovanceEasyPlcModbusProfile.cs#L206)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `dataType` | `InduLink.Abstractions.DataType` | 写入操作的目标数据类型。 |
| `registers` | `ushort[]` | 当前平台上的寄存器数组（16 位无符号整数数组），准备写入设备。 |

**返回**　规范化后的寄存器数组。对于需要低字在前（Low-Word First）转换的数据类型 （Int32、UInt32、Float、Double），返回反转后的寄存器数组； 其他数据类型直接返回原始数组。

**直接调用**　`var result = target.NormalizeRegistersForWrite(dataType, registers);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InovanceEasyPlcModbusProfileExample8
{
    public static ushort[] NormalizeRegistersForWrite(
        InduLink.Protocols.Modbus.InovanceEasyPlcModbusProfile target,
        InduLink.Abstractions.DataType dataType,
        ushort[] registers)
    {
        return target.NormalizeRegistersForWrite(dataType, registers);
    }
}
```

</details>

### ParseAddress · 9

将汇川 EasyPLC 的地址字符串解析为 ModbusAddress 对象。

`ModbusAddress ParseAddress(string address)` · [源码](../../InduLink.Protocols.Modbus/Modbus/InovanceEasyPlcModbusProfile.cs#L128)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 要解析的地址字符串，格式为 "A123"，其中 A 为地址类型前缀（D/R/M/B/S/X/Y）， 123 为索引号。X 和 Y 地址的索引使用八进制表示，其余地址类型使用十进制表示。 例如："D100"、"X17"、"Y20"。 |

**返回**　解析后的 ModbusAddress 对象，包含 ModbusArea 区域 和计算得到的基于零的 Modbus 绝对地址。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `InduLinkAddressParseException`。

**直接调用**　`var result = target.ParseAddress(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class InovanceEasyPlcModbusProfileExample9
{
    public static InduLink.Protocols.Modbus.ModbusAddress ParseAddress(
        InduLink.Protocols.Modbus.InovanceEasyPlcModbusProfile target,
        string address)
    {
        return target.ParseAddress(address);
    }
}
```

</details>

## JsonModbusProfile

命名空间 `InduLink.Protocols.Modbus`。

### JsonModbusProfile 构造函数 · 10

从 ModbusProfileDefinition 创建 JsonModbusProfile 实例。

`JsonModbusProfile(ModbusProfileDefinition definition)` · [源码](../../InduLink.Protocols.Modbus/Modbus/JsonModbusProfile.cs#L49)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `definition` | `InduLink.Protocols.Modbus.ModbusProfileDefinition` | JSON 配置中定义的设备配置文件数据。 |

**返回**　返回新建的 `InduLink.Protocols.Modbus.JsonModbusProfile` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = new JsonModbusProfile(definition);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class JsonModbusProfileExample10
{
    public static InduLink.Protocols.Modbus.JsonModbusProfile CreateJsonModbusProfile(
        InduLink.Protocols.Modbus.ModbusProfileDefinition definition)
    {
        return new InduLink.Protocols.Modbus.JsonModbusProfile(definition);
    }
}
```

</details>

### NormalizeRegistersForRead · 11

将从设备读取的寄存器数据规范化为当前平台所需的字节序。

`ushort[] NormalizeRegistersForRead(DataType dataType, ushort[] registers)` · [源码](../../InduLink.Protocols.Modbus/Modbus/JsonModbusProfile.cs#L179)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `dataType` | `InduLink.Abstractions.DataType` | 协议数据类型，核对位宽和符号 |
| `registers` | `ushort[]` | 寄存器数组，确认字序 |

**返回**　返回 `ushort[]`。

**直接调用**　`var result = target.NormalizeRegistersForRead(dataType, registers);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class JsonModbusProfileExample11
{
    public static ushort[] NormalizeRegistersForRead(
        InduLink.Protocols.Modbus.JsonModbusProfile target,
        InduLink.Abstractions.DataType dataType,
        ushort[] registers)
    {
        return target.NormalizeRegistersForRead(dataType, registers);
    }
}
```

</details>

### NormalizeRegistersForWrite · 12

将写入设备的寄存器数据从当前平台字节序规范化为设备所需的字节序。

`ushort[] NormalizeRegistersForWrite(DataType dataType, ushort[] registers)` · [源码](../../InduLink.Protocols.Modbus/Modbus/JsonModbusProfile.cs#L189)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `dataType` | `InduLink.Abstractions.DataType` | 协议数据类型，核对位宽和符号 |
| `registers` | `ushort[]` | 寄存器数组，确认字序 |

**返回**　返回 `ushort[]`。

**直接调用**　`var result = target.NormalizeRegistersForWrite(dataType, registers);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class JsonModbusProfileExample12
{
    public static ushort[] NormalizeRegistersForWrite(
        InduLink.Protocols.Modbus.JsonModbusProfile target,
        InduLink.Abstractions.DataType dataType,
        ushort[] registers)
    {
        return target.NormalizeRegistersForWrite(dataType, registers);
    }
}
```

</details>

### ParseAddress · 13

将地址字符串解析为 ModbusAddress 对象。

`ModbusAddress ParseAddress(string address)` · [源码](../../InduLink.Protocols.Modbus/Modbus/JsonModbusProfile.cs#L137)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 设备特定的地址字符串，例如 "D100"、"SM50"。 |

**返回**　解析后的 ModbusAddress 对象。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `InduLinkAddressParseException`。

**直接调用**　`var result = target.ParseAddress(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class JsonModbusProfileExample13
{
    public static InduLink.Protocols.Modbus.ModbusAddress ParseAddress(
        InduLink.Protocols.Modbus.JsonModbusProfile target,
        string address)
    {
        return target.ParseAddress(address);
    }
}
```

</details>

### ToString · 14

返回当前配置文件的摘要字符串，便于调试和日志。

`string ToString()` · [源码](../../InduLink.Protocols.Modbus/Modbus/JsonModbusProfile.cs#L267)

无需传入参数。

**返回**　返回 `string`。

**直接调用**　`var result = target.ToString();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class JsonModbusProfileExample14
{
    public static string GetText(
        InduLink.Protocols.Modbus.JsonModbusProfile target)
    {
        return target.ToString();
    }
}
```

</details>

## MitsubishiModbusTcpProfile

命名空间 `InduLink.Protocols.Modbus`。

### NormalizeRegistersForRead · 15

将设备返回的寄存器序列转换为解码使用的顺序。

`ushort[] NormalizeRegistersForRead(DataType dataType, ushort[] registers)` · [源码](../../InduLink.Protocols.Modbus/Modbus/MitsubishiModbusTcpProfile.cs#L138)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `dataType` | `InduLink.Abstractions.DataType` | 协议数据类型，核对位宽和符号 |
| `registers` | `ushort[]` | 寄存器数组，确认字序 |

**返回**　返回 `ushort[]`。

**直接调用**　`var result = target.NormalizeRegistersForRead(dataType, registers);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MitsubishiModbusTcpProfileExample15
{
    public static ushort[] NormalizeRegistersForRead(
        InduLink.Protocols.Modbus.MitsubishiModbusTcpProfile target,
        InduLink.Abstractions.DataType dataType,
        ushort[] registers)
    {
        return target.NormalizeRegistersForRead(dataType, registers);
    }
}
```

</details>

### NormalizeRegistersForWrite · 16

按设备映射规则调整待写寄存器次序。

`ushort[] NormalizeRegistersForWrite(DataType dataType, ushort[] registers)` · [源码](../../InduLink.Protocols.Modbus/Modbus/MitsubishiModbusTcpProfile.cs#L143)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `dataType` | `InduLink.Abstractions.DataType` | 协议数据类型，核对位宽和符号 |
| `registers` | `ushort[]` | 寄存器数组，确认字序 |

**返回**　返回 `ushort[]`。

**直接调用**　`var result = target.NormalizeRegistersForWrite(dataType, registers);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MitsubishiModbusTcpProfileExample16
{
    public static ushort[] NormalizeRegistersForWrite(
        InduLink.Protocols.Modbus.MitsubishiModbusTcpProfile target,
        InduLink.Abstractions.DataType dataType,
        ushort[] registers)
    {
        return target.NormalizeRegistersForWrite(dataType, registers);
    }
}
```

</details>

### ParseAddress · 17

将三菱 PLC 的地址字符串解析为 ModbusAddress 对象。

`ModbusAddress ParseAddress(string address)` · [源码](../../InduLink.Protocols.Modbus/Modbus/MitsubishiModbusTcpProfile.cs#L99)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 要解析的地址字符串，格式为 "A123" 或 "AB123"，其中前缀为 1-2 个字母 （Y/M/SM/L/B/X/D/SD/W/SW/TN），后跟索引号。 X、Y、W、SW 使用十六进制索引，其余使用十进制。 例如："D100"、"X10"、"SM50"、"TN0"。 |

**返回**　解析后的 ModbusAddress 对象，包含 ModbusArea 区域 和计算得到的 Modbus 绝对地址（基址偏移 + 索引）。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `InduLinkAddressParseException`。

**直接调用**　`var result = target.ParseAddress(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class MitsubishiModbusTcpProfileExample17
{
    public static InduLink.Protocols.Modbus.ModbusAddress ParseAddress(
        InduLink.Protocols.Modbus.MitsubishiModbusTcpProfile target,
        string address)
    {
        return target.ParseAddress(address);
    }
}
```

</details>

## ModbusAddress

命名空间 `InduLink.Protocols.Modbus`。

### ModbusAddress 构造函数 · 18

使用指定的地址区域、偏移地址和地址文本初始化 ModbusAddress 的新实例。

`ModbusAddress(ModbusArea area, ushort zeroBasedAddress, string original, string normalized)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusAddressing.cs#L45)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `area` | `InduLink.Protocols.Modbus.ModbusArea` | 设备存储区 |
| `zeroBasedAddress` | `ushort` | 从零开始的寄存器偏移 |
| `original` | `string` | 输入的原始地址 |
| `normalized` | `string` | 解析后的规范地址 |

**返回**　返回新建的 `InduLink.Protocols.Modbus.ModbusAddress` 实例。

**直接调用**　`var result = new ModbusAddress(area, zeroBasedAddress, original, normalized);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusAddressExample18
{
    public static InduLink.Protocols.Modbus.ModbusAddress CreateModbusAddress(
        InduLink.Protocols.Modbus.ModbusArea area,
        ushort zeroBasedAddress,
        string original,
        string normalized)
    {
        return new InduLink.Protocols.Modbus.ModbusAddress(area, zeroBasedAddress, original, normalized);
    }
}
```

</details>

### ModbusAddress 构造函数 · 19

使用指定的地址区域和基于零的偏移地址初始化 ModbusAddress 的新实例。

`ModbusAddress(ModbusArea area, ushort zeroBasedAddress)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusAddressing.cs#L37)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `area` | `InduLink.Protocols.Modbus.ModbusArea` | 设备存储区 |
| `zeroBasedAddress` | `ushort` | 从零开始的寄存器偏移 |

**返回**　返回新建的 `InduLink.Protocols.Modbus.ModbusAddress` 实例。

**直接调用**　`var result = new ModbusAddress(area, zeroBasedAddress);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusAddressExample19
{
    public static InduLink.Protocols.Modbus.ModbusAddress CreateModbusAddress(
        InduLink.Protocols.Modbus.ModbusArea area,
        ushort zeroBasedAddress)
    {
        return new InduLink.Protocols.Modbus.ModbusAddress(area, zeroBasedAddress);
    }
}
```

</details>

### ToString · 20

返回当前对象的文本表示。

`string ToString()` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusAddressing.cs#L92)

无需传入参数。

**返回**　返回 `string`。

**直接调用**　`var result = target.ToString();`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusAddressExample20
{
    public static string GetText(
        InduLink.Protocols.Modbus.ModbusAddress target)
    {
        return target.ToString();
    }
}
```

</details>

### WithSource · 21

返回带有原始输入文本的新地址实例。

`ModbusAddress WithSource(string original)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusAddressing.cs#L84)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `original` | `string` | 输入的原始地址 |

**返回**　返回 `InduLink.Protocols.Modbus.ModbusAddress`。

**直接调用**　`var result = target.WithSource(original);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusAddressExample21
{
    public static InduLink.Protocols.Modbus.ModbusAddress WithSource(
        InduLink.Protocols.Modbus.ModbusAddress target,
        string original)
    {
        return target.WithSource(original);
    }
}
```

</details>

## ModbusAddressParser

命名空间 `InduLink.Protocols.Modbus`。

### ModbusAddressParser 构造函数 · 22

使用指定的设备配置文件初始化 ModbusAddressParser 的新实例。

`ModbusAddressParser(IModbusDeviceProfile deviceProfile = null)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusAddressing.cs#L120)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `deviceProfile` | `InduLink.Protocols.Modbus.IModbusDeviceProfile` | 设备地址与寄存器映射规则 |

**返回**　返回新建的 `InduLink.Protocols.Modbus.ModbusAddressParser` 实例。

**直接调用**　`var result = new ModbusAddressParser(deviceProfile);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusAddressParserExample22
{
    public static InduLink.Protocols.Modbus.ModbusAddressParser CreateModbusAddressParser(
        InduLink.Protocols.Modbus.IModbusDeviceProfile deviceProfile)
    {
        return new InduLink.Protocols.Modbus.ModbusAddressParser(deviceProfile);
    }
}
```

</details>

### Parse · 23

将地址字符串解析为 ModbusAddress 对象。

`object Parse(string address)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusAddressing.cs#L132)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回 `object`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

**直接调用**　`var result = target.Parse(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusAddressParserExample23
{
    public static object Parse(
        InduLink.Protocols.Modbus.ModbusAddressParser target,
        string address)
    {
        return target.Parse(address);
    }
}
```

</details>

### ParseTyped · 24

将地址字符串解析为强类型 ModbusAddress 对象。

`ModbusAddress ParseTyped(string address)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusAddressing.cs#L145)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `address` | `string` | 协议地址，按设备点表填写 |

**返回**　返回 `InduLink.Protocols.Modbus.ModbusAddress`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `InduLinkAddressParseException`。

**直接调用**　`var result = target.ParseTyped(address);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusAddressParserExample24
{
    public static InduLink.Protocols.Modbus.ModbusAddress ParseTyped(
        InduLink.Protocols.Modbus.ModbusAddressParser target,
        string address)
    {
        return target.ParseTyped(address);
    }
}
```

</details>

## ModbusClientBase

命名空间 `InduLink.Protocols.Modbus`。

### PlanRead · 25

计算读取分组和拆包计划，不执行通信。

`BatchSplitPlan PlanRead(IReadOnlyCollection<ReadRequest> requests, BatchReadOptions options, ProtocolCapabilities capabilities)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusClientBase.Planning.cs#L13)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `requests` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest>` | 本批请求，保留业务顺序 |
| `options` | `InduLink.Abstractions.BatchReadOptions` | 本次操作的配置，见参数类型定义 |
| `capabilities` | `InduLink.Abstractions.ProtocolCapabilities` | 设备协议能力和限制 |

**返回**　返回 `InduLink.Abstractions.BatchSplitPlan`。

**注意**　分组计划不能替代协议应答，实际执行还受协议限制。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = target.PlanRead(requests, options, capabilities);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusClientBaseExample25
{
    public static InduLink.Abstractions.BatchSplitPlan PlanRead(
        InduLink.Protocols.Modbus.ModbusClientBase target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.ReadRequest> requests,
        InduLink.Abstractions.BatchReadOptions options,
        InduLink.Abstractions.ProtocolCapabilities capabilities)
    {
        return target.PlanRead(requests, options, capabilities);
    }
}
```

</details>

### PlanWrite · 26

计算写入分组和拆包计划，不执行写入。

`BatchSplitPlan PlanWrite(IReadOnlyCollection<WriteRequest> requests, BatchWriteOptions options, ProtocolCapabilities capabilities)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusClientBase.Planning.cs#L28)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `requests` | `System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.WriteRequest>` | 本批请求，保留业务顺序 |
| `options` | `InduLink.Abstractions.BatchWriteOptions` | 本次操作的配置，见参数类型定义 |
| `capabilities` | `InduLink.Abstractions.ProtocolCapabilities` | 设备协议能力和限制 |

**返回**　返回 `InduLink.Abstractions.BatchSplitPlan`。

**注意**　分组计划不能替代协议应答，实际执行还受协议限制。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = target.PlanWrite(requests, options, capabilities);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusClientBaseExample26
{
    public static InduLink.Abstractions.BatchSplitPlan PlanWrite(
        InduLink.Protocols.Modbus.ModbusClientBase target,
        System.Collections.Generic.IReadOnlyCollection<InduLink.Abstractions.WriteRequest> requests,
        InduLink.Abstractions.BatchWriteOptions options,
        InduLink.Abstractions.ProtocolCapabilities capabilities)
    {
        return target.PlanWrite(requests, options, capabilities);
    }
}
```

</details>

## ModbusDeviceProfiles

命名空间 `InduLink.Protocols.Modbus`。

### Find · 27

按 key 查找设备配置文件。JSON 注册表中的同 key 配置优先于内置配置。 如果都找不到则返回 null。

`static IModbusDeviceProfile Find(string key)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusDeviceProfile.cs#L234)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `key` | `string` | 配置文件标识键（大小写不敏感）。 |

**返回**　匹配的 IModbusDeviceProfile，或 null。

**直接调用**　`var result = ModbusDeviceProfiles.Find(key);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusDeviceProfilesExample27
{
    public static InduLink.Protocols.Modbus.IModbusDeviceProfile Find(
        string key)
    {
        return InduLink.Protocols.Modbus.ModbusDeviceProfiles.Find(key);
    }
}
```

</details>

### GetRequired · 28

按 key 或显示名称查找配置；不存在时抛出包含可用项提示的异常。

`static IModbusDeviceProfile GetRequired(string key)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusDeviceProfile.cs#L277)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `key` | `string` | 键名或主题 |

**返回**　返回 `InduLink.Protocols.Modbus.IModbusDeviceProfile`。

声明或方法体中可见的异常包括 `KeyNotFoundException`。

**直接调用**　`var result = ModbusDeviceProfiles.GetRequired(key);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusDeviceProfilesExample28
{
    public static InduLink.Protocols.Modbus.IModbusDeviceProfile GetRequired(
        string key)
    {
        return InduLink.Protocols.Modbus.ModbusDeviceProfiles.GetRequired(key);
    }
}
```

</details>

### LoadJsonProfiles · 29

从 JSON 文件加载设备配置文件并注册到全局配置库。 已存在的同 key 配置会被覆盖（大小写不敏感）。

`static void LoadJsonProfiles(string filePath)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusDeviceProfile.cs#L197)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `filePath` | `string` | modbus-profiles.json 的完整路径。 |

**返回**　同步执行，无返回值。

声明或方法体中可见的异常包括 `System.ArgumentException`、`ArgumentException`、`FileNotFoundException`、`SerializationException`。

**直接调用**　`ModbusDeviceProfiles.LoadJsonProfiles(filePath);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusDeviceProfilesExample29
{
    public static void LoadJsonProfiles(
        string filePath)
    {
        InduLink.Protocols.Modbus.ModbusDeviceProfiles.LoadJsonProfiles(filePath);
    }
}
```

</details>

## ModbusRtuClient

命名空间 `InduLink.Protocols.Modbus`。

### ModbusRtuClient 构造函数 · 30

用给定参数构造 ModbusRtuClient，调用方负责管理实例的生命周期。

`ModbusRtuClient(ModbusRtuClientOptions options, IInduLinkLogger logger = null, IPollingScheduler pollingScheduler = null, ModbusAddressParser addressParser = null)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusRtuClient.cs#L218)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Protocols.Modbus.ModbusRtuClientOptions` | Modbus RTU 客户端配置选项，包含设备 ID、串口名、波特率等设置。 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 可选的工业日志记录器实例。如果为 null，则使用 NullInduLinkLogger。 |
| `pollingScheduler` | `InduLink.Abstractions.IPollingScheduler` | 可选的轮询调度器实例。如果为 null，则创建默认的 PollingScheduler。 |
| `addressParser` | `InduLink.Protocols.Modbus.ModbusAddressParser` | 可选的 Modbus 地址解析器。如果为 null，则使用配置文件的默认解析器。 |

**返回**　返回新建的 `InduLink.Protocols.Modbus.ModbusRtuClient` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new ModbusRtuClient(options, logger, pollingScheduler, addressParser);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusRtuClientExample30
{
    public static InduLink.Protocols.Modbus.ModbusRtuClient CreateModbusRtuClient(
        InduLink.Protocols.Modbus.ModbusRtuClientOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger,
        InduLink.Abstractions.IPollingScheduler pollingScheduler,
        InduLink.Protocols.Modbus.ModbusAddressParser addressParser)
    {
        return new InduLink.Protocols.Modbus.ModbusRtuClient(options, logger, pollingScheduler, addressParser);
    }
}
```

</details>

### Create · 31

使用常用参数快速创建 Modbus RTU 客户端；高级串口配置仍可使用 Options 构造函数。

`static ModbusRtuClient Create(string portName, byte slaveId = 1, int baudRate = 9600, string deviceId = null, IInduLinkLogger logger = null)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusRtuClient.cs#L26)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `portName` | `string` | 串口名称，例如 COM3 |
| `slaveId` | `byte` | 从站编号，须与设备配置一致 |
| `baudRate` | `int` | 串口波特率，与从站一致 |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回 `InduLink.Protocols.Modbus.ModbusRtuClient`。

**直接调用**　`var result = ModbusRtuClient.Create(portName, slaveId, baudRate, deviceId, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusRtuClientExample31
{
    public static InduLink.Protocols.Modbus.ModbusRtuClient Create(
        string portName,
        byte slaveId,
        int baudRate,
        string deviceId,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return InduLink.Protocols.Modbus.ModbusRtuClient.Create(portName, slaveId, baudRate, deviceId, logger);
    }
}
```

</details>

### TransceiveRawAsync · 32

像 Modbus 调试助手一样发送完整 RTU 请求并返回完整响应。请求必须包含 CRC。 支持标准功能码 01、02、03、04、05、06、0F、10 及异常响应。

`Task<byte[]> TransceiveRawAsync(byte[] requestFrame, CancellationToken cancellationToken)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusRtuClient.cs#L52)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `requestFrame` | `byte[]` | 包含 CRC 的完整请求帧 |
| `cancellationToken` | `System.Threading.CancellationToken` | 调用方的取消令牌，取消不回滚已发请求 |

**返回**　等待后得到 `byte[]`。

**注意**　超时或取消可能发生在发送之后。先核对执行结果，避免重复提交。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`。

**直接调用**　`var result = await target.TransceiveRawAsync(requestFrame, cancellationToken);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusRtuClientExample32
{
    public static System.Threading.Tasks.Task<byte[]> TransceiveRawAsync(
        InduLink.Protocols.Modbus.ModbusRtuClient target,
        byte[] requestFrame,
        System.Threading.CancellationToken cancellationToken)
    {
        return target.TransceiveRawAsync(requestFrame, cancellationToken);
    }
}
```

</details>

## ModbusRtuFrameCodec

命名空间 `InduLink.Protocols.Modbus`。

### AppendCrc · 33

为不含 CRC 的报文追加校验字节。

`static byte[] AppendCrc(byte[] payload)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusRtuFrame.cs#L49)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `payload` | `byte[]` | 本次传输的负载 |

**返回**　返回 `byte[]`。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentException`。

**直接调用**　`var result = ModbusRtuFrameCodec.AppendCrc(payload);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusRtuFrameCodecExample33
{
    public static byte[] AppendCrc(
        byte[] payload)
    {
        return InduLink.Protocols.Modbus.ModbusRtuFrameCodec.AppendCrc(payload);
    }
}
```

</details>

### ComputeCrc · 34

计算指定数据的 Modbus CRC16。

`static ushort ComputeCrc(byte[] bytes, int offset, int count)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusRtuFrame.cs#L61)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `bytes` | `byte[]` | 原始字节，核对字节序 |
| `offset` | `int` | 起始字节索引，从零开始 |
| `count` | `int` | 参与校验的字节数，不含末尾 CRC |

**返回**　返回 `ushort`。

声明或方法体中可见的异常包括 `ArgumentNullException`、`ArgumentOutOfRangeException`。

**直接调用**　`var result = ModbusRtuFrameCodec.ComputeCrc(bytes, offset, count);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusRtuFrameCodecExample34
{
    public static ushort ComputeCrc(
        byte[] bytes,
        int offset,
        int count)
    {
        return InduLink.Protocols.Modbus.ModbusRtuFrameCodec.ComputeCrc(bytes, offset, count);
    }
}
```

</details>

### HasValidCrc · 35

核对完整帧的 CRC，失败时丢弃坏帧。

`static bool HasValidCrc(byte[] frame)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusRtuFrame.cs#L77)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `frame` | `byte[]` | 待处理帧 |

**返回**　返回 `bool`。

**直接调用**　`var result = ModbusRtuFrameCodec.HasValidCrc(frame);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusRtuFrameCodecExample35
{
    public static bool HasValidCrc(
        byte[] frame)
    {
        return InduLink.Protocols.Modbus.ModbusRtuFrameCodec.HasValidCrc(frame);
    }
}
```

</details>

### ParseHex · 36

将十六进制文本转换为字节数组。

`static byte[] ParseHex(string text)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusRtuFrame.cs#L34)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `text` | `string` | 输入文本 |

**返回**　返回 `byte[]`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `FormatException`。

**直接调用**　`var result = ModbusRtuFrameCodec.ParseHex(text);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusRtuFrameCodecExample36
{
    public static byte[] ParseHex(
        string text)
    {
        return InduLink.Protocols.Modbus.ModbusRtuFrameCodec.ParseHex(text);
    }
}
```

</details>

## ModbusRtuFrameEventArgs

命名空间 `InduLink.Protocols.Modbus`。

### ModbusRtuFrameEventArgs 构造函数 · 37

创建 ModbusRtuFrameEventArgs 实例，按下表提供初始化数据。

`ModbusRtuFrameEventArgs(ModbusRtuFrameDirection direction, byte[] frame, bool crcValid)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusRtuFrame.cs#L16)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `direction` | `InduLink.Protocols.Modbus.ModbusRtuFrameDirection` | 报文传输方向 |
| `frame` | `byte[]` | 待处理帧 |
| `crcValid` | `bool` | 校验码是否正确 |

**返回**　返回新建的 `InduLink.Protocols.Modbus.ModbusRtuFrameEventArgs` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new ModbusRtuFrameEventArgs(direction, frame, crcValid);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusRtuFrameEventArgsExample37
{
    public static InduLink.Protocols.Modbus.ModbusRtuFrameEventArgs CreateModbusRtuFrameEventArgs(
        InduLink.Protocols.Modbus.ModbusRtuFrameDirection direction,
        byte[] frame,
        bool crcValid)
    {
        return new InduLink.Protocols.Modbus.ModbusRtuFrameEventArgs(direction, frame, crcValid);
    }
}
```

</details>

## ModbusTcpClient

命名空间 `InduLink.Protocols.Modbus`。

### ModbusTcpClient 构造函数 · 38

用给定参数构造 ModbusTcpClient，调用方负责管理实例的生命周期。

`ModbusTcpClient(ModbusTcpClientOptions options, IInduLinkLogger logger = null, IPollingScheduler pollingScheduler = null, ModbusAddressParser addressParser = null)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusTcpClient.cs#L92)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `options` | `InduLink.Protocols.Modbus.ModbusTcpClientOptions` | Modbus TCP 客户端配置选项，包含设备 ID、主机、端口等设置。 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 可选的工业日志记录器实例。如果为 null，则使用 NullInduLinkLogger。 |
| `pollingScheduler` | `InduLink.Abstractions.IPollingScheduler` | 可选的轮询调度器实例。如果为 null，则创建默认的 PollingScheduler。 |
| `addressParser` | `InduLink.Protocols.Modbus.ModbusAddressParser` | 可选的 Modbus 地址解析器。如果为 null，则使用配置文件的默认解析器。 |

**返回**　返回新建的 `InduLink.Protocols.Modbus.ModbusTcpClient` 实例。

声明或方法体中可见的异常包括 `ArgumentNullException`。

**直接调用**　`var result = new ModbusTcpClient(options, logger, pollingScheduler, addressParser);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusTcpClientExample38
{
    public static InduLink.Protocols.Modbus.ModbusTcpClient CreateModbusTcpClient(
        InduLink.Protocols.Modbus.ModbusTcpClientOptions options,
        InduLink.Diagnostics.IInduLinkLogger logger,
        InduLink.Abstractions.IPollingScheduler pollingScheduler,
        InduLink.Protocols.Modbus.ModbusAddressParser addressParser)
    {
        return new InduLink.Protocols.Modbus.ModbusTcpClient(options, logger, pollingScheduler, addressParser);
    }
}
```

</details>

### Create · 39

使用常用参数快速创建 Modbus TCP 客户端；高级配置仍可使用 Options 构造函数。

`static ModbusTcpClient Create(string host, byte slaveId = 1, int port = 502, string deviceId = null, IModbusDeviceProfile deviceProfile = null, IInduLinkLogger logger = null)` · [源码](../../InduLink.Protocols.Modbus/Modbus/ModbusTcpClient.cs#L63)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `host` | `string` | 目标主机名或 IP |
| `slaveId` | `byte` | 从站编号，须与设备配置一致 |
| `port` | `int` | 服务端口 |
| `deviceId` | `string` | 客户端设备标识，与请求一致 |
| `deviceProfile` | `InduLink.Protocols.Modbus.IModbusDeviceProfile` | 设备地址与寄存器映射规则 |
| `logger` | `InduLink.Diagnostics.IInduLinkLogger` | 接收诊断消息的日志对象 |

**返回**　返回 `InduLink.Protocols.Modbus.ModbusTcpClient`。

**直接调用**　`var result = ModbusTcpClient.Create(host, slaveId, port, deviceId, deviceProfile, logger);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class ModbusTcpClientExample39
{
    public static InduLink.Protocols.Modbus.ModbusTcpClient Create(
        string host,
        byte slaveId,
        int port,
        string deviceId,
        InduLink.Protocols.Modbus.IModbusDeviceProfile deviceProfile,
        InduLink.Diagnostics.IInduLinkLogger logger)
    {
        return InduLink.Protocols.Modbus.ModbusTcpClient.Create(
            host,
            slaveId,
            port,
            deviceId,
            deviceProfile,
            logger);
    }
}
```

</details>
