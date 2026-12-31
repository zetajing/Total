using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Runtime.Configuration;
using InduLink.Runtime.Polling;
using InduLink.Runtime;
using InduLink.Storage;
using NUnit.Framework;

namespace InduLink.Tests
{
    [TestFixture]
    public sealed class RuntimeAndStorageTests
    {
        [Test]
        public void PollingScheduler_RejectsMismatchedDeviceAndConflictingClient()
        {
            using (var scheduler = new PollingScheduler())
            using (var first = new FakeClient("device"))
            using (var second = new FakeClient("device"))
            {
                var mismatch = Request("sub-0", "other");
                Assert.ThrowsAsync<ArgumentException>(() => scheduler.SubscribeAsync(first, mismatch, null, CancellationToken.None));

                scheduler.SubscribeAsync(first, Request("sub-1", "device"), null, CancellationToken.None).GetAwaiter().GetResult();
                Assert.ThrowsAsync<InvalidOperationException>(() =>
                    scheduler.SubscribeAsync(second, Request("sub-2", "device"), null, CancellationToken.None));
            }
        }

        [Test]
        public async Task PollingScheduler_IsolatesCallbackFailuresAndMergesDuplicateReads()
        {
            using (var scheduler = new PollingScheduler())
            using (var client = new FakeClient("device"))
            {
                var received = new TaskCompletionSource<bool>();
                await scheduler.SubscribeAsync(client, Request("throws", "device"), (sender, args) =>
                {
                    throw new InvalidOperationException("callback failure");
                }, CancellationToken.None);
                await scheduler.SubscribeAsync(client, Request("works", "device"), (sender, args) =>
                {
                    received.TrySetResult(true);
                }, CancellationToken.None);

                var completed = await Task.WhenAny(received.Task, Task.Delay(2000));
                Assert.AreSame(received.Task, completed);
                Assert.That(client.LastBatchSize, Is.EqualTo(1), "相同点位应合并成一次批量读取。");
            }
        }

        [Test]
        public void PollingScheduler_HonorsCancellationAndDispose()
        {
            var scheduler = new PollingScheduler();
            using (var client = new FakeClient("device"))
            using (var source = new CancellationTokenSource())
            {
                source.Cancel();
                Assert.ThrowsAsync<OperationCanceledException>(() =>
                    scheduler.SubscribeAsync(client, Request("cancelled", "device"), null, source.Token));
                scheduler.Dispose();
                Assert.ThrowsAsync<ObjectDisposedException>(() =>
                    scheduler.SubscribeAsync(client, Request("disposed", "device"), null, CancellationToken.None));
            }
        }

        [Test]
        public void DeviceHost_SkipsDisabledDevicesAndRejectsInvalidPointFiles()
        {
            var disabled = new InduLinkSdkConfig
            {
                Devices = new List<InduLinkDeviceConfig>
                {
                    Device("disabled", false, "missing.json"),
                },
            };
            using (var host = new InduLinkDeviceHost(disabled, Path.GetTempPath(), item => new FakeClient(item.EffectiveDeviceId)))
                Assert.That(host.Devices, Is.Empty);

            var enabled = new InduLinkSdkConfig { Devices = new List<InduLinkDeviceConfig> { Device("enabled", true, "missing.json") } };
            Assert.Throws<FileNotFoundException>(() =>
                new InduLinkDeviceHost(enabled, Path.GetTempPath(), item => new FakeClient(item.EffectiveDeviceId)));
        }

        [Test]
        public async Task DeviceHost_ReconnectsAfterSubscriptionFailureAndStopsCleanly()
        {
            var directory = Path.Combine(Path.GetTempPath(), "InduLink.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                File.WriteAllText(Path.Combine(directory, "points.json"),
                    "{\"tags\":[{\"name\":\"Value\",\"address\":\"D0\",\"type\":\"Int16\"}]}");
                var config = new InduLinkSdkConfig
                {
                    Devices = new List<InduLinkDeviceConfig>
                    {
                        Device("device", true, "points.json"),
                    },
                };
                config.Devices[0].Runtime.ReconnectDelayMilliseconds = 20;
                var client = new FakeClient("device") { SubscribeFailuresRemaining = 1 };
                using (var host = new InduLinkDeviceHost(config, directory, item => client))
                {
                    await host.StartAsync(CancellationToken.None);
                    var timeout = DateTime.UtcNow.AddSeconds(2);
                    while (client.SubscribeCalls < 2 && DateTime.UtcNow < timeout) await Task.Delay(20);
                    Assert.That(client.SubscribeCalls, Is.GreaterThanOrEqualTo(2));
                    Assert.That(client.ConnectCalls, Is.GreaterThanOrEqualTo(2));
                    await host.StopAsync(CancellationToken.None);
                    Assert.IsFalse(client.IsConnected);
                    Assert.AreEqual(1, client.UnsubscribeCalls);
                }

                Assert.Throws<InvalidOperationException>(() =>
                    new InduLinkDeviceHost(config, directory, item => throw new InvalidOperationException("provider failed")));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public async Task CheckAnonymousWriteIsNotReplayed()
        {
            var store = new FakeStore { FailuresRemaining = 1 };
            using (var recorder = new BufferedInduLinkDataRecorder(store,
                new BufferedDataRecorderOptions { BatchSize = 10, QueueCapacity = 2 }))
            {
                await recorder.StartAsync(CancellationToken.None);
                Assert.IsTrue(recorder.TryRecord(ProtocolKind.ModbusTcp, "device", new[] { GoodValue("D0", 7) }));
                await recorder.StopAsync(CancellationToken.None);
                var snapshot = recorder.GetSnapshot();
                Assert.AreEqual(1, store.WriteCalls);
                Assert.AreEqual(1, snapshot.UnconfirmedRecordCount);
                Assert.AreEqual(0, snapshot.WrittenRecordCount);
                Assert.AreEqual(1, snapshot.WriteFailureCount);
                Assert.AreEqual(0, snapshot.DroppedRecordCount);
            }
        }

        [Test]
        public async Task BufferedRecorder_UsesBoundedQueueAndCallerCancellationOnlyCancelsWaiting()
        {
            var store = new FakeStore { BlockWrites = true };
            using (var recorder = new BufferedInduLinkDataRecorder(store,
                new BufferedDataRecorderOptions { BatchSize = 1, QueueCapacity = 1 }))
            {
                await recorder.StartAsync(CancellationToken.None);
                Assert.IsTrue(recorder.TryRecord(ProtocolKind.ModbusTcp, "device", new[] { GoodValue("D0", 1) }));
                await Task.WhenAny(store.WriteStarted.Task, Task.Delay(2000));
                Assert.IsTrue(store.WriteStarted.Task.IsCompleted);
                Assert.IsTrue(recorder.TryRecord(ProtocolKind.ModbusTcp, "device", new[] { GoodValue("D1", 2) }));
                Assert.IsFalse(recorder.TryRecord(ProtocolKind.ModbusTcp, "device", new[] { GoodValue("D2", 3) }));

                using (var cancelled = new CancellationTokenSource())
                {
                    cancelled.Cancel();
                    try
                    {
                        await recorder.StopAsync(cancelled.Token);
                        Assert.Fail("预取消令牌应取消本次 StopAsync 等待。");
                    }
                    catch (OperationCanceledException)
                    {
                    }
                }

                store.ReleaseWrites.TrySetResult(true);
                await recorder.StopAsync(CancellationToken.None);
                var snapshot = recorder.GetSnapshot();
                Assert.AreEqual(2, snapshot.AcceptedRecordCount);
                Assert.AreEqual(2, snapshot.WrittenRecordCount);
                Assert.AreEqual(1, snapshot.DroppedRecordCount);
            }
        }

        private static SubscriptionRequest Request(string key, string deviceId)
        {
            return new SubscriptionRequest(key, deviceId,
                new[] { new ReadRequest(deviceId, "D0", DataType.Int16, 1) },
                TimeSpan.FromMilliseconds(100), false);
        }

        private static InduLinkDeviceConfig Device(string name, bool enabled, string pointsFile)
        {
            return new InduLinkDeviceConfig
            {
                Name = name,
                DeviceId = name,
                Protocol = "modbus-tcp",
                Enabled = enabled,
                PointsFile = pointsFile,
                Runtime = new InduLinkDeviceRuntimeOptions(),
            };
        }

        private static DataValue GoodValue(string address, object value)
        {
            return new DataValue(address, DataType.Int16, value, null, QualityStatus.Good, DateTimeOffset.UtcNow, null);
        }

        [Test]
        public async Task CheckSequenceStopsAfterUnknownOutcome()
        {
            const string DEVICE = "test";
            const string FAULT = "D1";
            var client = new FakeClient(DEVICE) { FailedAddress = FAULT };
            var requests = new[]
            {
                new WriteRequest(DEVICE, "D0", DataType.Int16, 1),
                new WriteRequest(DEVICE, FAULT, DataType.Int16, 1),
                new WriteRequest(DEVICE, "D2", DataType.Int16, 1)
            };
            var results = await client.WriteWithResultsAsync(requests);
            Assert.AreEqual(WriteStatus.Succeeded, results[0].Status);
            Assert.AreEqual(WriteStatus.Unknown, results[1].Status);
            Assert.AreEqual(WriteStatus.NotExecuted, results[2].Status);
            Assert.AreEqual(2, client.WriteCalls);
        }

        private sealed class FakeClient : IInduLinkClient
        {
            public FakeClient(string deviceId) { DeviceId = deviceId; }
            public string DeviceId { get; private set; }
            public ProtocolKind Kind { get { return ProtocolKind.ModbusTcp; } }
            public bool IsConnected { get; private set; }
            public int LastBatchSize { get; private set; }
            public int ConnectCalls { get; private set; }
            public int SubscribeCalls { get; private set; }
            public int UnsubscribeCalls { get; private set; }
            public int SubscribeFailuresRemaining { get; set; }
            public Task ConnectAsync(CancellationToken token) { ConnectCalls++; IsConnected = true; return Task.CompletedTask; }
            public Task DisconnectAsync(CancellationToken token) { IsConnected = false; return Task.CompletedTask; }
            public Task<DataValue> ReadAsync(ReadRequest request, CancellationToken token) { return Task.FromResult(GoodValue(request.Address, 1)); }
            public Task<BatchReadResult> ReadManyAsync(IReadOnlyCollection<ReadRequest> requests, CancellationToken token)
            {
                LastBatchSize = requests.Count;
                return Task.FromResult(new BatchReadResult(requests.Select(item => GoodValue(item.Address, 1)).ToArray()));
            }
            public string FailedAddress { get; set; }
            public int WriteCalls { get; private set; }

            public Task WriteAsync(WriteRequest request, CancellationToken token)
            {
                WriteCalls++;
                if (request.Address == FailedAddress)
                    throw new IOException("模拟写入后连接中断");
                return Task.CompletedTask;
            }
            public Task WriteManyAsync(IReadOnlyCollection<WriteRequest> requests, CancellationToken token) { return Task.CompletedTask; }
            public Task<string> SubscribeAsync(SubscriptionRequest request, EventHandler<SubscriptionEvent> handler, CancellationToken token)
            {
                SubscribeCalls++;
                if (SubscribeFailuresRemaining-- > 0) throw new IOException("temporary subscription failure");
                return Task.FromResult(request.SubscriptionKey);
            }
            public Task UnsubscribeAsync(string subscriptionId, CancellationToken token) { UnsubscribeCalls++; return Task.CompletedTask; }
            public HealthSnapshot GetHealth() { return new HealthSnapshot(IsConnected ? ConnectionStatus.Connected : ConnectionStatus.Disconnected, null, 0, null); }
            public void Dispose() { }
        }

        [Test]
        public async Task RecorderCountsSplitRemainderAndLimitsConcurrentProducers()
        {
            var store = new FakeStore { BlockWrites = true };
            using var recorder = new BufferedInduLinkDataRecorder(store,
                new BufferedDataRecorderOptions { BatchSize = 2, QueueCapacity = 20, MaxQueuedRecords = 5 });
            await recorder.StartAsync(CancellationToken.None);
            var value = GoodValue("D0", 1);
            bool Record(int size) => recorder.TryRecord(ProtocolKind.ModbusTcp, "device",
                Enumerable.Repeat(value, size).ToArray());
            try
            {
                Assert.IsFalse(Record(6));
                Assert.IsTrue(Record(5));
                await store.WriteStarted.Task.WaitAsync(TimeSpan.FromSeconds(3));
                Assert.AreEqual(3, recorder.GetSnapshot().QueuedRecordCount);
                var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Task.Run(() => Record(1))));
                Assert.AreEqual(2, results.Count(accepted => accepted));
                Assert.AreEqual(5, recorder.GetSnapshot().QueuedRecordCount);
            }
            finally { store.ReleaseWrites.TrySetResult(true); }
            await recorder.StopAsync(CancellationToken.None);
            var snapshot = recorder.GetSnapshot();
            Assert.AreEqual(0, snapshot.QueuedRecordCount);
            Assert.AreEqual(7, snapshot.WrittenRecordCount);
            Assert.AreEqual(14, snapshot.DroppedRecordCount);
        }

        [Test]
        public async Task RecorderSplitsOversizedAndMergedBatchesInOrder()
        {
            var store = new FakeStore { BlockWrites = true };
            using var recorder = new BufferedInduLinkDataRecorder(store,
                new BufferedDataRecorderOptions { BatchSize = 100 });
            await recorder.StartAsync(CancellationToken.None);
            var values = Enumerable.Range(0, 450).Select(i => GoodValue("D" + i, i)).ToArray();
            try
            {
                Assert.IsTrue(recorder.TryRecord(ProtocolKind.ModbusTcp, "device", values[..100]));
                await store.WriteStarted.Task.WaitAsync(TimeSpan.FromSeconds(3));
                Assert.IsTrue(recorder.TryRecord(ProtocolKind.ModbusTcp, "device", values[100..160]));
                Assert.IsTrue(recorder.TryRecord(ProtocolKind.ModbusTcp, "device", values[160..]));
            }
            finally { store.ReleaseWrites.TrySetResult(true); }

            await recorder.StopAsync(CancellationToken.None);
            CollectionAssert.AreEqual(new[] { 100, 100, 100, 100, 50 }, store.Batches.Select(b => b.Count));
            CollectionAssert.AreEqual(values.Select(v => v.Address), store.Batches.SelectMany(b => b).Select(r => r.Address));
            Assert.AreEqual(values.Length, recorder.GetSnapshot().WrittenRecordCount);
        }

        [Test]
        public async Task CheckRecorderContinuesAfterDriverCancellation()
        {
            const string DEVICE = "device";
            var store = new FakeStore { BlockWrites = true };
            using var recorder = new BufferedInduLinkDataRecorder(store);
            await recorder.StartAsync(CancellationToken.None);
            var values = new[] { GoodValue("D0", 1) };
            Assert.IsTrue(recorder.TryRecord(ProtocolKind.ModbusTcp, DEVICE, values));
            await store.WriteStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

            // 首批驱动取消后允许下一次写入，排空队列可避免依赖固定延时。
            store.BlockWrites = false;
            store.ReleaseWrites.SetCanceled();
            Assert.IsTrue(recorder.TryRecord(ProtocolKind.ModbusTcp, DEVICE, values));
            await recorder.StopAsync(CancellationToken.None);
            var snapshot = recorder.GetSnapshot();
            Assert.AreEqual(2, store.WriteCalls);
            Assert.AreEqual(1, snapshot.UnconfirmedRecordCount);
            Assert.AreEqual(1, snapshot.WrittenRecordCount);
            Assert.AreEqual(1, snapshot.WriteFailureCount);
            Assert.AreEqual(0, snapshot.DroppedRecordCount);
        }

        private sealed class FakeStore : IInduLinkDataStore
        {
            public int FailuresRemaining { get; set; }
            public int WriteCalls { get; private set; }
            public List<IReadOnlyCollection<InduLinkDataRecord>> Batches { get; } = new();
            public bool BlockWrites { get; set; }
            public TaskCompletionSource<bool> WriteStarted { get; } =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            public TaskCompletionSource<bool> ReleaseWrites { get; } =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            public Task InitializeAsync(CancellationToken token) { return Task.CompletedTask; }
            public async Task WriteAsync(IReadOnlyCollection<InduLinkDataRecord> records, CancellationToken token)
            {
                WriteCalls++;
                Batches.Add(records);
                if (FailuresRemaining-- > 0) throw new IOException("temporary failure");
                var is_blocked = BlockWrites;
                WriteStarted.TrySetResult(true);
                if (is_blocked) await ReleaseWrites.Task;
            }
            public Task<IReadOnlyList<InduLinkDataRecord>> QueryAsync(HistoryQueryFilter filter, CancellationToken token)
            {
                return Task.FromResult((IReadOnlyList<InduLinkDataRecord>)new InduLinkDataRecord[0]);
            }
            public Task<int> DeleteAsync(HistoryQueryFilter filter, CancellationToken token) { return Task.FromResult(0); }
            public void Dispose() { }
        }
    }
}
