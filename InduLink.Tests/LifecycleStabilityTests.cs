using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Runtime;
using InduLink.Runtime.Configuration;
using InduLink.Storage;
using NUnit.Framework;

namespace InduLink.Tests
{
    [TestFixture]
    public sealed partial class LifecycleStabilityTests
    {
        [Test]
        public async Task DeviceHost_CancelledStartRollsBackAndCanStartAgain()
        {
            var directory = CreatePointDirectory();
            try
            {
                var first = new LifecycleClient("first");
                var second = new LifecycleClient("second") { BlockConnect = true };
                var config = Config(Device("first"), Device("second"));

                using (var host = new InduLinkDeviceHost(
                    config,
                    directory,
                    device => device.Name == "first" ? first : second))
                using (var cancellation = new CancellationTokenSource())
                {
                    var start = host.StartAsync(cancellation.Token);
                    Assert.AreSame(second.ConnectEntered.Task, await Task.WhenAny(second.ConnectEntered.Task, Task.Delay(2000)));
                    cancellation.Cancel();
                    try
                    {
                        await start;
                        Assert.Fail("取消启动后应抛出取消异常。");
                    }
                    catch (OperationCanceledException)
                    {
                    }

                    Assert.IsFalse(first.IsConnected, "已经启动的设备必须在启动回滚时断开。");
                    Assert.IsFalse(host.Get("first").IsStarted);
                    Assert.IsFalse(host.Get("second").IsStarted);

                    second.BlockConnect = false;
                    await host.StartAsync(CancellationToken.None);
                    Assert.IsTrue(first.IsConnected);
                    Assert.IsTrue(second.IsConnected);
                    await host.StopAsync(CancellationToken.None);
                    Assert.IsFalse(first.IsConnected);
                    Assert.IsFalse(second.IsConnected);
                }
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public async Task DeviceHost_FailedStopCanBeRetriedWithoutLosingSubscriptionId()
        {
            var directory = CreatePointDirectory();
            try
            {
                var client = new LifecycleClient("device") { UnsubscribeFailuresRemaining = 1 };
                using (var host = new InduLinkDeviceHost(Config(Device("device")), directory, _ => client))
                {
                    await host.StartAsync(CancellationToken.None);
                    Assert.ThrowsAsync<AggregateException>(() => host.StopAsync(CancellationToken.None));
                    Assert.IsTrue(host.Get("device").IsStarted);

                    await host.StopAsync(CancellationToken.None);
                    Assert.AreEqual(2, client.UnsubscribeCalls);
                    Assert.IsFalse(client.IsConnected);
                    Assert.IsFalse(host.Get("device").IsStarted);
                }
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void DeviceHost_ConstructorDisposesClientsCreatedBeforeLaterFailure()
        {
            var directory = CreatePointDirectory();
            try
            {
                var first = new LifecycleClient("first");
                Assert.Throws<InvalidOperationException>(() => new InduLinkDeviceHost(
                    Config(Device("first"), Device("second")),
                    directory,
                    device => device.Name == "first"
                        ? first
                        : throw new InvalidOperationException("provider failed")));
                Assert.IsTrue(first.Disposed);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public async Task DeviceHost_DisposeAsyncStopsAndDisposesClients()
        {
            var directory = CreatePointDirectory();
            try
            {
                var client = new LifecycleClient("device");
                var host = new InduLinkDeviceHost(Config(Device("device")), directory, _ => client);

                await host.StartAsync(CancellationToken.None);
                await host.DisposeAsync();

                Assert.IsFalse(client.IsConnected);
                Assert.IsTrue(client.Disposed);
                Assert.AreEqual(1, client.UnsubscribeCalls);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public async Task Connection_DefaultDisposeAsyncFallsBackToDispose()
        {
            var client = new LifecycleClient("default-async-dispose");

            await ((IAsyncDisposable)client).DisposeAsync();

            Assert.IsTrue(client.Disposed);
        }

        [Test]
        public async Task BufferedRecorder_SerializesStartAndStopAndRejectsRestart()
        {
            var store = new LifecycleStore { BlockInitialize = true };
            using (var recorder = new BufferedInduLinkDataRecorder(store))
            {
                var start = recorder.StartAsync(CancellationToken.None);
                Assert.AreSame(store.InitializeEntered.Task, await Task.WhenAny(store.InitializeEntered.Task, Task.Delay(2000)));
                Assert.IsFalse(recorder.TryRecord(ProtocolKind.ModbusTcp, "device", new[] { GoodValue() }));

                var stop = recorder.StopAsync(CancellationToken.None);
                store.ReleaseInitialize.TrySetResult(true);
                await start;
                await stop;

                Assert.IsFalse(recorder.GetSnapshot().IsRunning);
                Assert.ThrowsAsync<InvalidOperationException>(() => recorder.StartAsync(CancellationToken.None));
            }
        }

        [Test]
        public async Task BufferedRecorder_ConcurrentProducersDoNotThrowWhileStopping()
        {
            var failures = new List<Exception>();
            var failureSync = new object();
            using (var recorder = new BufferedInduLinkDataRecorder(
                new LifecycleStore(),
                new BufferedDataRecorderOptions { BatchSize = 10, QueueCapacity = 32 }))
            {
                await recorder.StartAsync(CancellationToken.None);
                var producers = Enumerable.Range(0, 8).Select(worker => Task.Run(() =>
                {
                    try
                    {
                        for (var i = 0; i < 2000; i++)
                            recorder.TryRecord(ProtocolKind.ModbusTcp, "device", new[] { GoodValue() });
                    }
                    catch (Exception ex)
                    {
                        lock (failureSync) failures.Add(ex);
                    }
                })).ToArray();

                await Task.Delay(10);
                await recorder.StopAsync(CancellationToken.None);
                await Task.WhenAll(producers);

                Assert.That(failures, Is.Empty);
                Assert.IsFalse(recorder.TryRecord(ProtocolKind.ModbusTcp, "device", new[] { GoodValue() }));
            }
        }

        [Test]
        public async Task BufferedRecorder_DisposeDuringInitializeDoesNotStartWorkerAfterDispose()
        {
            var store = new LifecycleStore { BlockInitialize = true };
            var recorder = new BufferedInduLinkDataRecorder(store);
            var start = recorder.StartAsync(CancellationToken.None);
            Assert.AreSame(store.InitializeEntered.Task, await Task.WhenAny(store.InitializeEntered.Task, Task.Delay(2000)));

            var dispose = Task.Run(() => recorder.Dispose());
            Assert.IsTrue(
                SpinWait.SpinUntil(() => IsRecorderDisposed(recorder), TimeSpan.FromSeconds(2)),
                "Dispose 任务未及时进入已释放状态。");
            store.ReleaseInitialize.TrySetResult(true);

            Assert.ThrowsAsync<ObjectDisposedException>(async () => await start);
            await dispose;
            Assert.IsTrue(store.Disposed);
        }

        [Test]
        public async Task BufferedRecorder_CancelledDuringInitializeDoesNotStartWorkerAndCanRetry()
        {
            var store = new LifecycleStore { BlockInitialize = true };
            using (var recorder = new BufferedInduLinkDataRecorder(store))
            using (var cancellation = new CancellationTokenSource())
            {
                var start = recorder.StartAsync(cancellation.Token);
                Assert.AreSame(store.InitializeEntered.Task, await Task.WhenAny(
                    store.InitializeEntered.Task,
                    Task.Delay(2000)));

                cancellation.Cancel();
                store.ReleaseInitialize.TrySetResult(true);
                try
                {
                    await start;
                    Assert.Fail("初始化期间取消后不应启动后台记录器。");
                }
                catch (OperationCanceledException)
                {
                }

                Assert.IsFalse(recorder.GetSnapshot().IsRunning);
                await recorder.StartAsync(CancellationToken.None);
                Assert.IsTrue(recorder.GetSnapshot().IsRunning);
                await recorder.StopAsync(CancellationToken.None);
            }
        }

        [Test]
        public void SubscriptionRequest_RejectsNullItemsBeforeTheyReachPollingWorker()
        {
            Assert.Throws<ArgumentException>(() => new SubscriptionRequest(
                "invalid-null-item",
                "device",
                new ReadRequest[] { null },
                TimeSpan.FromMilliseconds(100),
                false));
        }

        private static bool IsRecorderDisposed(BufferedInduLinkDataRecorder recorder)
        {
            var field = typeof(BufferedInduLinkDataRecorder).GetField(
                "_disposed",
                BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null && (int)field.GetValue(recorder) != 0;
        }

        private static string CreatePointDirectory()
        {
            var directory = Path.Combine(Path.GetTempPath(), "InduLink.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            File.WriteAllText(
                Path.Combine(directory, "points.json"),
                "{\"tags\":[{\"name\":\"Value\",\"address\":\"D0\",\"type\":\"Int16\"}]}");
            return directory;
        }

        private static InduLinkSdkConfig Config(params InduLinkDeviceConfig[] devices)
        {
            return new InduLinkSdkConfig { Devices = devices.ToList() };
        }

        private static InduLinkDeviceConfig Device(string name)
        {
            return new InduLinkDeviceConfig
            {
                Name = name,
                DeviceId = name,
                Protocol = "modbus-tcp",
                Enabled = true,
                PointsFile = "points.json",
                Runtime = new InduLinkDeviceRuntimeOptions
                {
                    PollingIntervalMilliseconds = 100,
                    ReconnectDelayMilliseconds = 100,
                    OperationTimeoutMilliseconds = 1000,
                },
            };
        }

        private static DataValue GoodValue()
        {
            return new DataValue("D0", DataType.Int16, 1, null, QualityStatus.Good, DateTimeOffset.UtcNow, null);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task WaitForSharedCleanupWhenHostDisposalOverlaps(bool has_timed_out)
        {
            const string DEVICE = "dispose";
            const int BUDGET_MS = 500;
            var directory = CreatePointDirectory();
            var gate = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            try
            {
                var client = new LifecycleClient(DEVICE) { DisconnectGate = gate.Task };
                var options = new InduLinkDeviceHostOptions
                {
                    ShutdownTimeout = TimeSpan.FromMilliseconds(BUDGET_MS)
                };
                var host = new InduLinkDeviceHost(
                    Config(Device(DEVICE)), directory, _ => client, options: options);
                await host.StartAsync();
                var first = host.DisposeAsync().AsTask();
                if (has_timed_out) await first;
                var second = host.DisposeAsync().AsTask();
                // 首次等待超时也不能让第二次调用跳过尚未完成的清理。
                var has_returned_early = second.IsCompleted || client.Disposed;
                gate.SetResult(true);
                await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5));
                Assert.That(has_returned_early, Is.False);
                Assert.That(client.Disposed, Is.True);
                Assert.That(client.UnsubscribeCalls, Is.EqualTo(1));
            }
            finally
            {
                gate.TrySetResult(true);
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public async Task CheckRestartAfterStopTimeout()
        {
            const string DEVICE = "device";
            const int BUDGET_MS = 250;
            var directory = CreatePointDirectory();
            var gate = new TaskCompletionSource<bool>();
            try
            {
                var client = new LifecycleClient(DEVICE) { DisconnectGate = gate.Task };
                var options = new InduLinkDeviceHostOptions
                {
                    ShutdownTimeout = TimeSpan.FromMilliseconds(BUDGET_MS)
                };
                var config = Config(Device(DEVICE));
                using var host = new InduLinkDeviceHost(
                    config, directory, _ => client, options: options);
                await host.StartAsync();
                Assert.ThrowsAsync<TimeoutException>(() => host.StopAsync());
                Assert.ThrowsAsync<InvalidOperationException>(() => host.StartAsync());

                // 不补调 StopAsync，验证超时后清理任务能独立复位宿主。
                gate.SetResult(true);
                var field = typeof(InduLinkDeviceHost).GetField(
                    "_stop_task", BindingFlags.Instance | BindingFlags.NonPublic);
                var cleanup = (Task)field.GetValue(host);
                await cleanup.WaitAsync(TimeSpan.FromSeconds(5));
                await host.StartAsync();
                Assert.IsTrue(host.Get(DEVICE).IsStarted);
                Assert.IsTrue(client.IsConnected);
            }
            finally
            {
                gate.TrySetResult(true);
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public async Task RejectRefreshFromPreviousHostRun()
        {
            const string DEVICE = "refresh";
            const string TAG = "Value";
            var directory = CreatePointDirectory();
            var gate = new TaskCompletionSource<DataValue>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            try
            {
                var client = new LifecycleClient(DEVICE) { PendingRead = gate.Task };
                using var host = new InduLinkDeviceHost(Config(Device(DEVICE)),
                    directory, _ => client);
                await host.StartAsync();
                var device = host.Get(DEVICE);
                var age = TimeSpan.FromMinutes(1);
                var previous = device.ReadCachedOrRefreshAsync<int>(TAG, age);
                await host.StopAsync();
                await host.StartAsync();

                // 旧驱动忽略停止令牌并正常返回时也不得把数据带入新连接。
                gate.SetResult(GoodValue());
                Assert.ThrowsAsync<InduLink.Exceptions.InduLinkConnectionException>(() => previous);
                Assert.That(device.TryGetFresh<int>(TAG, age, out _), Is.False);
                Assert.That(await device.ReadCachedOrRefreshAsync<int>(TAG, age), Is.EqualTo(1));
                Assert.That(client.ReadCalls, Is.EqualTo(2));
            }
            finally
            {
                gate.TrySetResult(GoodValue());
                Directory.Delete(directory, true);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task ShareRefreshAndPreferConcurrentNotification(bool has_notification)
        {
            const string DEVICE = "refresh";
            const string TAG = "Value";
            const int UPDATED = 42;
            var directory = CreatePointDirectory();
            var gate = new TaskCompletionSource<DataValue>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            try
            {
                var client = new LifecycleClient(DEVICE) { PendingRead = gate.Task };
                using var host = new InduLinkDeviceHost(Config(Device(DEVICE)),
                    directory, _ => client);
                await host.StartAsync();
                var device = host.Get(DEVICE);
                var age = TimeSpan.FromMinutes(1);
                using var stop = new CancellationTokenSource();
                var first = device.ReadCachedOrRefreshAsync<int>(TAG, age, stop.Token);
                var second = device.ReadCachedOrRefreshAsync<int>(TAG.ToLowerInvariant(), age);
                stop.Cancel();
                Assert.CatchAsync<OperationCanceledException>(() => first);
                if (has_notification)
                    client.Publish(new DataValue("D0", DataType.Int16, UPDATED, null,
                        QualityStatus.Good, DateTimeOffset.UtcNow, null));
                gate.SetResult(GoodValue());
                var expected = has_notification ? UPDATED : 1;
                Assert.That(await second, Is.EqualTo(expected));
                Assert.That(await device.ReadCachedOrRefreshAsync<int>(TAG, age),
                    Is.EqualTo(expected));
                Assert.That(client.ReadCalls, Is.EqualTo(1));
            }
            finally
            {
                gate.TrySetResult(GoodValue());
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public async Task ReportDeviceStateDuringStartAndStop()
        {
            const string DEVICE = "status";
            var directory = CreatePointDirectory();
            try
            {
                var client = new LifecycleClient(DEVICE);
                using var host = new InduLinkDeviceHost(Config(Device(DEVICE)),
                    directory, _ => client);
                var device = host.Get(DEVICE);
                var states = new System.Collections.Concurrent.ConcurrentQueue<DeviceRunState>();
                host.DeviceStateChanged += (_, _) =>
                    states.Enqueue(device.GetMonitoringSnapshot().State);
                Assert.That(device.GetMonitoringSnapshot().State,
                    Is.EqualTo(DeviceRunState.Stopped));
                await host.StartAsync();
                Assert.That(states, Does.Contain(DeviceRunState.Connecting));
                var online = device.GetMonitoringSnapshot();
                Assert.That(online.State, Is.EqualTo(DeviceRunState.Online));

                // 驱动在线不代表宿主已建立订阅，也不代表点位有新样本。
                var degraded = online with { HasSubscription = false };
                var offline = online with { IsConnected = false };
                var failure = new HealthSnapshot(ConnectionStatus.Faulted, null, 1, null);
                var faulted = online with { Health = failure };
                Assert.That(degraded.State, Is.EqualTo(DeviceRunState.Degraded));
                Assert.That(offline.State, Is.EqualTo(DeviceRunState.Offline));
                Assert.That(faulted.State, Is.EqualTo(DeviceRunState.Faulted));
                await host.StopAsync();
                Assert.That(device.GetMonitoringSnapshot().State,
                    Is.EqualTo(DeviceRunState.Stopped));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public async Task CheckFreshnessAndSubscriberIsolation()
        {
            const string DEVICE = "device";
            const string TAG = "Value";
            var directory = CreatePointDirectory();
            try
            {
                var client = new LifecycleClient(DEVICE);
                var config = Config(Device(DEVICE));
                using var host = new InduLinkDeviceHost(config, directory, _ => client);
                var device = host.Get(DEVICE);
                bool has_received = false;
                host.ValuesReceived += (_, _) => throw new IOException("handler failed");
                host.ValuesReceived += (_, _) => has_received = true;
                await host.StartAsync();
                Assert.IsTrue(client.HasHostReconnect);
                var lifetime = TimeSpan.FromMinutes(1);
                Assert.IsFalse(device.TryGetFresh<int>(TAG, lifetime, out _));
                client.Publish(GoodValue());
                Assert.IsTrue(has_received);
                Assert.IsTrue(device.TryGetFresh<int>(TAG, lifetime, out var value));
                Assert.AreEqual(1, value);
                Assert.IsFalse(device.TryGetFresh<int>(TAG, TimeSpan.Zero, out _));
                await host.StopAsync();
                client.Publish(GoodValue());
                Assert.IsFalse(device.TryGetFresh<int>(TAG, lifetime, out _));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void BoundReconnectDelayAndResetAfterRecovery()
        {
            const int BASE_MS = 100;
            const int CAP = 3;
            const int DOUBLE_MS = 200;
            const int LIMIT_MS = BASE_MS * CAP;
            var options = new InduLinkDeviceHostOptions();
            var default_limit = options.MaxReconnectDelayMultiplier;
            Assert.That(InduLinkHostedDevice.CalculateReconnectDelay(
                BASE_MS, BASE_MS, default_limit, false), Is.EqualTo(BASE_MS));
            var delay_ms = InduLinkHostedDevice.CalculateReconnectDelay(
                BASE_MS, BASE_MS, CAP, false);
            Assert.That(delay_ms, Is.EqualTo(DOUBLE_MS));
            delay_ms = InduLinkHostedDevice.CalculateReconnectDelay(BASE_MS, delay_ms, CAP, false);
            Assert.That(delay_ms, Is.EqualTo(LIMIT_MS));
            Assert.That(InduLinkHostedDevice.CalculateReconnectDelay(
                BASE_MS, delay_ms, CAP, true), Is.EqualTo(BASE_MS));
            Assert.That(InduLinkHostedDevice.CalculateReconnectDelay(
                int.MaxValue, int.MaxValue, CAP, false), Is.EqualTo(int.MaxValue));
        }

        [Test]
        public async Task DelayNextAttemptAfterFailedReconnect()
        {
            const string DEVICE = "retry";
            const int CAP = 4;
            const double MIN_INTERVALS = 1.5;
            var directory = CreatePointDirectory();
            try
            {
                var client = new LifecycleClient(DEVICE);
                var config = Config(Device(DEVICE));
                var options = new InduLinkDeviceHostOptions { MaxReconnectDelayMultiplier = CAP };
                await using var host = new InduLinkDeviceHost(
                    config, directory, _ => client, options: options);
                await host.StartAsync();
                client.FailNextConnection = true;
                await client.DisconnectAsync(CancellationToken.None);
                var elapsed = await client.RetryDelay.Task.WaitAsync(TimeSpan.FromSeconds(5));
                // 给系统定时器留余量，仍要能区分固定周期和首次翻倍。
                var interval = config.Devices[0].Runtime.ReconnectDelayMilliseconds;
                Assert.That(elapsed.TotalMilliseconds, Is.GreaterThan(interval * MIN_INTERVALS));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public async Task LimitReconnectsAndCancelWaitingDevicesOnStop()
        {
            const string FIRST = "first";
            const string SECOND = "second";
            const int CHECK_INTERVALS = 5;
            var directory = CreatePointDirectory();
            try
            {
                var first = new LifecycleClient(FIRST);
                var second = new LifecycleClient(SECOND);
                var config = Config(Device(FIRST), Device(SECOND));
                var options = new InduLinkDeviceHostOptions { MaxConcurrentReconnects = 1 };
                using var host = new InduLinkDeviceHost(config, directory,
                    device => device.Name == FIRST ? first : second, options: options);
                await host.StartAsync();

                // 同时断线并阻塞驱动，让另一台设备必须排队。
                first.BlockConnect = second.BlockConnect = true;
                await first.DisconnectAsync(CancellationToken.None);
                await second.DisconnectAsync(CancellationToken.None);
                var interval = config.Devices[0].Runtime.ReconnectDelayMilliseconds;
                await Task.Delay(interval * CHECK_INTERVALS);
                Assert.That(first.BlockedCalls + second.BlockedCalls, Is.EqualTo(1));
                var active = first.BlockedCalls == 1 ? FIRST : SECOND;
                var status = host.Get(active).GetMonitoringSnapshot();
                Assert.That(status.State, Is.EqualTo(DeviceRunState.Reconnecting));
                await host.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
                Assert.That(first.BlockedCalls + second.BlockedCalls, Is.EqualTo(1));

                first.BlockConnect = second.BlockConnect = false;
                await host.StartAsync();
                Assert.That(first.IsConnected && second.IsConnected, Is.True);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public async Task CheckRepeatedHostLifecycle()
        {
            const string DEVICE = "device";
            const int CYCLES = 1000;
            var directory = CreatePointDirectory();
            try
            {
                var client = new LifecycleClient(DEVICE);
                var config = Config(Device(DEVICE));
                using var host = new InduLinkDeviceHost(config, directory, _ => client);
                for (int i = 0; i < CYCLES; i++)
                {
                    await host.StartAsync();
                    Assert.IsTrue(client.IsConnected);
                    // 两个关闭请求应共享清理任务，不能重复退订。
                    await Task.WhenAll(host.StopAsync(), host.StopAsync());
                    Assert.IsFalse(client.IsConnected);
                }
                Assert.AreEqual(CYCLES, client.UnsubscribeCalls);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        private const string STREAM_DEVICE = "monitor";
        private const int STREAM_CAPACITY = 2;

        [Test]
        public async Task CheckSlowStreamDropsOnlyItsOldestBatch()
        {
            var directory = CreatePointDirectory();
            try
            {
                var client = new LifecycleClient(STREAM_DEVICE);
                var config = Config(Device(STREAM_DEVICE));
                using var host = new InduLinkDeviceHost(config, directory, _ => client);
                var device = host.Get(STREAM_DEVICE);
                using var slow = device.OpenValueStream(1);
                using var fast = device.OpenValueStream(STREAM_CAPACITY);
                await host.StartAsync();
                client.Publish(GoodValue());
                client.Publish(GoodValue());

                Assert.AreEqual(1, slow.DroppedBatches);
                Assert.AreEqual(1, slow.PendingBatches);
                Assert.AreEqual(STREAM_CAPACITY, fast.PendingBatches);
                Assert.AreEqual(0, fast.DroppedBatches);
                slow.Dispose();
                var snapshot = device.GetMonitoringSnapshot();
                Assert.AreEqual(1, snapshot.ActiveStreams);
                Assert.AreEqual(1, snapshot.DroppedBatches);
                Assert.AreEqual(STREAM_CAPACITY, snapshot.ReceivedBatches);
                Assert.IsNotNull(snapshot.LastReceivedUtc);
                Assert.IsTrue(snapshot.HasSubscription);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public async Task CheckStreamDrainsSnapshotAfterHostDisposal()
        {
            var directory = CreatePointDirectory();
            try
            {
                var client = new LifecycleClient(STREAM_DEVICE);
                var config = Config(Device(STREAM_DEVICE));
                using var host = new InduLinkDeviceHost(config, directory, _ => client);
                var device = host.Get(STREAM_DEVICE);
                using var stream = device.OpenValueStream(1);
                await host.StartAsync();
                var bytes = new byte[] { 1 };
                var sample = new DataValue("D0", DataType.Int16, bytes, bytes,
                    QualityStatus.Good, DateTimeOffset.UtcNow, null);
                client.Publish(sample);
                // 模拟驱动在回调返回后立即复用内存。
                bytes[0] = 0;
                await host.DisposeAsync();
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                var batches = stream.ReadAllAsync(timeout.Token);
                await using var reader = batches.GetAsyncEnumerator();
                Assert.IsTrue(await reader.MoveNextAsync());
                var value = reader.Current.Values[0];
                Assert.AreEqual(1, value.RawData[0]);
                Assert.AreEqual(1, ((byte[])value.Value)[0]);
                Assert.IsFalse(await reader.MoveNextAsync());
                Assert.Throws<ObjectDisposedException>(() => device.OpenValueStream(1));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public async Task CheckPartialNotificationUsesReportedAddress()
        {
            const string ADDRESS = "D1";
            const string TAG = "Second";
            var directory = CreatePointDirectory();
            try
            {
                var tags = new[]
                {
                    new InduLinkTag("D0", DataType.Int16, name: "First"),
                    new InduLinkTag(ADDRESS, DataType.Int16, name: TAG)
                };
                var table = new TagTable(tags);
                table.SaveJson(Path.Combine(directory, "points.json"));
                var client = new LifecycleClient(STREAM_DEVICE);
                var config = Config(Device(STREAM_DEVICE));
                using var host = new InduLinkDeviceHost(config, directory, _ => client);
                InduLinkDeviceValuesEventArgs received = null;
                host.ValuesReceived += (_, batch) => received = batch;
                await host.StartAsync();

                // 原生通知只包含第二个点位，不能套用点表第一行名称。
                client.Publish(new DataValue(ADDRESS, DataType.Int16, (short)1, null,
                    QualityStatus.Good, DateTimeOffset.UtcNow, null));
                Assert.IsNotNull(received);
                Assert.AreEqual(1, received.Tags.Count);
                Assert.AreEqual(TAG, received.Tags[0].Name);
                Assert.AreEqual(ADDRESS, received.Values[0].Address);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public async Task CheckBoundedStreamUnderBurst()
        {
            const int CAPACITY = 64;
            const int BATCH_COUNT = 100_000;
            var directory = CreatePointDirectory();
            try
            {
                var client = new LifecycleClient(STREAM_DEVICE);
                var config = Config(Device(STREAM_DEVICE));
                using var host = new InduLinkDeviceHost(config, directory, _ => client);
                var device = host.Get(STREAM_DEVICE);
                using var stream = device.OpenValueStream(CAPACITY);
                await host.StartAsync();
                var sample = GoodValue();
                // 刻意不消费，验证满载时只保留固定数量的批次。
                var elapsed = System.Diagnostics.Stopwatch.StartNew();
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < BATCH_COUNT; i++)
                    client.Publish(sample);
                var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                elapsed.Stop();
                TestContext.WriteLine($"batches={BATCH_COUNT}, ms={elapsed.Elapsed.TotalMilliseconds:F2}, " +
                    $"allocated={allocated} bytes");
                var snapshot = device.GetMonitoringSnapshot();
                Assert.AreEqual(BATCH_COUNT, snapshot.ReceivedBatches);
                Assert.AreEqual(CAPACITY, stream.PendingBatches);
                Assert.AreEqual(BATCH_COUNT - CAPACITY, snapshot.DroppedBatches);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        private sealed class LifecycleClient : IInduLinkClient, IHostedReconnectClient
        {
            private EventHandler<SubscriptionEvent> _handler;
            public bool HasHostReconnect { get; private set; }
            public void UseHostReconnect() => HasHostReconnect = true;

            public void Publish(DataValue sample)
            {
                // 保留旧回调以模拟取消订阅后到达的最后一帧。
                _handler(this, new SubscriptionEvent(DeviceId, new[] { sample }, sample.Timestamp));
            }

            public LifecycleClient(string deviceId) { DeviceId = deviceId; }

            public string DeviceId { get; private set; }
            public ProtocolKind Kind { get { return ProtocolKind.ModbusTcp; } }
            public bool IsConnected { get; private set; }
            private int _blocked_calls;
            public int BlockedCalls => Volatile.Read(ref _blocked_calls);
            public bool BlockConnect { get; set; }
            public bool FailNextConnection { get; set; }
            private readonly System.Diagnostics.Stopwatch _retry_timer = new();
            public TaskCompletionSource<TimeSpan> RetryDelay { get; } =
                new(TaskCreationOptions.RunContinuationsAsynchronously);
            public bool Disposed { get; private set; }
            public int UnsubscribeFailuresRemaining { get; set; }
            public int UnsubscribeCalls { get; private set; }
            public TaskCompletionSource<bool> ConnectEntered { get; } =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            public async Task ConnectAsync(CancellationToken cancellationToken)
            {
                ConnectEntered.TrySetResult(true);
                if (FailNextConnection)
                {
                    FailNextConnection = false;
                    _retry_timer.Restart();
                    throw new IOException("Simulated reconnect failure.");
                }
                if (_retry_timer.IsRunning) RetryDelay.TrySetResult(_retry_timer.Elapsed);
                if (BlockConnect)
                {
                    Interlocked.Increment(ref _blocked_calls);
                    await Task.Delay(Timeout.Infinite, cancellationToken);
                }
                cancellationToken.ThrowIfCancellationRequested();
                IsConnected = true;
            }

            public Task DisconnectGate { get; set; } = Task.CompletedTask;

            public Task DisconnectAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                IsConnected = false;
                return DisconnectGate;
            }

            public Task<DataValue> PendingRead { get; init; }
            public int ReadCalls { get; private set; }

            public Task<DataValue> ReadAsync(ReadRequest request, CancellationToken cancellationToken)
            {
                ReadCalls++;
                return PendingRead ?? Task.FromResult(GoodValue());
            }

            public Task<BatchReadResult> ReadManyAsync(IReadOnlyCollection<ReadRequest> requests, CancellationToken cancellationToken)
            {
                return Task.FromResult(new BatchReadResult(requests.Select(_ => GoodValue()).ToList()));
            }

            public Task WriteAsync(WriteRequest request, CancellationToken cancellationToken) { return Task.CompletedTask; }
            public Task WriteManyAsync(IReadOnlyCollection<WriteRequest> requests, CancellationToken cancellationToken) { return Task.CompletedTask; }

            public Task<string> SubscribeAsync(
                SubscriptionRequest request,
                EventHandler<SubscriptionEvent> handler,
                CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _handler = handler;
                return Task.FromResult(request.SubscriptionKey);
            }

            public Task UnsubscribeAsync(string subscriptionId, CancellationToken cancellationToken)
            {
                UnsubscribeCalls++;
                cancellationToken.ThrowIfCancellationRequested();
                if (UnsubscribeFailuresRemaining-- > 0) throw new IOException("unsubscribe failed");
                return Task.CompletedTask;
            }

            public HealthSnapshot GetHealth()
            {
                return new HealthSnapshot(
                    IsConnected ? ConnectionStatus.Connected : ConnectionStatus.Disconnected,
                    null,
                    0,
                    null);
            }

            public void Dispose()
            {
                Disposed = true;
                IsConnected = false;
            }
        }

        private sealed class LifecycleStore : IInduLinkDataStore
        {
            public bool BlockInitialize { get; set; }
            public bool Disposed { get; private set; }
            public TaskCompletionSource<bool> InitializeEntered { get; } =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            public TaskCompletionSource<bool> ReleaseInitialize { get; } =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            public async Task InitializeAsync(CancellationToken cancellationToken)
            {
                InitializeEntered.TrySetResult(true);
                if (BlockInitialize) await ReleaseInitialize.Task;
            }

            public Task WriteAsync(IReadOnlyCollection<InduLinkDataRecord> records, CancellationToken cancellationToken)
            {
                return Task.CompletedTask;
            }

            public Task<IReadOnlyList<InduLinkDataRecord>> QueryAsync(HistoryQueryFilter filter, CancellationToken cancellationToken)
            {
                return Task.FromResult((IReadOnlyList<InduLinkDataRecord>)new InduLinkDataRecord[0]);
            }

            public Task<int> DeleteAsync(HistoryQueryFilter filter, CancellationToken cancellationToken)
            {
                return Task.FromResult(0);
            }

            public void Dispose() { Disposed = true; }
        }
    }
}
