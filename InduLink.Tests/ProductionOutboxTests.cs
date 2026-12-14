using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Storage;
using NUnit.Framework;

namespace InduLink.Tests;

[TestFixture]
public sealed class ProductionOutboxTests
{
    private const string EVENT_ID = "station/part:001";
    private const string VALUE = "OK";
    private string _directory;

    [SetUp]
    public void CreateDirectory()
    {
        _directory = Directory.CreateTempSubdirectory().FullName;
    }

    [TearDown]
    public void RemoveDirectory()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Test]
    public async Task CheckRestartAfterLostAcknowledgment()
    {
        var queue = new ProductionOutbox(_directory);
        var record = new InduLinkDataRecord { ValueText = VALUE };
        queue.Enqueue(EVENT_ID, record);
        queue.Enqueue(EVENT_ID, record);
        record.ValueText = "NG";
        Assert.Throws<InvalidOperationException>(() => queue.Enqueue(EVENT_ID, record));

        var sink = new TestSink();
        Assert.ThrowsAsync<IOException>(() => queue.DeliverPendingAsync(sink));
        var recovered = new ProductionOutbox(_directory);
        Assert.AreEqual(1, await recovered.DeliverPendingAsync(sink));
        Assert.AreEqual(0, await recovered.DeliverPendingAsync(sink));
        Assert.AreEqual(1, sink.Committed.Count);
        Assert.AreEqual(VALUE, sink.Committed[EVENT_ID]);
    }

    [Test]
    public void CheckMissingIdIsRejected()
    {
        var queue = new ProductionOutbox(_directory);
        Assert.Throws<ArgumentException>(() => queue.Enqueue(" ", new InduLinkDataRecord()));
        Assert.IsEmpty(Directory.GetFiles(_directory));
    }

    private sealed class TestSink : IProductionSink
    {
        public Dictionary<string, string> Committed { get; } = new();

        public Task SaveOnceAsync(
            string event_id, IReadOnlyList<InduLinkDataRecord> records, CancellationToken token)
        {
            // 模拟第一次提交已落库但确认丢失，第二次按唯一编号返回已有结果。
            if (Committed.TryAdd(event_id, records[0].ValueText))
                throw new IOException("确认丢失");
            return Task.CompletedTask;
        }
    }
}
