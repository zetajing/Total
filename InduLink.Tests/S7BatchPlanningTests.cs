using InduLink.Abstractions;
using InduLink.Exceptions;
using InduLink.Protocols.S7;
using NUnit.Framework;

namespace InduLink.Tests;

public sealed class S7BatchPlanningTests
{
    private const string HOST = "127.0.0.1";
    private const string DEVICE = "plc";
    private const string LAST_DWORD = "DB1.DBD2147483647";

    [Test]
    public void RejectOverflowBeforeBuildingReadOrWriteGroups()
    {
        using var client = SiemensS7Client.Create1200(HOST, DEVICE);
        var reads = new[] { new ReadRequest(DEVICE, LAST_DWORD, DataType.Float) };
        var writes = new[] { new WriteRequest(DEVICE, LAST_DWORD, DataType.Float, 1f) };

        Assert.Throws<InduLinkAddressParseException>(() =>
            client.PlanRead(reads, BatchReadOptions.Default, client.Capabilities));
        Assert.Throws<InduLinkAddressParseException>(() =>
            client.PlanWrite(writes, BatchWriteOptions.Default, client.Capabilities));
    }

    [Test]
    public void SplitDistantOffsetsWithoutWrappingSpan()
    {
        using var client = SiemensS7Client.Create1200(HOST, DEVICE);
        var reads = new[]
        {
            new ReadRequest(DEVICE, "DB1.DBB2147483647", DataType.Byte),
            new ReadRequest(DEVICE, "DB1.DBB0", DataType.Byte)
        };
        var plan = client.PlanRead(reads, BatchReadOptions.Default, client.Capabilities);
        Assert.That(plan.Groups, Has.Count.EqualTo(reads.Length));
    }

    [Test]
    public void StartNewGroupAtItemLimitOrBlockChange()
    {
        const int MAX_ITEMS = 2;
        using var client = SiemensS7Client.Create1500(HOST, DEVICE);
        var reads = new[]
        {
            new ReadRequest(DEVICE, "DB2.DBB0", DataType.Byte),
            new ReadRequest(DEVICE, "DB1.DBB2", DataType.Byte),
            new ReadRequest(DEVICE, "DB1.DBB1", DataType.Byte),
            new ReadRequest(DEVICE, "DB1.DBB0", DataType.Byte)
        };
        var options = new BatchReadOptions(maxItemsPerBatch: MAX_ITEMS);
        var plan = client.PlanRead(reads, options, client.Capabilities);

        var groups = plan.Groups;
        Assert.That(groups[0].ReadRequests, Has.Count.EqualTo(MAX_ITEMS));
        Assert.That(groups[1].ReadRequests, Has.Count.EqualTo(1));
        Assert.That(groups[2].ReadRequests, Has.Count.EqualTo(1));
        Assert.That(groups[2].StartOffset, Is.Zero);
    }

    [Test]
    public void KeepLongestRangeWhenShorterPointsOverlap()
    {
        const int SPAN_BYTES = 8;
        using var client = SiemensS7Client.Create1200(HOST, DEVICE);
        var reads = new[]
        {
            new ReadRequest(DEVICE, "DB1.DBB8", DataType.Byte),
            new ReadRequest(DEVICE, "DB1.DBW2", DataType.Int16),
            new ReadRequest(DEVICE, "DB1.DBB0", DataType.ByteArray, SPAN_BYTES)
        };

        // 中间的短变量不能缩小前一个数组已经覆盖的范围。
        var options = new BatchReadOptions(maxAddressSpan: SPAN_BYTES);
        var plan = client.PlanRead(reads, options, client.Capabilities);
        Assert.That(plan.Groups[0].EndOffset, Is.EqualTo(SPAN_BYTES - 1));
        Assert.That(plan.Groups[1].StartOffset, Is.EqualTo(SPAN_BYTES));
    }
}
