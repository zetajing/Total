using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Diagnostics;
using InduLink.Exceptions;
using InduLink.Runtime;
using InduLink.Runtime.Polling;
using NUnit.Framework;

namespace InduLink.Tests
{
    [TestFixture]
    public sealed class PollingAndTimeoutStabilityTests
    {
        private sealed class RewindingWallClock : TimeProvider
        {
            private int _samples;
            public override DateTimeOffset GetUtcNow() =>
                DateTimeOffset.UnixEpoch.AddHours(-Interlocked.Increment(ref _samples));
        }

        [Test]
        public async Task WallClockRollbackDoesNotDelayPollingOrMutateEarlierSamples()
        {
            using var client = new PollingClient("clock");
            var reads = 0;
            client.ReadValue = () => Interlocked.Increment(ref reads);
            await using var scheduler = new PollingScheduler(null, new RewindingWallClock());
            var received = new ConcurrentQueue<SubscriptionEvent>();
            var request = new SubscriptionRequest("clock-sub", client.DeviceId,
                new[] { new ReadRequest(client.DeviceId, "D1", DataType.Int16) }, TimeSpan.FromMilliseconds(30), false);
            await scheduler.SubscribeAsync(client, request, (_, sample) => received.Enqueue(sample), CancellationToken.None);
            await EventuallyAsync(() => received.Count >= 3, 3000);
            var events = received.ToArray();
            Assert.AreEqual(DateTimeOffset.UnixEpoch.AddHours(-3), events[2].Timestamp);
            Assert.AreEqual(1, events[0].Values[0].Value);
            Assert.AreEqual(3, events[2].Values[0].Value);
        }

        [Test]
        public async Task MergeOnlyEquivalentPollingRequests()
        {
            const string DEVICE = "line|device";
            const string ADDRESS = "data|1";
            const ushort LENGTH = 2;
            const int EXPECTED_READS = 4;
            var timeout = TimeSpan.FromSeconds(1);
            var interval = TimeSpan.FromMinutes(1);
            var reads = 0;
            using var client = new PollingClient(DEVICE);
            client.ReadValue = () => Interlocked.Increment(ref reads);
            await using var scheduler = new PollingScheduler();
            // 首尾是不同实例，仍应共享一次读取；中间三个请求的解码或超时不同。
            var items = new[]
            {
                new ReadRequest(DEVICE, ADDRESS, DataType.String),
                new ReadRequest(DEVICE, ADDRESS, DataType.String, LENGTH),
                new ReadRequest(DEVICE, ADDRESS, DataType.String, timeout: timeout),
                new ReadRequest(DEVICE, ADDRESS, DataType.ByteArray),
                new ReadRequest(DEVICE, ADDRESS, DataType.String)
            };
            var request = new SubscriptionRequest("merge", DEVICE, items, interval, false);
            var received = new TaskCompletionSource<SubscriptionEvent>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            await scheduler.SubscribeAsync(client, request,
                (_, args) => received.TrySetResult(args), CancellationToken.None);
            var result = await received.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.That(reads, Is.EqualTo(EXPECTED_READS));
            Assert.That(result.Values.Count, Is.EqualTo(items.Length));
            Assert.That(result.Values[0], Is.SameAs(result.Values[^1]));
        }

        [Test]
        public async Task Polling_PreservesCaseSensitiveAddressesAndMergesExactDuplicates()
        {
            using (var scheduler = new PollingScheduler())
            using (var client = new PollingClient("case-device"))
            {
                var received = new TaskCompletionSource<SubscriptionEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
                var addresses = new[] { "Line/Speed", "line/speed", "Line/Speed" };
                var request = new SubscriptionRequest("case-subscription", client.DeviceId,
                    addresses.Select(address => new ReadRequest(client.DeviceId, address, DataType.Int16, 1)).ToArray(),
                    TimeSpan.FromSeconds(10), false);
                await scheduler.SubscribeAsync(client, request,
                    (sender, args) => received.TrySetResult(args), CancellationToken.None);
                await CompletesWithin(received.Task, 2000);
                CollectionAssert.AreEqual(addresses, received.Task.Result.Values.Select(value => value.Address).ToArray());
                Assert.AreSame(received.Task.Result.Values[0], received.Task.Result.Values[2]);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task Polling_ReportsDistinctValuesWithPreviouslyIdenticalFingerprints(bool is_sequence)
        {
            const int POLLING_INTERVAL_MS = 20;
            const int CALLBACK_TIMEOUT_MS = 2000;
            object initial_value = is_sequence ? new[] { "a,b" } : null;
            object changed_value = is_sequence ? new[] { "a", "b" } : "<null>";
            var reported_values = new ConcurrentQueue<object>();
            var changed = NewSignal();
            using var client = new PollingClient("change-device");
            await using var scheduler = new PollingScheduler();
            var read_count = 0;
            // 前两轮返回内容相同的值，验证订阅只报告第一次和后续真正的变化。
            client.ReadValue = () => ++read_count <= 2
                ? (is_sequence ? new[] { "a,b" } : initial_value)
                : changed_value;

            var request = new SubscriptionRequest("changes", client.DeviceId,
                new[] { new ReadRequest(client.DeviceId, "D0", DataType.String) },
                TimeSpan.FromMilliseconds(POLLING_INTERVAL_MS), true);
            await scheduler.SubscribeAsync(client, request, (sender, args) =>
            {
                var value = args.Values[0].Value;
                reported_values.Enqueue(value);
                if (ReferenceEquals(value, changed_value))
                    changed.TrySetResult(true);
            }, CancellationToken.None);

            await CompletesWithin(changed.Task, CALLBACK_TIMEOUT_MS);
            Assert.AreEqual(2, reported_values.Count);
        }

        [Test]
        public async Task PollingWake_AfterTimedWait_IsNotConsumedByAnOldWaiter()
        {
            using (var scheduler = new PollingScheduler())
            using (var client = new PollingClient("wake-device"))
            {
                var secondTick = NewSignal();
                var secondSubscriptionTick = NewSignal();
                var tickCount = 0;

                await scheduler.SubscribeAsync(
                    client,
                    Request("slow", client.DeviceId, TimeSpan.FromMilliseconds(800)),
                    (sender, args) =>
                    {
                        if (Interlocked.Increment(ref tickCount) == 2)
                            secondTick.TrySetResult(true);
                    },
                    CancellationToken.None);

                await CompletesWithin(secondTick.Task, 2500);

                // The worker has just completed a timed wait. Give it enough time to enter
                // the next wait, then add an immediately-due subscription. A stale loser
                // waiter would consume this wake and delay the callback until the slow tick.
                await Task.Delay(40);
                await scheduler.SubscribeAsync(
                    client,
                    Request("new", client.DeviceId, TimeSpan.FromMilliseconds(800)),
                    (sender, args) => secondSubscriptionTick.TrySetResult(true),
                    CancellationToken.None);

                await CompletesWithin(secondSubscriptionTick.Task, 400);
            }
        }

        [Test]
        public async Task RemovingLastSubscription_StopsWorkerAndAllowsReplacementClient()
        {
            using (var scheduler = new PollingScheduler())
            using (var first = new PollingClient("replace-device"))
            using (var second = new PollingClient("replace-device"))
            {
                await scheduler.SubscribeAsync(
                    first,
                    Request("first", first.DeviceId, TimeSpan.FromMilliseconds(100)),
                    null,
                    CancellationToken.None);
                await scheduler.UnsubscribeAsync("first", CancellationToken.None);

                // Remove transitions the empty worker to stopping before returning, so an
                // immediate replacement never conflicts with the old client instance.
                await scheduler.SubscribeAsync(
                    second,
                    Request("second", second.DeviceId, TimeSpan.FromMilliseconds(100)),
                    null,
                    CancellationToken.None);
                await scheduler.UnsubscribeAsync("second", CancellationToken.None);

                await EventuallyAsync(() => GetWorkerCount(scheduler) == 0, 1000);
                Assert.AreEqual(0, GetWorkerCount(scheduler));
            }
        }

        [Test]
        public async Task Dispose_WaitsForInFlightReadAndSuppressesCallback()
        {
            var scheduler = new PollingScheduler();
            using (var client = new PollingClient("dispose-device") { BlockReads = true })
            {
                var callbacks = 0;
                await scheduler.SubscribeAsync(
                    client,
                    Request("blocked", client.DeviceId, TimeSpan.FromMilliseconds(100)),
                    (sender, args) => Interlocked.Increment(ref callbacks),
                    CancellationToken.None);
                await CompletesWithin(client.ReadStarted.Task, 1000);

                var disposeTask = Task.Run(() => scheduler.Dispose());
                await Task.Delay(75);
                Assert.IsFalse(disposeTask.IsCompleted, "Dispose must not release worker resources while a read still uses them.");

                client.ReleaseRead.TrySetResult(true);
                await CompletesWithin(disposeTask, 1000);
                Assert.AreEqual(0, Volatile.Read(ref callbacks), "Cancellation after the read must suppress event dispatch.");
            }
        }

        [Test]
        public async Task HealthyDeviceKeepsPollingWhileAnotherReadIsBlocked()
        {
            await using var scheduler = new PollingScheduler();
            using var slow = new PollingClient("slow") { BlockReads = true };
            using var healthy = new PollingClient("healthy");
            var interval = TimeSpan.FromMilliseconds(50);
            var received = NewSignal();
            var count = 0;
            try
            {
                await scheduler.SubscribeAsync(slow, Request("slow", slow.DeviceId, interval),
                    null, CancellationToken.None);
                await CompletesWithin(slow.ReadStarted.Task, 2000);
                await scheduler.SubscribeAsync(healthy, Request("healthy", healthy.DeviceId, interval),
                    (_, args) =>
                    {
                        if (Interlocked.Increment(ref count) >= 3) received.TrySetResult(true);
                    }, CancellationToken.None);
                await CompletesWithin(received.Task, 3000);
            }
            finally
            {
                slow.ReleaseRead.TrySetResult(true);
            }
        }

        [Test]
        public async Task CancelAllWorkersBeforeWaitingForAnyBlockedRead()
        {
            var scheduler = new PollingScheduler();
            using var first = new PollingClient("first") { BlockReads = true };
            using var second = new PollingClient("second") { BlockReads = true };
            foreach (var client in new[] { first, second })
            {
                await scheduler.SubscribeAsync(client,
                    Request(client.DeviceId, client.DeviceId, TimeSpan.FromMilliseconds(100)),
                    null, CancellationToken.None);
                await CompletesWithin(client.ReadStarted.Task, 2000);
            }

            var stopping = scheduler.DisposeAsync().AsTask();
            try
            {
                Assert.That(first.ReadToken.IsCancellationRequested, Is.True);
                Assert.That(second.ReadToken.IsCancellationRequested, Is.True);
            }
            finally
            {
                first.ReleaseRead.TrySetResult(true);
                second.ReleaseRead.TrySetResult(true);
                await CompletesWithin(stopping, 2000);
            }
        }

        [Test]
        public async Task DisposeAsync_WaitsWithoutBlockingTheCallerThread()
        {
            var scheduler = new PollingScheduler();
            using (var client = new PollingClient("async-dispose-device") { BlockReads = true })
            {
                await scheduler.SubscribeAsync(
                    client,
                    Request("async-blocked", client.DeviceId, TimeSpan.FromMilliseconds(100)),
                    null,
                    CancellationToken.None);
                await CompletesWithin(client.ReadStarted.Task, 1000);

                var disposeTask = scheduler.DisposeAsync().AsTask();
                Assert.IsFalse(disposeTask.IsCompleted,
                    "DisposeAsync should yield while an in-flight read is still using the worker.");

                client.ReleaseRead.TrySetResult(true);
                await CompletesWithin(disposeTask, 1000);
            }
        }

        [Test]
        public async Task Dispose_WaitsForRetiringWorkerAfterClientReplacement()
        {
            var scheduler = new PollingScheduler();
            using (var first = new PollingClient("retiring-device") { BlockReads = true })
            using (var replacement = new PollingClient("retiring-device"))
            {
                await scheduler.SubscribeAsync(
                    first,
                    Request("retiring", first.DeviceId, TimeSpan.FromMilliseconds(100)),
                    null,
                    CancellationToken.None);
                await CompletesWithin(first.ReadStarted.Task, 1000);

                await scheduler.UnsubscribeAsync("retiring", CancellationToken.None);
                await scheduler.SubscribeAsync(
                    replacement,
                    Request("replacement", replacement.DeviceId, TimeSpan.FromMilliseconds(100)),
                    null,
                    CancellationToken.None);

                var disposeTask = Task.Run(() => scheduler.Dispose());
                await Task.Delay(75);
                Assert.IsFalse(disposeTask.IsCompleted,
                    "A stopping worker removed during replacement must still participate in scheduler disposal.");

                first.ReleaseRead.TrySetResult(true);
                await CompletesWithin(disposeTask, 1000);
            }
        }

        [Test]
        public async Task Dispose_FromSubscriptionHandler_DoesNotDeadlock()
        {
            var scheduler = new PollingScheduler();
            using (var client = new PollingClient("self-dispose-device"))
            {
                var returned = NewSignal();
                await scheduler.SubscribeAsync(
                    client,
                    Request("self-dispose", client.DeviceId, TimeSpan.FromMilliseconds(100)),
                    (sender, args) =>
                    {
                        scheduler.Dispose();
                        returned.TrySetResult(true);
                    },
                    CancellationToken.None);

                await CompletesWithin(returned.Task, 1000);
            }
        }

        [Test]
        public async Task IgnoreLateReadAfterSubscriptionKeyReuse()
        {
            const string KEY = "reused";
            var interval = TimeSpan.FromMinutes(1);
            var deadline = TimeSpan.FromSeconds(5);
            using var client = new PollingClient("same-device") { BlockReads = true };
            await using var scheduler = new PollingScheduler();
            var request = Request(KEY, client.DeviceId, interval);
            var old_calls = 0;
            var replacement = NewSignal();
            try
            {
                await scheduler.SubscribeAsync(client, request,
                    (_, _) => Interlocked.Increment(ref old_calls), default);
                await client.ReadStarted.Task.WaitAsync(deadline);
                // 保留另一条订阅，使旧请求与同名新订阅位于同一个设备轮询循环。
                var keeper = Request("keeper", client.DeviceId, interval);
                await scheduler.SubscribeAsync(client, keeper, null, default);
                await scheduler.UnsubscribeAsync(KEY, default);
                await scheduler.SubscribeAsync(client, request,
                    (_, _) => replacement.TrySetResult(true), default);
            }
            finally
            {
                client.ReleaseRead.TrySetResult(true);
            }

            await replacement.Task.WaitAsync(deadline);
            Assert.That(Volatile.Read(ref old_calls), Is.Zero);
        }

        [Test]
        public async Task ExpireSpecializedReadInQueueWithoutDispatch()
        {
            const int BUDGET_MS = 100;
            using var client = new NonCooperativeClient(new RecordingLogger(), BUDGET_MS);
            var request = new ReadRequest(client.DeviceId, "blocked", DataType.Int16);
            await client.ReadAsync(request, default);
            using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            try
            {
                Assert.ThrowsAsync<InduLinkQueueTimeoutException>(() =>
                    client.ReadSpecialAsync(request, stop.Token));
                Assert.That(client.SecondReadEntered.Task.IsCompleted, Is.False);
                var snapshot = client.GetDiagnosticSnapshot();
                Assert.That(snapshot.QueueTimeoutCount, Is.EqualTo(1));
                var failure = snapshot.MostRecentFailure;
                Assert.That(failure.IsQueueTimeout, Is.True);
                Assert.That(failure.IsTimeout, Is.True);
                Assert.That(failure.ElapsedMilliseconds,
                    Is.EqualTo(snapshot.LastOperationElapsedMilliseconds));
            }
            finally
            {
                client.FirstRead.TrySetResult(true);
            }
        }

        [Test]
        public async Task KeepDriverLockedAfterSpecializedReadTimeout()
        {
            const int BUDGET_MS = 100;
            using var client = new NonCooperativeClient(new RecordingLogger(), BUDGET_MS);
            var request = new ReadRequest(client.DeviceId, "special", DataType.Int16);
            var deadline = TimeSpan.FromSeconds(2);
            try
            {
                Assert.ThrowsAsync<InduLinkTimeoutException>(() =>
                    client.ReadSpecialAsync(request, default).WaitAsync(deadline));
                var result = await client.ReadAsync(request, default);
                Assert.That(result.Quality, Is.EqualTo(QualityStatus.Bad));
                Assert.That(client.SecondReadEntered.Task.IsCompleted, Is.False);
                Assert.That(client.TimeoutCleanupCalls, Is.EqualTo(1));
            }
            finally
            {
                client.FirstRead.TrySetResult(true);
            }

            var fresh = await client.ReadSpecialAsync(request, default);
            Assert.That(fresh.Quality, Is.EqualTo(QualityStatus.Good));
        }

        [Test]
        public async Task KeepExternalBufferOwnedUntilDriverReturns()
        {
            const int BUDGET_MS = 100;
            const int RELEASE_MS = 250;
            using var client = new NonCooperativeClient(new RecordingLogger(), BUDGET_MS);
            var request = new ReadRequest(client.DeviceId, "external", DataType.Int16);
            var read = client.ReadInPlaceAsync(request);
            try
            {
                // 模拟驱动忽略取消并继续写入外部对象，不能提前返回控制权。
                await Task.Delay(RELEASE_MS);
                Assert.That(read.IsCompleted, Is.False);
            }
            finally
            {
                client.FirstRead.TrySetResult(true);
            }

            Assert.ThrowsAsync<InduLinkTimeoutException>(() => read);
            Assert.That(client.TimeoutCleanupCalls, Is.EqualTo(1));
        }

        [Test]
        public async Task DistinguishDispatchedAndQueuedSpecialWrites()
        {
            const int BUDGET_MS = 100;
            using var client = new NonCooperativeClient(new RecordingLogger(), BUDGET_MS);
            var release = NewSignal();
            client.WriteGate = release.Task;
            var deadline = TimeSpan.FromSeconds(3);
            try
            {
                // 首条写入在驱动内超时，第二条连锁都没拿到，两者不能报告同一种错误。
                Assert.ThrowsAsync<InduLinkWriteUncertainException>(() =>
                    client.WriteSpecialAsync().WaitAsync(deadline));
                Assert.ThrowsAsync<InduLinkQueueTimeoutException>(() =>
                    client.WriteSpecialAsync().WaitAsync(deadline));
                Assert.That(client.WriteCalls, Is.EqualTo(1));
                Assert.That(client.TimeoutCleanupCalls, Is.EqualTo(1));
            }
            finally
            {
                release.TrySetResult(true);
            }
            await client.WriteSpecialAsync().WaitAsync(deadline);
            Assert.That(client.WriteCalls, Is.EqualTo(2));
            Assert.That(client.GetDiagnosticSnapshot().QueueTimeoutCount, Is.EqualTo(1));
        }

        [Test]
        public async Task StopExpiredBatchBeforeNextWrite()
        {
            const int TIMEOUT_MS = 100;
            using var client = new NonCooperativeClient(new RecordingLogger(), TIMEOUT_MS);
            var release = NewSignal();
            client.WriteGate = release.Task;
            var writes = new[]
            {
                new WriteRequest(client.DeviceId, "first", DataType.Int16, 1),
                new WriteRequest(client.DeviceId, "expired", DataType.Int16, 1)
            };
            try
            {
                Assert.ThrowsAsync<InduLinkWriteUncertainException>(() =>
                    client.WriteManyAsync(writes, CancellationToken.None));
                Assert.That(client.WriteCalls, Is.EqualTo(1));
            }
            finally
            {
                release.TrySetResult(true);
            }

            // 断开连接共用通信锁，返回时迟到的驱动任务已结束。
            await client.DisconnectAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
            Assert.That(client.WriteCalls, Is.EqualTo(1));
        }

        [Test]
        public async Task MarkLateSampleBadAndContinueWithinBatchBudget()
        {
            const int BATCH_MS = 5000;
            const int ITEM_MS = 50;
            const int RELEASE_MS = 200;
            using var client = new NonCooperativeClient(new RecordingLogger(), BATCH_MS);
            var timeout = TimeSpan.FromMilliseconds(ITEM_MS);
            var reads = new[]
            {
                new ReadRequest(client.DeviceId, "late", DataType.Int16, timeout: timeout),
                new ReadRequest(client.DeviceId, "next", DataType.Int16)
            };

            // 首项超时仍有剩余批次预算，后续正常点位应保持有效。
            var batch = client.ReadManyAsync(reads, CancellationToken.None);
            await Task.Delay(RELEASE_MS);
            client.FirstRead.TrySetResult(true);
            var result = await batch;
            Assert.That(result.Values[0].Quality, Is.EqualTo(QualityStatus.Bad));
            Assert.That(result.Values[1].Quality, Is.EqualTo(QualityStatus.Good));
        }

        [Test]
        public async Task DrainExpiredQueueWithoutStartingMoreDriverTasks()
        {
            const int TIMEOUT_MS = 100;
            const int REQUESTS = 256;
            using var client = new NonCooperativeClient(new RecordingLogger(), TIMEOUT_MS);
            var read = new ReadRequest(client.DeviceId, "blocked", DataType.Int16);
            try
            {
                // 首次调用超时后驱动仍占用连接，下一波请求应全部在排队阶段结束。
                await client.ReadAsync(read, CancellationToken.None);
                var pending = new Task<DataValue>[REQUESTS];
                for (int i = 0; i < REQUESTS; i++)
                    pending[i] = client.ReadAsync(read, CancellationToken.None);
                await Task.WhenAll(pending).WaitAsync(TimeSpan.FromSeconds(5));
                var snapshot = client.GetDiagnosticSnapshot();
                Assert.That(snapshot.QueueTimeoutCount, Is.EqualTo(REQUESTS));
                Assert.That(snapshot.WaitingOperations, Is.Zero);
                Assert.That(client.SecondReadEntered.Task.IsCompleted, Is.False);
                Assert.That(client.MaximumConcurrentCoreCalls, Is.EqualTo(1));
            }
            finally
            {
                client.FirstRead.TrySetResult(true);
            }
        }

        [Test]
        public async Task Timeout_KeepsFollowingOperationOutUntilCoreTaskActuallyEnds()
        {
            var logger = new RecordingLogger();
            using (var client = new NonCooperativeClient(logger, 35))
            {
                var first = await client.ReadAsync(
                    new ReadRequest(client.DeviceId, "first", DataType.Int16),
                    CancellationToken.None);
                Assert.AreEqual(QualityStatus.Bad, first.Quality);
                Assert.AreEqual(1, client.TimeoutCleanupCalls);

                // 短预算请求不得在底层恢复后补发，长预算请求仍需等待同一把锁。
                var write = new WriteRequest(client.DeviceId, "expired", DataType.Int16, 1);
                Assert.ThrowsAsync<InduLinkQueueTimeoutException>(
                    () => client.WriteAsync(write, CancellationToken.None));
                Assert.AreEqual(1, client.GetDiagnosticSnapshot().QueueTimeoutCount);
                Assert.AreEqual(0, client.GetDiagnosticSnapshot().WaitingOperations);
                var secondTask = client.ReadAsync(
                    new ReadRequest(client.DeviceId, "second", DataType.Int16,
                        timeout: TimeSpan.FromSeconds(1)),
                    CancellationToken.None);

                await Task.Delay(100);
                Assert.IsFalse(client.SecondReadEntered.Task.IsCompleted,
                    "The next operation must remain outside the core while the timed-out task is still running.");
                Assert.AreEqual(1, client.MaximumConcurrentCoreCalls);

                client.FirstRead.TrySetException(new InvalidOperationException("late failure"));
                var second = await CompletesWithin(secondTask, 1000);

                Assert.AreEqual(QualityStatus.Good, second.Quality);
                Assert.AreEqual(0, client.WriteCalls);
                Assert.AreEqual(1, client.MaximumConcurrentCoreCalls);
                await CompletesWithin(logger.LateFailureLogged.Task, 1000);
                StringAssert.Contains("Late read core task failed", logger.LastErrorMessage);
            }
        }

        [Test]
        public async Task ClientDisposeAsync_WaitsForNonCooperativeCoreWithoutBlockingCaller()
        {
            var client = new NonCooperativeClient(new RecordingLogger(), 35);
            var result = await client.ReadAsync(
                new ReadRequest(client.DeviceId, "blocked", DataType.Int16),
                CancellationToken.None);
            Assert.AreEqual(QualityStatus.Bad, result.Quality);

            var disposeTask = client.DisposeAsync().AsTask();
            Assert.IsFalse(disposeTask.IsCompleted,
                "DisposeAsync should yield while the timed-out core operation still owns the connection lock.");

            client.FirstRead.TrySetResult(true);
            await CompletesWithin(disposeTask, 1000);
        }

        [Test]
        public async Task ClientDisposeAsync_StopsWaitingAfterConfiguredBudget()
        {
            var client = new NonCooperativeClient(new RecordingLogger(), 35, TimeSpan.FromMilliseconds(100));
            var result = await client.ReadAsync(
                new ReadRequest(client.DeviceId, "blocked", DataType.Int16),
                CancellationToken.None);
            Assert.AreEqual(QualityStatus.Bad, result.Quality);

            var disposeTask = client.DisposeAsync().AsTask();
            await CompletesWithin(disposeTask, 1000);
            Assert.IsFalse(client.DisposeCompleted.Task.IsCompleted,
                "DisposeCore must not run while the non-cooperative core operation still owns the connection lock.");

            client.FirstRead.TrySetResult(true);
            await CompletesWithin(client.DisposeCompleted.Task, 1000);
        }

        private static SubscriptionRequest Request(string key, string deviceId, TimeSpan interval)
        {
            return new SubscriptionRequest(
                key,
                deviceId,
                new[] { new ReadRequest(deviceId, "D0", DataType.Int16) },
                interval,
                false);
        }

        private static TaskCompletionSource<bool> NewSignal()
        {
            return new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        private static async Task CompletesWithin(Task task, int milliseconds)
        {
            var completed = await Task.WhenAny(task, Task.Delay(milliseconds));
            Assert.AreSame(task, completed, "Operation did not complete within {0}ms.", milliseconds);
            await task;
        }

        private static async Task<T> CompletesWithin<T>(Task<T> task, int milliseconds)
        {
            await CompletesWithin((Task)task, milliseconds);
            return await task;
        }

        private static async Task EventuallyAsync(Func<bool> condition, int milliseconds)
        {
            var deadline = DateTime.UtcNow.AddMilliseconds(milliseconds);
            while (!condition() && DateTime.UtcNow < deadline)
                await Task.Delay(10);
        }

        private static int GetWorkerCount(PollingScheduler scheduler)
        {
            var field = typeof(PollingScheduler).GetField("_workers", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            var workers = field.GetValue(scheduler);
            var count = workers.GetType().GetProperty("Count");
            Assert.NotNull(count);
            return (int)count.GetValue(workers, null);
        }

        private sealed class PollingClient : IInduLinkClient, IProtocolCapabilityProvider
        {
            public PollingClient(string deviceId)
            {
                DeviceId = deviceId;
                Capabilities = new ProtocolCapabilities(
                    ProtocolKind.ModbusTcp,
                    "Polling test",
                    maxReadItems: 100,
                    maxWriteItems: 100,
                    maxAddressSpan: 100,
                    recommendedMinPollingInterval: TimeSpan.FromMilliseconds(10));
            }

            public string DeviceId { get; private set; }
            public ProtocolKind Kind { get { return ProtocolKind.ModbusTcp; } }
            public bool IsConnected { get { return true; } }
            public ProtocolCapabilities Capabilities { get; private set; }
            public CancellationToken ReadToken { get; private set; }
            public bool BlockReads { get; set; }
            public Func<object> ReadValue { get; set; }
            public TaskCompletionSource<bool> ReadStarted { get; } = NewSignal();
            public TaskCompletionSource<bool> ReleaseRead { get; } = NewSignal();

            public Task ConnectAsync(CancellationToken token) { return Task.CompletedTask; }
            public Task DisconnectAsync(CancellationToken token) { return Task.CompletedTask; }
            public Task<DataValue> ReadAsync(ReadRequest request, CancellationToken token)
            {
                return Task.FromResult(Good(request.Address));
            }

            public async Task<BatchReadResult> ReadManyAsync(IReadOnlyCollection<ReadRequest> requests, CancellationToken token)
            {
                ReadToken = token;
                ReadStarted.TrySetResult(true);
                if (BlockReads)
                    await ReleaseRead.Task.ConfigureAwait(false);

                var values = new List<DataValue>();
                foreach (var request in requests)
                {
                    values.Add(ReadValue == null ? Good(request.Address) : new DataValue(
                        request.Address, request.DataType, ReadValue(), null,
                        QualityStatus.Good, DateTimeOffset.UtcNow, null));
                }
                return new BatchReadResult(values);
            }

            public Task WriteAsync(WriteRequest request, CancellationToken token) { return Task.CompletedTask; }
            public Task WriteManyAsync(IReadOnlyCollection<WriteRequest> requests, CancellationToken token) { return Task.CompletedTask; }
            public Task<string> SubscribeAsync(SubscriptionRequest request, EventHandler<SubscriptionEvent> handler, CancellationToken token)
            {
                return Task.FromResult(request.SubscriptionKey);
            }
            public Task UnsubscribeAsync(string subscriptionId, CancellationToken token) { return Task.CompletedTask; }
            public HealthSnapshot GetHealth() { return new HealthSnapshot(ConnectionStatus.Connected, null, 0, null); }
            public void Dispose() { ReleaseRead.TrySetResult(true); }
        }

        private sealed class NonCooperativeClient : InduLinkClientBase
        {
            private readonly TimeSpan? _disposeWaitTimeout;
            private int _readCalls;
            private int _activeCoreCalls;
            private int _maximumConcurrentCoreCalls;

            public NonCooperativeClient(IInduLinkLogger logger, int timeoutMilliseconds, TimeSpan? disposeWaitTimeout = null)
                : base("timeout-device", ProtocolKind.ModbusTcp, new PollingScheduler(), logger, timeoutMilliseconds)
            {
                _disposeWaitTimeout = disposeWaitTimeout;
            }

            public TaskCompletionSource<bool> FirstRead { get; } = NewSignal();
            public TaskCompletionSource<bool> SecondReadEntered { get; } = NewSignal();
            public TaskCompletionSource<bool> DisposeCompleted { get; } = NewSignal();
            // 专用接口与通用读写必须使用同一把通信锁。
            public Task<DataValue> ReadSpecialAsync(ReadRequest request, CancellationToken token)
            {
                return ExecuteExclusiveAsync(inner => ReadCoreAsync(request, inner), token);
            }

            public Task<DataValue> ReadInPlaceAsync(ReadRequest request)
            {
                return ExecuteProtocolReadAsync(token => ReadCoreAsync(request, token),
                    default, has_external_buffer: true);
            }

            public Task WriteSpecialAsync()
            {
                var request = new WriteRequest(DeviceId, "special", DataType.Int16, 1);
                return ExecuteExclusiveWriteAsync(token => WriteCoreAsync(request, token), default);
            }

            public Task WriteGate { get; set; } = Task.CompletedTask;
            public int WriteCalls { get; private set; }
            public int TimeoutCleanupCalls { get; private set; }
            public int MaximumConcurrentCoreCalls { get { return Volatile.Read(ref _maximumConcurrentCoreCalls); } }
            public override bool IsConnected { get { return true; } }
            protected override TimeSpan DisposeWaitTimeout
            {
                get { return _disposeWaitTimeout ?? base.DisposeWaitTimeout; }
            }

            protected override Task ConnectCoreAsync(CancellationToken cancellationToken) { return Task.CompletedTask; }
            protected override Task DisconnectCoreAsync(CancellationToken cancellationToken) { return Task.CompletedTask; }

            protected override async Task<DataValue> ReadCoreAsync(ReadRequest request, CancellationToken cancellationToken)
            {
                var active = Interlocked.Increment(ref _activeCoreCalls);
                UpdateMaximum(active);
                try
                {
                    if (Interlocked.Increment(ref _readCalls) == 1)
                        await FirstRead.Task.ConfigureAwait(false);
                    else
                        SecondReadEntered.TrySetResult(true);

                    return Good(request.Address);
                }
                finally
                {
                    Interlocked.Decrement(ref _activeCoreCalls);
                }
            }

            protected override Task WriteCoreAsync(
                WriteRequest request, CancellationToken cancellationToken)
            {
                WriteCalls++;
                return WriteGate;
            }

            protected override void OnOperationTimeout()
            {
                TimeoutCleanupCalls++;
            }

            protected override void DisposeCore()
            {
                DisposeCompleted.TrySetResult(true);
            }

            private void UpdateMaximum(int value)
            {
                while (true)
                {
                    var current = Volatile.Read(ref _maximumConcurrentCoreCalls);
                    if (current >= value || Interlocked.CompareExchange(ref _maximumConcurrentCoreCalls, value, current) == current)
                        return;
                }
            }
        }

        private sealed class RecordingLogger : IInduLinkLogger
        {
            public TaskCompletionSource<bool> LateFailureLogged { get; } = NewSignal();
            public string LastErrorMessage { get; private set; }
            public void Trace(string message) { }
            public void Info(string message) { }
            public void Warn(string message) { }
            public void Error(string message, Exception exception)
            {
                if (message != null && message.IndexOf("Late ", StringComparison.Ordinal) >= 0)
                {
                    LastErrorMessage = message;
                    LateFailureLogged.TrySetResult(true);
                }
            }
        }

        private static DataValue Good(string address)
        {
            return new DataValue(address, DataType.Int16, (short)1, null, QualityStatus.Good, DateTimeOffset.UtcNow, null);
        }
    }
}
