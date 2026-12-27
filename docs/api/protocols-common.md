# InduLink.Protocols.Common 方法参考

[十批手册目录](README.md) · [完整程序与调用环境](../protocol-console.md#modbus-tcp) · [异常处理](troubleshooting.md)

引用 `InduLink.Protocols.Common`。下面按声明类型列出 12 个公开方法和构造函数，重载分别展示。继承的操作见[公共客户端](core.md#indulinkclientbase)和[快捷方法](core.md#indulinkclientquickextensions)。

先引入所在命名空间。直接调用行使用参数表里的变量和已有实例 target，泛型 T 换成对应类型。展开代码可复制到单独的 .cs 文件，按示例方法签名传入实参。示例显式传入可选参数，直接调用 SDK 时可按签名省略。

- [RegisterValueCodec](#registervaluecodec) · 10 项
- [TextValueCodec](#textvaluecodec) · 2 项

## RegisterValueCodec

命名空间 `InduLink.Protocols.Common`。

### EncodeBits · 1

将写入请求中的值编码为布尔数组。支持 bool[]、IEnumerable 和可转换为布尔值的单一值。

`static bool[] EncodeBits(WriteRequest request)` · [源码](../../InduLink.Protocols.Common/Common/RegisterValueCodec.cs#L181)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.WriteRequest` | 写入请求，包含要写入的值。 |

**返回**　编码后的布尔值数组。

**直接调用**　`var result = RegisterValueCodec.EncodeBits(request);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RegisterValueCodecExample1
{
    public static bool[] EncodeBits(
        InduLink.Abstractions.WriteRequest request)
    {
        return InduLink.Protocols.Common.RegisterValueCodec.EncodeBits(request);
    }
}
```

</details>

### EncodeBytes · 2

将写入请求中的值编码为字节数组。根据请求中指定的数据类型，将值转换为适合 Modbus 传输的字节表示。 多字节数值在编码时会转换为大端序（网络字节序）。对于字符串和字节数组类型，会根据寄存器长度自动填充或截断。

`static byte[] EncodeBytes(WriteRequest request)` · [源码](../../InduLink.Protocols.Common/Common/RegisterValueCodec.cs#L203)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.WriteRequest` | 写入请求，包含要写入的地址、数据类型和值。 |

**返回**　编码后的字节数组，可直接用于 Modbus 写入操作。

声明或方法体中可见的异常包括 `InduLinkDataConversionException`。

**直接调用**　`var result = RegisterValueCodec.EncodeBytes(request);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RegisterValueCodecExample2
{
    public static byte[] EncodeBytes(
        InduLink.Abstractions.WriteRequest request)
    {
        return InduLink.Protocols.Common.RegisterValueCodec.EncodeBytes(request);
    }
}
```

</details>

### EncodeRegisters · 3

将写入请求编码为 Modbus 寄存器数组。先通过 WriteRequest) 将值编码为字节数组，再转换为寄存器数组。

`static ushort[] EncodeRegisters(WriteRequest request)` · [源码](../../InduLink.Protocols.Common/Common/RegisterValueCodec.cs#L171)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.WriteRequest` | 写入请求，包含要写入的地址、数据类型和值。 |

**返回**　编码后的 16 位寄存器数组，可直接用于 Modbus 写入操作。

**直接调用**　`var result = RegisterValueCodec.EncodeRegisters(request);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RegisterValueCodecExample3
{
    public static ushort[] EncodeRegisters(
        InduLink.Abstractions.WriteRequest request)
    {
        return InduLink.Protocols.Common.RegisterValueCodec.EncodeRegisters(request);
    }
}
```

</details>

### GetBytesFromRegisters · 4

将 Modbus 寄存器数组转换为字节数组。每个 16 位寄存器按大端序（高字节在前）拆分为两个字节。

`static byte[] GetBytesFromRegisters(ushort[] registers)` · [源码](../../InduLink.Protocols.Common/Common/RegisterValueCodec.cs#L55)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `registers` | `ushort[]` | 要转换的 16 位寄存器数组。 |

**返回**　转换后的字节数组，长度为寄存器数量的两倍。

**直接调用**　`var result = RegisterValueCodec.GetBytesFromRegisters(registers);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RegisterValueCodecExample4
{
    public static byte[] GetBytesFromRegisters(
        ushort[] registers)
    {
        return InduLink.Protocols.Common.RegisterValueCodec.GetBytesFromRegisters(registers);
    }
}
```

</details>

### GetRegistersFromBytes · 5

将字节数组转换为 Modbus 寄存器数组。每两个字节按大端序组合为一个 16 位寄存器。 如果字节数为奇数，则在末尾补一个零字节。

`static ushort[] GetRegistersFromBytes(byte[] bytes)` · [源码](../../InduLink.Protocols.Common/Common/RegisterValueCodec.cs#L72)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `bytes` | `byte[]` | 要转换的字节数组。长度为奇数时自动填充零字节。 |

**返回**　转换后的 16 位寄存器数组。

**直接调用**　`var result = RegisterValueCodec.GetRegistersFromBytes(bytes);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RegisterValueCodecExample5
{
    public static ushort[] GetRegistersFromBytes(
        byte[] bytes)
    {
        return InduLink.Protocols.Common.RegisterValueCodec.GetRegistersFromBytes(bytes);
    }
}
```

</details>

### GetRequiredRegisterLength · 6

获取指定数据类型在 Modbus 寄存器中所需要的长度（以 16 位寄存器为单位）。 对于 String 和 ByteArray 类型，需要提供具体的值以计算长度。

`static ushort GetRequiredRegisterLength(DataType dataType, object value = null)` · [源码](../../InduLink.Protocols.Common/Common/RegisterValueCodec.cs#L24)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `dataType` | `InduLink.Abstractions.DataType` | 要查询的数据类型。 |
| `value` | `object` | 可选的数值，用于计算可变长度类型（如字符串和字节数组）所需的寄存器长度。 |

**返回**　所需的 16 位寄存器数量。

声明或方法体中可见的异常包括 `InduLinkDataConversionException`。

**直接调用**　`var result = RegisterValueCodec.GetRequiredRegisterLength(dataType, value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RegisterValueCodecExample6
{
    public static ushort GetRequiredRegisterLength(
        InduLink.Abstractions.DataType dataType,
        object value)
    {
        return InduLink.Protocols.Common.RegisterValueCodec.GetRequiredRegisterLength(dataType, value);
    }
}
```

</details>

### PackBits · 7

将布尔值数组打包为字节数组。每个字节的 8 个位依次对应 8 个布尔值， 第 0 位对应第一个布尔值，依此类推。打包结果长度为 (n + 7) / 8 字节。

`static byte[] PackBits(bool[] values)` · [源码](../../InduLink.Protocols.Common/Common/RegisterValueCodec.cs#L238)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `values` | `bool[]` | 要打包的布尔值数组。 |

**返回**　打包后的字节数组。

**直接调用**　`var result = RegisterValueCodec.PackBits(values);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RegisterValueCodecExample7
{
    public static byte[] PackBits(
        bool[] values)
    {
        return InduLink.Protocols.Common.RegisterValueCodec.PackBits(values);
    }
}
```

</details>

### ToDataValue · 8

将布尔值数组转换为 DataValue 对象。如果请求长度大于 1，则返回整个布尔数组； 否则返回单个布尔值。同时使用 Boolean[]) 方法将布尔数组打包为字节数组。

`static DataValue ToDataValue(ReadRequest request, bool[] values)` · [源码](../../InduLink.Protocols.Common/Common/RegisterValueCodec.cs#L108)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.ReadRequest` | 读取请求，包含要读取的地址、数据类型和长度信息。 |
| `values` | `bool[]` | 从设备读取的布尔值数组。 |

**返回**　包含解析后的布尔值的 DataValue 对象。

**直接调用**　`var result = RegisterValueCodec.ToDataValue(request, values);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RegisterValueCodecExample8
{
    public static InduLink.Abstractions.DataValue ToDataValue(
        InduLink.Abstractions.ReadRequest request,
        bool[] values)
    {
        return InduLink.Protocols.Common.RegisterValueCodec.ToDataValue(request, values);
    }
}
```

</details>

### ToDataValue · 9

将字节数组转换为 DataValue 对象。根据读取请求中指定的数据类型， 将字节数组解析为相应的 .NET 类型（如 Int16、Int32、Single、字符串等）。 多字节数值在解析前会从小端序转换为主机字节序。

`static DataValue ToDataValue(ReadRequest request, byte[] bytes)` · [源码](../../InduLink.Protocols.Common/Common/RegisterValueCodec.cs#L123)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.ReadRequest` | 读取请求，包含要读取的地址、数据类型和长度信息。 |
| `bytes` | `byte[]` | 从设备读取的原始字节数组。 |

**返回**　包含按指定数据类型解析后的值的 DataValue 对象。

声明或方法体中可见的异常包括 `InduLinkDataConversionException`。

**直接调用**　`var result = RegisterValueCodec.ToDataValue(request, bytes);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RegisterValueCodecExample9
{
    public static InduLink.Abstractions.DataValue ToDataValue(
        InduLink.Abstractions.ReadRequest request,
        byte[] bytes)
    {
        return InduLink.Protocols.Common.RegisterValueCodec.ToDataValue(request, bytes);
    }
}
```

</details>

### ToDataValue · 10

将寄存器数组转换为 DataValue 对象。先将寄存器转换为字节数组，再根据读取请求的数据类型进行解析。

`static DataValue ToDataValue(ReadRequest request, ushort[] registers)` · [源码](../../InduLink.Protocols.Common/Common/RegisterValueCodec.cs#L95)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `request` | `InduLink.Abstractions.ReadRequest` | 读取请求，包含要读取的地址、数据类型和长度信息。 |
| `registers` | `ushort[]` | 从设备读取的 16 位寄存器数组。 |

**返回**　包含解析后的值的 DataValue 对象。

**直接调用**　`var result = RegisterValueCodec.ToDataValue(request, registers);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class RegisterValueCodecExample10
{
    public static InduLink.Abstractions.DataValue ToDataValue(
        InduLink.Abstractions.ReadRequest request,
        ushort[] registers)
    {
        return InduLink.Protocols.Common.RegisterValueCodec.ToDataValue(request, registers);
    }
}
```

</details>

## TextValueCodec

命名空间 `InduLink.Protocols.Common`。

### Decode · 11

按声明类型解码原始内容。

`static object Decode(DataType type, byte[] bytes)` · [源码](../../InduLink.Protocols.Common/Common/TextValueCodec.cs#L31)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `type` | `InduLink.Abstractions.DataType` | 目标类型 |
| `bytes` | `byte[]` | 原始字节，核对字节序 |

**返回**　返回 `object`。

**注意**　输入格式不符时先检查原始格式、类型和长度，避免无间隔重试。

声明或方法体中可见的异常包括 `NotSupportedException`、`InduLinkDataConversionException`。

**直接调用**　`var result = TextValueCodec.Decode(type, bytes);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TextValueCodecExample11
{
    public static object Decode(
        InduLink.Abstractions.DataType type,
        byte[] bytes)
    {
        return InduLink.Protocols.Common.TextValueCodec.Decode(type, bytes);
    }
}
```

</details>

### Encode · 12

将业务值编码为传输格式。

`static byte[] Encode(DataType type, object value)` · [源码](../../InduLink.Protocols.Common/Common/TextValueCodec.cs#L12)

| 参数 | 类型 | 用法 |
| --- | --- | --- |
| `type` | `InduLink.Abstractions.DataType` | 目标类型 |
| `value` | `object` | 与声明类型匹配的值 |

**返回**　返回 `byte[]`。

声明或方法体中可见的异常包括 `ArgumentNullException`、`InduLinkDataConversionException`。

**直接调用**　`var result = TextValueCodec.Encode(type, value);`

<details>
<summary>展开可独立编译的 C# 调用示例</summary>

```csharp
public static class TextValueCodecExample12
{
    public static byte[] Encode(
        InduLink.Abstractions.DataType type,
        object value)
    {
        return InduLink.Protocols.Common.TextValueCodec.Encode(type, value);
    }
}
```

</details>
