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

    [Test]
    public async Task RetryLostAcknowledgmentAndStopAfterConfirmation()
    {
        var queue = new ProductionOutbox(_directory);
        queue.Enqueue(EVENT_ID, new InduLinkDataRecord { ValueText = VALUE });
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var sink = new TestSink { OnDuplicate = stop.Cancel };
        var interval = TimeSpan.FromMilliseconds(10);
        var worker = queue.RunDeliveryAsync(sink, interval, error => error is IOException,
            stop.Token);

        Assert.CatchAsync<OperationCanceledException>(() => worker);
        Assert.That(sink.Committed.Count, Is.EqualTo(1));
        Assert.That(await queue.DeliverPendingAsync(sink), Is.Zero);
    }

    [Test]
    public async Task PreservePendingRecordWhenRetryIsDenied()
    {
        var queue = new ProductionOutbox(_directory);
        queue.Enqueue(EVENT_ID, new InduLinkDataRecord { ValueText = VALUE });
        var sink = new TestSink();
        var interval = TimeSpan.FromSeconds(1);
        Assert.ThrowsAsync<IOException>(() =>
            queue.RunDeliveryAsync(sink, interval, _ => false, CancellationToken.None));
        Assert.That(await queue.DeliverPendingAsync(sink), Is.EqualTo(1));
    }

    [Test]
    public void StopOnCorruptFileEvenWhenRetryIsAllowed()
    {
        var queue = new ProductionOutbox(_directory);
        queue.Enqueue(EVENT_ID, new InduLinkDataRecord { ValueText = VALUE });
        var path = Directory.GetFiles(_directory)[0];
        // 模拟掉电后文件截断，避免在无人值守时反复重试坏文件。
        File.WriteAllText(path, string.Empty);
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var sink = new TestSink();
        Assert.ThrowsAsync<System.Text.Json.JsonException>(() =>
            queue.RunDeliveryAsync(sink, TimeSpan.FromSeconds(1), _ => true, stop.Token));
        Assert.That(sink.Committed, Is.Empty);
        Assert.That(File.Exists(path), Is.True);
    }

    [Test]
    public void RejectChangedValueEvenWhenJsonIsValid()
    {
        var queue = new ProductionOutbox(_directory);
        queue.Enqueue(EVENT_ID, new InduLinkDataRecord { ValueText = VALUE });
        var path = Directory.GetFiles(_directory)[0];
        // 等长替换仍是合法 JSON，单靠反序列化发现不了结果变化。
        var original = File.ReadAllText(path);
        File.WriteAllText(path, original.Replace(VALUE, "NG"));
        var sink = new TestSink();
        Assert.ThrowsAsync<InvalidDataException>(() => queue.DeliverPendingAsync(sink));
        Assert.That(sink.Committed, Is.Empty);
        Assert.That(File.Exists(path), Is.True);
    }

    [Test]
    public async Task DeliverLegacyBatchAfterUpgrade()
    {
        var queue = new ProductionOutbox(_directory);
        var records = new[] { new InduLinkDataRecord { ValueText = VALUE } };
        queue.Enqueue(EVENT_ID, records);
        var path = Directory.GetFiles(_directory)[0];
        var legacy = new { EventId = EVENT_ID, Records = records };
        File.WriteAllBytes(path, System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(legacy));

        var recovered = new ProductionOutbox(_directory);
        recovered.Enqueue(EVENT_ID, records);
        var sink = new TestSink();
        Assert.ThrowsAsync<IOException>(() => recovered.DeliverPendingAsync(sink));
        Assert.That(await recovered.DeliverPendingAsync(sink), Is.EqualTo(1));
        Assert.That(sink.Committed[EVENT_ID], Is.EqualTo(VALUE));
    }

    private sealed class TestSink : IProductionSink
    {
        public Action OnDuplicate { get; init; }
        public Dictionary<string, string> Committed { get; } = new();

        public Task SaveOnceAsync(
            string event_id, IReadOnlyList<InduLinkDataRecord> records, CancellationToken token)
        {
            // 模拟第一次提交已落库但确认丢失，第二次按唯一编号返回已有结果。
            if (Committed.TryAdd(event_id, records[0].ValueText))
                throw new IOException("确认丢失");
            OnDuplicate?.Invoke();
            return Task.CompletedTask;
        }
    }
}
