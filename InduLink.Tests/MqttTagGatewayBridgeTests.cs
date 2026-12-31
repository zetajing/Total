using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Protocols.Mqtt;
using InduLink.Runtime;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace InduLink.Tests
{
    [TestFixture]
    public sealed class MqttTagGatewayBridgeTests
    {
        [Test]
        public async Task BridgePublishesSnapshotChangesAndCommandResponses()
        {
            var broker = new FakeBroker();
            var gateway = new FakeTagGateway();
            using (var bridge = new MqttTagGatewayBridge(broker, gateway, new MqttTagGatewayOptions
            {
                HeartbeatInterval = TimeSpan.FromHours(1),
            }))
            {
                await bridge.StartAsync(CancellationToken.None);
                Assert.That(broker.Publications.Any(item => item.Topic == "industrial/v1/devices/plc/tags/Value" && item.Retain), Is.True);

                gateway.RaiseValue(8);
                await WaitUntilAsync(() => broker.Publications.Count(item => item.Topic.EndsWith("/tags/Value", StringComparison.Ordinal)) >= 2);
                var afterFirstChange = broker.Publications.Count;
                gateway.RaiseValue(8);
                await Task.Delay(100);
                Assert.AreEqual(afterFirstChange, broker.Publications.Count, "Unchanged values must not be published twice.");

                broker.RaiseMessage(
                    "client-one",
                    "industrial/v1/requests/client-one/read",
                    "{\"correlationId\":\"read-1\",\"items\":[{\"device\":\"plc\",\"tag\":\"Value\"}]}");
                await WaitUntilAsync(() => broker.Publications.Any(item => item.Topic == "industrial/v1/responses/client-one/read-1"));
                var response = broker.Publications.Last(item => item.Topic == "industrial/v1/responses/client-one/read-1");
                Assert.That(Encoding.UTF8.GetString(response.Payload), Does.Contain("readResult"));

                await bridge.StopAsync(CancellationToken.None);
                Assert.IsFalse(bridge.IsRunning);
            }
        }

        [Test]
        public void TopicAclRestrictsCommandsAndResponsesToTheSameClient()
        {
            Assert.IsTrue(MqttTagGatewayBridge.IsClientPublishAllowed("industrial/v1", "client one",
                "industrial/v1/requests/client%20one/read"));
            Assert.IsFalse(MqttTagGatewayBridge.IsClientPublishAllowed("industrial/v1", "client one",
                "industrial/v1/requests/other/write"));
            Assert.IsTrue(MqttTagGatewayBridge.IsClientSubscriptionAllowed("industrial/v1", "client one",
                "industrial/v1/responses/client%20one/#"));
            Assert.IsTrue(MqttTagGatewayBridge.IsClientSubscriptionAllowed("industrial/v1", "client one",
                "industrial/v1/devices/#"));
            Assert.IsFalse(MqttTagGatewayBridge.IsClientSubscriptionAllowed("industrial/v1", "client one",
                "industrial/v1/responses/other/#"));
        }

        [Test]
        public async Task OversizedCommandIsRejectedBeforeCallingTagGateway()
        {
            var broker = new FakeBroker();
            var gateway = new FakeTagGateway();
            using (var bridge = new MqttTagGatewayBridge(broker, gateway, new MqttTagGatewayOptions
            {
                HeartbeatInterval = TimeSpan.FromHours(1),
                MaxCommandPayloadBytes = 16,
            }))
            {
                await bridge.StartAsync(CancellationToken.None);
                var baselineReads = gateway.ReadCallCount;
                broker.RaiseMessage("client-one", "industrial/v1/requests/client-one/read", new byte[17]);
                await Task.Delay(100);
                Assert.AreEqual(baselineReads, gateway.ReadCallCount);
                await bridge.StopAsync(CancellationToken.None);
            }
        }

        [Test]
        public async Task FailedValuePublicationDoesNotSuppressRetryForSameValue()
        {
            var broker = new FakeBroker();
            var gateway = new FakeTagGateway();
            using (var bridge = new MqttTagGatewayBridge(broker, gateway, new MqttTagGatewayOptions
            {
                HeartbeatInterval = TimeSpan.FromHours(1),
            }))
            {
                await bridge.StartAsync(CancellationToken.None);
                broker.FailNextPublication();
                gateway.RaiseValue(8);
                await WaitUntilAsync(() => broker.FailedPublicationCount >= 1);

                gateway.RaiseValue(8);
                await WaitUntilAsync(() => broker.Publications.Count(item => item.Topic.EndsWith("/tags/Value", StringComparison.Ordinal)) >= 2);
                Assert.GreaterOrEqual(broker.Publications.Count(item => item.Topic.EndsWith("/tags/Value", StringComparison.Ordinal)), 2);
                await bridge.StopAsync(CancellationToken.None);
            }
        }

        [Test]
        public async Task DelayedBatchCannotOverwriteNewerRetainedValue()
        {
            var blocked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var broker = new FakeBroker
            {
                BeforePublish = (topic, token) =>
                {
                    if (!topic.EndsWith("/tags/Slow")) return Task.CompletedTask;
                    blocked.TrySetResult();
                    return release.Task.WaitAsync(token);
                }
            };
            var gateway = new FakeTagGateway();
            using var bridge = new MqttTagGatewayBridge(broker, gateway);
            await bridge.StartAsync(CancellationToken.None);
            gateway.RaiseBatch(("Slow", 1), ("Value", 8), ("Done", 1));
            try
            {
                await blocked.Task.WaitAsync(TimeSpan.FromSeconds(3));
                gateway.RaiseValue(9);
                await WaitUntilAsync(() => broker.Publications.Any(p => p.Topic.EndsWith("/tags/Value") && p.Value == 9));
            }
            finally { release.TrySetResult(); }

            await WaitUntilAsync(() => broker.Publications.Any(p => p.Topic.EndsWith("/tags/Done")));
            CollectionAssert.AreEquivalent(new[] { 7, 9 }, broker.Publications
                .Where(p => p.Retain && p.Topic.EndsWith("/tags/Value")).Select(p => p.Value));
        }

        [Test]
        public async Task FailedWriteResponseRetriesOnlyTheOriginalResult()
        {
            var broker = new FakeBroker();
            var gateway = new FakeTagGateway();
            using var bridge = new MqttTagGatewayBridge(broker, gateway);
            await bridge.StartAsync(CancellationToken.None);
            broker.FailNextPublication();
            broker.RaiseMessage("client", "industrial/v1/requests/client/write",
                @"{""correlationId"":""w1"",""items"":[{""device"":""plc"",""tag"":""Value"",""value"":8}]}");
            const string topic = "industrial/v1/responses/client/w1";
            await WaitUntilAsync(() => broker.Publications.Any(p => p.Topic == topic));
            var result = JObject.Parse(Encoding.UTF8.GetString(broker.Publications.Single(p => p.Topic == topic).Payload));
            Assert.AreEqual(1, broker.FailedPublicationCount);
            Assert.AreEqual(1, gateway.WriteCallCount);
            Assert.AreEqual("writeResult", (string)result["type"]);
            Assert.IsTrue((bool)result["items"][0]["succeeded"]);
        }

        [Test]
        public async Task ValueComparisonDetectsArrayChangesAndQualityChanges()
        {
            var broker = new FakeBroker();
            var gateway = new FakeTagGateway();
            using var bridge = new MqttTagGatewayBridge(broker, gateway, new MqttTagGatewayOptions { MaxConcurrentCommands = 1 });
            await bridge.StartAsync(CancellationToken.None);
            var bytes = new byte[] { 1, 2 };
            int Sent() => broker.Publications.Count(p => p.Topic.EndsWith("/tags/Bytes"));
            gateway.RaiseBytes(bytes, QualityStatus.Good);
            await WaitUntilAsync(() => Sent() == 1);
            gateway.RaiseBytes(new byte[] { 1, 2 }, QualityStatus.Good);
            bytes[1] = 3;
            gateway.RaiseBytes(bytes, QualityStatus.Good);
            gateway.RaiseBytes(bytes, QualityStatus.Bad);
            gateway.RaiseBatch(("Done", 1));
            await WaitUntilAsync(() => broker.Publications.Any(p => p.Topic.EndsWith("/tags/Done")));
            Assert.AreEqual(3, Sent());
            Assert.IsTrue(broker.Publications.Any(p => p.Topic.EndsWith("/tags/Bytes") && p.Text.Contains("bad")));
        }

        [Test]
        public async Task StopDiscardsQueuedWritesAndRestartUsesNewWorkers()
        {
            var broker = new FakeBroker();
            var gateway = new FakeTagGateway { WriteDelay = Task.Delay(Timeout.Infinite) };
            using var bridge = new MqttTagGatewayBridge(broker, gateway, new MqttTagGatewayOptions
            {
                MaxConcurrentCommands = 1, MaxPendingWorkItems = 2
            });
            await bridge.StartAsync(CancellationToken.None);
            const string topic = "industrial/v1/requests/a/write";
            broker.RaiseMessage("a", topic, Command("active"));
            await WaitUntilAsync(() => gateway.WriteCallCount == 1);
            broker.RaiseMessage("a", topic, Command("queued"));
            await bridge.StopAsync(CancellationToken.None);
            Assert.AreEqual(1, gateway.WriteCallCount);
            gateway.WriteDelay = Task.CompletedTask;
            await bridge.StartAsync(CancellationToken.None);
            broker.RaiseMessage("a", topic, Command("new"));
            await WaitUntilAsync(() => broker.Publications.Any(p => p.Topic.EndsWith("/new")));
            Assert.AreEqual(2, gateway.WriteCallCount);
        }

        [Test]
        public async Task ConcurrentDuplicateWritesShareResultAndRejectConflictingPayload()
        {
            var broker = new FakeBroker();
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var gateway = new FakeTagGateway { WriteDelay = release.Task };
            using var bridge = new MqttTagGatewayBridge(broker, gateway, new MqttTagGatewayOptions
            {
                EnableCommandDeduplication = true, MaxCachedCommands = 1
            });
            await bridge.StartAsync(CancellationToken.None);
            const string topic = "industrial/v1/requests/a/write";
            const string response = "industrial/v1/responses/a/id";
            const string command = @"{""correlationId"":""id"",""items"":[{""device"":""plc"",""tag"":""Value"",""value"":5}]}";
            try
            {
                broker.RaiseMessage("a", topic, command);
                await WaitUntilAsync(() => gateway.WriteCallCount == 1);
                broker.RaiseMessage("a", topic, command);
                broker.RaiseMessage("a", topic, command.Replace("5", "6"));
                broker.RaiseMessage("a", topic, command.Replace("id", "other"));
                await WaitUntilAsync(() => broker.Publications.Any(p => p.Topic == response && p.Text.Contains("correlation_conflict"))
                    && broker.Publications.Any(p => p.Topic.EndsWith("/other") && p.Text.Contains("command_cache_full")));
                Assert.AreEqual(1, gateway.WriteCallCount);
            }
            finally { release.TrySetResult(); }

            await WaitUntilAsync(() => broker.Publications.Count(p => p.Topic == response && p.Text.Contains("writeResult")) == 2);
            broker.RaiseMessage("a", topic, command);
            await WaitUntilAsync(() => broker.Publications.Count(p => p.Topic == response && p.Text.Contains("writeResult")) == 3);
            Assert.AreEqual(1, gateway.WriteCallCount);
            Assert.AreEqual(1, broker.Publications.Where(p => p.Topic == response && p.Text.Contains("writeResult"))
                .Select(p => p.Text).Distinct().Count());
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task WriteDeduplicationIsOptionalAndScopedToClient(bool enabled)
        {
            var broker = new FakeBroker();
            var gateway = new FakeTagGateway();
            using var bridge = new MqttTagGatewayBridge(broker, gateway,
                new MqttTagGatewayOptions { EnableCommandDeduplication = enabled });
            await bridge.StartAsync(CancellationToken.None);
            foreach (var client in new[] { "a", "a", "b" })
                broker.RaiseMessage(client, $"industrial/v1/requests/{client}/write", Command("same"));
            await WaitUntilAsync(() => broker.Publications.Count(p => p.Topic.EndsWith("/same")) == 3);
            Assert.AreEqual(enabled ? 2 : 3, gateway.WriteCallCount);
        }

        [Test]
        public async Task ExpiredResultReleasesCacheSlotAndMissingIdIsRejected()
        {
            var broker = new FakeBroker();
            var gateway = new FakeTagGateway();
            using var bridge = new MqttTagGatewayBridge(broker, gateway, new MqttTagGatewayOptions
            {
                EnableCommandDeduplication = true, MaxCachedCommands = 1, CommandCacheDuration = TimeSpan.FromMilliseconds(25)
            });
            await bridge.StartAsync(CancellationToken.None);
            const string topic = "industrial/v1/requests/a/write";
            broker.RaiseMessage("a", topic, Command(""));
            await WaitUntilAsync(() => broker.Publications.Any(p => p.Text.Contains("missing_correlation_id")));
            Assert.AreEqual(0, gateway.WriteCallCount);
            broker.RaiseMessage("a", topic, Command("first"));
            await WaitUntilAsync(() => broker.Publications.Any(p => p.Topic.EndsWith("/first")));
            await Task.Delay(60);
            broker.RaiseMessage("a", topic, Command("second"));
            await WaitUntilAsync(() => broker.Publications.Any(p => p.Topic.EndsWith("/second") && p.Text.Contains("writeResult")));
            Assert.AreEqual(2, gateway.WriteCallCount);
        }

        [Test]
        public async Task HeartbeatResumesAfterTransientPublishFailure()
        {
            var broker = new FakeBroker();
            var attempts = 0;
            broker.BeforePublish = (topic, _) =>
            {
                if (topic.EndsWith("/gateway/heartbeat") && Interlocked.Increment(ref attempts) == 1)
                    throw new InvalidOperationException("Simulated heartbeat failure.");
                return Task.CompletedTask;
            };
            using var bridge = new MqttTagGatewayBridge(broker, new FakeTagGateway(),
                new MqttTagGatewayOptions { HeartbeatInterval = TimeSpan.FromMilliseconds(50) });
            await bridge.StartAsync(CancellationToken.None);
            await WaitUntilAsync(() => broker.Publications.Any(p => p.Topic.EndsWith("/gateway/heartbeat")));
            Assert.GreaterOrEqual(Volatile.Read(ref attempts), 2);
            Assert.IsTrue(bridge.IsRunning);
        }

        [Test]
        public async Task CommandTopicClientMustMatchConnectedClientEvenWithoutBrokerAcl()
        {
            var broker = new FakeBroker();
            var gateway = new FakeTagGateway();
            using (var bridge = new MqttTagGatewayBridge(broker, gateway, new MqttTagGatewayOptions
            {
                HeartbeatInterval = TimeSpan.FromHours(1),
            }))
            {
                await bridge.StartAsync(CancellationToken.None);
                var baselineReads = gateway.ReadCallCount;
                broker.RaiseMessage("attacker", "industrial/v1/requests/victim/read", Command("spoofed"));
                await Task.Delay(100);
                Assert.AreEqual(baselineReads, gateway.ReadCallCount);
                Assert.IsFalse(broker.Publications.Any(item => item.Topic.Contains("/responses/victim/")));
                await bridge.StopAsync(CancellationToken.None);
            }
        }

        [Test]
        public async Task BlockedSnapshotDoesNotHoldOtherDevicesOrOverwriteLiveValue()
        {
            var broker = new FakeBroker();
            var gateway = new FakeTagGateway
            {
                Devices = new[]
                {
                    new TagGatewayDevice("plc", ConnectionStatus.Connected, DateTimeOffset.UtcNow, 0, null),
                    new TagGatewayDevice("other", ConnectionStatus.Connected, DateTimeOffset.UtcNow, 0, null)
                }
            };
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            gateway.ReadDelay = release.Task;
            using var bridge = new MqttTagGatewayBridge(broker, gateway, new MqttTagGatewayOptions());
            var starting = bridge.StartAsync(CancellationToken.None);
            try
            {
                await WaitUntilAsync(() => broker.Publications.Any(item => item.Topic.EndsWith("/other/tags/Value")));
                Assert.IsTrue(broker.Publications.Any(item => item.Topic.EndsWith("/other/state")));
                gateway.RaiseValue(9);
                await WaitUntilAsync(() => broker.Publications.Any(item => item.Topic.EndsWith("/plc/tags/Value")));
                Assert.IsFalse(starting.IsCompleted);
            }
            finally
            {
                release.TrySetResult();
                await starting;
            }
            Assert.AreEqual(1, broker.Publications.Count(item => item.Topic.EndsWith("/plc/tags/Value")));
        }

        [Test]
        public async Task FullCommandQueueStillPublishesValuesAndStates()
        {
            var broker = new FakeBroker();
            var gateway = new FakeTagGateway();
            using var bridge = new MqttTagGatewayBridge(broker, gateway, new MqttTagGatewayOptions
            {
                MaxPendingWorkItems = 1,
                MaxConcurrentCommands = 1
            });
            await bridge.StartAsync(CancellationToken.None);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            gateway.ReadDelay = release.Task;
            try
            {
                broker.RaiseMessage("client-one", "industrial/v1/requests/client-one/read", Command("one"));
                await WaitUntilAsync(() => gateway.ReadCallCount == 2);
                gateway.RaiseValue(8);
                gateway.RaiseState();
                await WaitUntilAsync(() => broker.Publications.Count(item => item.Topic.EndsWith("/tags/Value")) == 2);
                await WaitUntilAsync(() => broker.Publications.Count(item => item.Topic.EndsWith("/state")) == 2);
            }
            finally
            {
                release.TrySetResult();
            }
        }

        [Test]
        public async Task WorkQueueRejectsItemsAboveConfiguredPendingLimit()
        {
            var broker = new FakeBroker();
            var gateway = new BlockingTagGateway();
            using (var bridge = new MqttTagGatewayBridge(broker, gateway, new MqttTagGatewayOptions
            {
                HeartbeatInterval = TimeSpan.FromHours(1),
                MaxPendingWorkItems = 2,
                MaxConcurrentCommands = 1,
                ShutdownTimeout = TimeSpan.FromSeconds(1),
            }))
            {
                await bridge.StartAsync(CancellationToken.None);
                broker.RaiseMessage("client-one", "industrial/v1/requests/client-one/read", Command("one"));
                broker.RaiseMessage("client-one", "industrial/v1/requests/client-one/read", Command("two"));
                broker.RaiseMessage("client-one", "industrial/v1/requests/client-one/read", Command("three"));
                await WaitUntilAsync(() => gateway.ReadCallCount == 1);

                gateway.CompleteReads();
                await WaitUntilAsync(() => gateway.ReadCallCount == 2);
                await Task.Delay(100);
                Assert.AreEqual(2, gateway.ReadCallCount, "The third command should be rejected when the bounded queue is full.");
                await bridge.StopAsync(CancellationToken.None);
            }
        }

        [Test]
        public async Task StopReturnsWithinShutdownTimeoutWhenGatewayIgnoresCancellation()
        {
            var broker = new FakeBroker();
            var gateway = new BlockingTagGateway();
            var bridge = new MqttTagGatewayBridge(broker, gateway, new MqttTagGatewayOptions
            {
                HeartbeatInterval = TimeSpan.FromHours(1),
                MaxPendingWorkItems = 2,
                MaxConcurrentCommands = 1,
                ShutdownTimeout = TimeSpan.FromMilliseconds(150),
            });
            try
            {
                await bridge.StartAsync(CancellationToken.None);
                broker.RaiseMessage("client-one", "industrial/v1/requests/client-one/read", Command("never"));
                await WaitUntilAsync(() => gateway.ReadCallCount == 1);

                var stopwatch = Stopwatch.StartNew();
                await bridge.StopAsync(CancellationToken.None);
                stopwatch.Stop();
                Assert.Less(stopwatch.Elapsed, TimeSpan.FromSeconds(1));
                Assert.IsFalse(bridge.IsRunning);
            }
            finally
            {
                gateway.CompleteReads();
                bridge.Dispose();
            }
        }

        [Test]
        public async Task DisposeReturnsWithinShutdownTimeoutWhenGatewayIgnoresCancellation()
        {
            var broker = new FakeBroker();
            var gateway = new BlockingTagGateway();
            var bridge = new MqttTagGatewayBridge(broker, gateway, new MqttTagGatewayOptions
            {
                HeartbeatInterval = TimeSpan.FromHours(1),
                MaxPendingWorkItems = 1,
                MaxConcurrentCommands = 1,
                ShutdownTimeout = TimeSpan.FromMilliseconds(150),
            });
            try
            {
                await bridge.StartAsync(CancellationToken.None);
                broker.RaiseMessage("client-one", "industrial/v1/requests/client-one/read", Command("dispose"));
                await WaitUntilAsync(() => gateway.ReadCallCount == 1);

                var stopwatch = Stopwatch.StartNew();
                bridge.Dispose();
                stopwatch.Stop();
                Assert.Less(stopwatch.Elapsed, TimeSpan.FromSeconds(1));
            }
            finally
            {
                gateway.CompleteReads();
                bridge.Dispose();
            }
        }

        private static string Command(string correlationId)
        {
            return "{\"correlationId\":\"" + correlationId + "\",\"items\":[{\"device\":\"plc\",\"tag\":\"Value\"}]}";
        }

        private static async Task WaitUntilAsync(Func<bool> predicate)
        {
            var timeout = DateTime.UtcNow.AddSeconds(3);
            while (!predicate() && DateTime.UtcNow < timeout) await Task.Delay(20);
            Assert.IsTrue(predicate(), "Timed out waiting for the asynchronous bridge operation.");
        }

        private sealed class FakeBroker : IMqttBrokerService
        {
            private int _failNextPublication;
            private int _failedPublicationCount;

            public MqttBrokerOptions Options { get; } = new MqttBrokerOptions();
            public bool IsRunning { get; private set; } = true;
            public ConcurrentBag<Publication> Publications { get; } = new ConcurrentBag<Publication>();
            public int FailedPublicationCount { get { return Volatile.Read(ref _failedPublicationCount); } }
            public event EventHandler Started;
            public event EventHandler Stopped;
            public event EventHandler<MqttBrokerClientEventArgs> ClientConnected;
            public event EventHandler<MqttBrokerClientEventArgs> ClientDisconnected;
            public event EventHandler<MqttBrokerMessageReceivedEventArgs> MessageReceived;
            public Task StartAsync(CancellationToken cancellationToken) { IsRunning = true; Started?.Invoke(this, EventArgs.Empty); return Task.CompletedTask; }
            public Task StopAsync(CancellationToken cancellationToken) { IsRunning = false; Stopped?.Invoke(this, EventArgs.Empty); return Task.CompletedTask; }
            public Func<string, CancellationToken, Task> BeforePublish { get; set; }
            public async Task PublishAsync(string topic, byte[] payload, int qualityOfService, bool retain, CancellationToken cancellationToken)
            {
                if (BeforePublish != null) await BeforePublish(topic, cancellationToken);
                if (Interlocked.Exchange(ref _failNextPublication, 0) != 0)
                {
                    Interlocked.Increment(ref _failedPublicationCount);
                    throw new InvalidOperationException("Simulated MQTT publish failure.");
                }
                Publications.Add(new Publication(topic, payload, retain));
            }

            public void FailNextPublication()
            {
                Interlocked.Exchange(ref _failNextPublication, 1);
            }
            public Task<IReadOnlyList<MqttBrokerClientSession>> GetClientsAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult((IReadOnlyList<MqttBrokerClientSession>)new MqttBrokerClientSession[0]);
            }
            public void RaiseMessage(string clientId, string topic, string payload)
            {
                RaiseMessage(clientId, topic, Encoding.UTF8.GetBytes(payload));
            }
            public void RaiseMessage(string clientId, string topic, byte[] payload)
            {
                MessageReceived?.Invoke(this, new MqttBrokerMessageReceivedEventArgs(clientId, topic, payload, 1, false));
            }
            public void Dispose() { }
#pragma warning disable CS0067
            private void KeepCompilerHappy()
            {
                ClientConnected?.Invoke(this, null);
                ClientDisconnected?.Invoke(this, null);
            }
#pragma warning restore CS0067
        }

        private sealed class Publication
        {
            public Publication(string topic, byte[] payload, bool retain)
            {
                Topic = topic;
                Payload = payload;
                Retain = retain;
            }
            public string Topic { get; }
            public byte[] Payload { get; }
            public bool Retain { get; }
            public string Text => Encoding.UTF8.GetString(Payload);
            public int Value => (int)JObject.Parse(Encoding.UTF8.GetString(Payload))["item"]["value"];
        }

        private sealed class FakeTagGateway : IInduLinkTagGateway
        {
            private int _readCallCount;
            private int _writeCallCount;
            public int WriteCallCount => Volatile.Read(ref _writeCallCount);
            public InduLinkTagGatewayOptions Options { get; } = new InduLinkTagGatewayOptions();
            public IReadOnlyList<TagGatewayDevice> Devices { get; init; } = new[]
            {
                new TagGatewayDevice("plc", ConnectionStatus.Connected, DateTimeOffset.UtcNow, 0, null),
            };
            public event EventHandler<TagGatewayValuesChangedEventArgs> ValuesChanged;
            public event EventHandler<TagGatewayDeviceStateChangedEventArgs> DeviceStateChanged;
            public int ReadCallCount { get { return Volatile.Read(ref _readCallCount); } }
            public IReadOnlyList<TagGatewayTag> GetTags(string deviceName)
            {
                return new[] { new TagGatewayTag("Value", DataType.Int16, 1, false, null) };
            }
            public Task ReadDelay { get; set; } = Task.CompletedTask;
            public Task WriteDelay { get; set; } = Task.CompletedTask;
            public void RaiseState() => DeviceStateChanged?.Invoke(this, new TagGatewayDeviceStateChangedEventArgs(Devices[0]));

            public async Task<IReadOnlyList<TagGatewayValue>> ReadAsync(IReadOnlyCollection<TagGatewayReadItem> items, CancellationToken cancellationToken = default)
            {
                Interlocked.Increment(ref _readCallCount);
                if (items.Any(item => item.DeviceName == "plc")) await ReadDelay.WaitAsync(cancellationToken);
                return items.Select(item => Value(7, item.DeviceName)).ToList();
            }
            public async Task<IReadOnlyList<TagGatewayWriteResult>> WriteAsync(IReadOnlyCollection<TagGatewayWriteItem> items, CancellationToken cancellationToken = default)
            {
                Interlocked.Increment(ref _writeCallCount);
                await WriteDelay.WaitAsync(cancellationToken);
                return items.Select(item => TagGatewayWriteResult.Success(item.DeviceName, item.TagName)).ToList();
            }
            public Task<TagGatewayValue> ReadAddressAsync(TagGatewayRawReadItem item, CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }
            public void RaiseValue(short value)
            {
                ValuesChanged?.Invoke(this, new TagGatewayValuesChangedEventArgs(new[] { Value(value) }, DateTimeOffset.UtcNow));
            }
            public void RaiseBytes(byte[] bytes, QualityStatus quality)
            {
                var item = new TagGatewayValue("plc", "Bytes", DataType.ByteArray, bytes, quality, DateTimeOffset.UtcNow, null, null);
                ValuesChanged?.Invoke(this, new TagGatewayValuesChangedEventArgs(new[] { item }, DateTimeOffset.UtcNow));
            }
            public void RaiseBatch(params (string Tag, short Number)[] items)
            {
                var values = items.Select(item => Value(item.Number, "plc", item.Tag)).ToArray();
                ValuesChanged?.Invoke(this, new TagGatewayValuesChangedEventArgs(values, DateTimeOffset.UtcNow));
            }
            private static TagGatewayValue Value(short value, string device = "plc", string tag = "Value")
            {
                return new TagGatewayValue(device, tag, DataType.Int16, value, QualityStatus.Good, DateTimeOffset.UtcNow, null, null);
            }
#pragma warning disable CS0067
            private void KeepCompilerHappy()
            {
                DeviceStateChanged?.Invoke(this, null);
            }
#pragma warning restore CS0067
        }

        private sealed class BlockingTagGateway : IInduLinkTagGateway
        {
            private readonly TaskCompletionSource<IReadOnlyList<TagGatewayValue>> _readCompletion =
                new TaskCompletionSource<IReadOnlyList<TagGatewayValue>>(TaskCreationOptions.RunContinuationsAsynchronously);
            private int _readCallCount;

            public InduLinkTagGatewayOptions Options { get; } = new InduLinkTagGatewayOptions();
            public IReadOnlyList<TagGatewayDevice> Devices { get; } = new TagGatewayDevice[0];
            public int ReadCallCount { get { return Volatile.Read(ref _readCallCount); } }
            public event EventHandler<TagGatewayValuesChangedEventArgs> ValuesChanged;
            public event EventHandler<TagGatewayDeviceStateChangedEventArgs> DeviceStateChanged;
            public IReadOnlyList<TagGatewayTag> GetTags(string deviceName) { return new TagGatewayTag[0]; }
            public Task<IReadOnlyList<TagGatewayValue>> ReadAsync(IReadOnlyCollection<TagGatewayReadItem> items, CancellationToken cancellationToken = default)
            {
                Interlocked.Increment(ref _readCallCount);
                return _readCompletion.Task;
            }
            public Task<IReadOnlyList<TagGatewayWriteResult>> WriteAsync(IReadOnlyCollection<TagGatewayWriteItem> items, CancellationToken cancellationToken = default)
            {
                return Task.FromResult((IReadOnlyList<TagGatewayWriteResult>)new TagGatewayWriteResult[0]);
            }
            public Task<TagGatewayValue> ReadAddressAsync(TagGatewayRawReadItem item, CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }
            public void CompleteReads()
            {
                _readCompletion.TrySetResult(new TagGatewayValue[0]);
            }
#pragma warning disable CS0067
            private void KeepCompilerHappy()
            {
                ValuesChanged?.Invoke(this, null);
                DeviceStateChanged?.Invoke(this, null);
            }
#pragma warning restore CS0067
        }
    }
}
