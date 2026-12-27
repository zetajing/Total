using System;
using System.IO;
using InduLink.Protocols.Modbus;
using NUnit.Framework;

namespace InduLink.Tests;

public sealed class ModbusRtuResponseTests
{
    private const int CRC_BYTES = 2;
    private const int WRITE_ECHO_BYTES = 4;
    private const byte PAYLOAD_BYTES = 8;
    private const byte UNKNOWN_FUNCTION = 0x7F;

    [TestCase(0x01)]
    [TestCase(0x02)]
    [TestCase(0x03)]
    [TestCase(0x04)]
    public void ConsumeCountOnlyOnceForReads(byte function)
    {
        int calls = 0;
        var remaining = ModbusRtuClient.ReadResponseLength(function, () =>
        {
            calls++;
            return PAYLOAD_BYTES;
        });
        Assert.That(calls, Is.EqualTo(1));
        Assert.That(remaining, Is.EqualTo(PAYLOAD_BYTES + CRC_BYTES));
    }

    [TestCase(0x05)]
    [TestCase(0x06)]
    [TestCase(0x0F)]
    [TestCase(0x10)]
    public void KeepWriteEchoIntact(byte function)
    {
        var remaining = ModbusRtuClient.ReadResponseLength(function, RejectCountRead);
        Assert.That(remaining, Is.EqualTo(WRITE_ECHO_BYTES + CRC_BYTES));
    }

    [TestCase(0x83)]
    [TestCase(0x90)]
    public void ReadOnlyErrorCodeAndCrcForException(byte function)
    {
        var remaining = ModbusRtuClient.ReadResponseLength(function, RejectCountRead);
        Assert.That(remaining, Is.EqualTo(1 + CRC_BYTES));
    }

    [Test]
    public void RejectUnknownFunctionBeforeReadingMoreBytes()
    {
        Assert.Throws<InvalidDataException>(() =>
            ModbusRtuClient.ReadResponseLength(UNKNOWN_FUNCTION, RejectCountRead));
    }

    private static byte RejectCountRead()
    {
        // 误读会使整帧错位，不能用默认值掩盖多余的串口读取。
        throw new InvalidOperationException("Unexpected byte-count read.");
    }
}
