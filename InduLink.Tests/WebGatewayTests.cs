using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Runtime;
using InduLink.Web.Gateway;
using InduLink.Web.Http;
using InduLink.Web.WebSockets;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace InduLink.Tests
{
    [TestFixture]
    public sealed class WebGatewayTests
    {
        [Test]
        public async Task WebApi_RequiresApiKey_AndReadsConfiguredTag()
        {
            var port = ReserveTcpPort();
            var fake = new FakeTagGateway();
            var options = CreateOptions(port);
            using (var gateway = new InduLinkWebGateway(fake, options))
            using (var http = new HttpClient(new HttpClientHandler { UseProxy = false }))
            {
                await gateway.StartAsync(CancellationToken.None);
                try
                {
                    var unauthorized = await http.GetAsync(options.ListenPrefix + "api/v1/devices");
                    Assert.That(unauthorized.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

                    using (var request = new HttpRequestMessage(HttpMethod.Post, options.ListenPrefix + "api/v1/read"))
                    {
                        request.Headers.TryAddWithoutValidation("X-Industrial-Api-Key", options.ApiKey);
                        request.Content = new StringContent(
                            "{\"correlationId\":\"test-1\",\"items\":[{\"device\":\"plc-1\",\"tag\":\"temperature\"}]}",
                            Encoding.UTF8,
                            "application/json");
                        var response = await http.SendAsync(request);
                        var body = JObject.Parse(await response.Content.ReadAsStringAsync());
                        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                        Assert.That((string)body["correlationId"], Is.EqualTo("test-1"));
                        Assert.That((double)body["items"][0]["value"], Is.EqualTo(42.5d));
                        Assert.That((string)body["items"][0]["quality"], Is.EqualTo("good"));
                    }

                    using (var write = new HttpRequestMessage(HttpMethod.Post, options.ListenPrefix + "api/v1/write"))
                    {
                        write.Headers.TryAddWithoutValidation("X-Industrial-Api-Key", options.ApiKey);
                        write.Content = new StringContent(
                            "{\"items\":[{\"device\":\"plc-1\",\"tag\":\"temperature\",\"value\":99}]}",
                            Encoding.UTF8,
                            "application/json");
                        Assert.That((await http.SendAsync(write)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                    }

                    using (var rawRead = new HttpRequestMessage(HttpMethod.Post, options.ListenPrefix + "api/v1/read-address"))
                    {
                        rawRead.Headers.TryAddWithoutValidation("X-Industrial-Api-Key", options.ApiKey);
                        rawRead.Content = new StringContent(
                            "{\"items\":[{\"device\":\"plc-1\",\"address\":\"DB1.DBD0\",\"dataType\":\"double\",\"length\":1}]}",
                            Encoding.UTF8,
                            "application/json");
                        Assert.That((await http.SendAsync(rawRead)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                    }
                }
                finally { await gateway.StopAsync(CancellationToken.None); }
            }
        }

        [Test]
        public async Task WebApi_RequestTimeoutReturnsJsonError()
        {
            var port = ReserveTcpPort();
            var fake = new FakeTagGateway
            {
                ReadHandler = async token =>
                {
                    await Task.Delay(Timeout.Infinite, token);
                    return Array.Empty<TagGatewayValue>();
                }
            };
            var options = CreateOptions(port);
            options.RequestTimeout = TimeSpan.FromMilliseconds(100);

            using (var gateway = new InduLinkWebGateway(fake, options))
            using (var http = new HttpClient(new HttpClientHandler { UseProxy = false }))
            {
                await gateway.StartAsync(CancellationToken.None);
                try
                {
                    using (var request = new HttpRequestMessage(HttpMethod.Post, options.ListenPrefix + "api/v1/read"))
                    {
                        request.Headers.TryAddWithoutValidation("X-Industrial-Api-Key", options.ApiKey);
                        request.Content = new StringContent(
                            "{\"items\":[{\"device\":\"plc-1\",\"tag\":\"temperature\"}]}",
                            Encoding.UTF8,
                            "application/json");
                        using (var response = await WithTimeout(http.SendAsync(request), TimeSpan.FromSeconds(5)))
                        {
                            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.RequestTimeout));
                            var body = JObject.Parse(await response.Content.ReadAsStringAsync());
                            Assert.That((string)body["error"]["code"], Is.EqualTo("request_timeout"));
                        }
                    }
                }
                finally { await gateway.StopAsync(CancellationToken.None); }
            }
        }

        [Test]
        public async Task WebApi_WriteTimeoutStillReturnsEachOutcome()
        {
            var options = CreateOptions(ReserveTcpPort());
            options.RequestTimeout = TimeSpan.FromMilliseconds(100);
            var fake = new FakeTagGateway
            {
                WriteHandler = async token =>
                {
                    // 模拟第一项已写入、第二项等待设备响应时超时。
                    try { await Task.Delay(Timeout.Infinite, token); }
                    catch (OperationCanceledException) when (token.IsCancellationRequested) { }
                    return new[]
                    {
                        TagGatewayWriteResult.Success("plc-1", "A"),
                        TagGatewayWriteResult.Uncertain("plc-1", "B"),
                        TagGatewayWriteResult.NotAttempted("plc-1", "C"),
                    };
                },
            };
            fake.Options.EnableRemoteWrites = true;
            using var gateway = new InduLinkWebGateway(fake, options);
            using var http = new HttpClient(new HttpClientHandler { UseProxy = false });
            await gateway.StartAsync(CancellationToken.None);
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, options.ListenPrefix + "api/v1/write");
                request.Headers.TryAddWithoutValidation("X-Industrial-Api-Key", options.ApiKey);
                request.Content = new StringContent(
                    "{\"correlationId\":\"partial-write\",\"items\":[{\"device\":\"plc-1\",\"tag\":\"A\",\"value\":1},{\"device\":\"plc-1\",\"tag\":\"B\",\"value\":2},{\"device\":\"plc-1\",\"tag\":\"C\",\"value\":3}]}",
                    Encoding.UTF8, "application/json");
                using var response = await WithTimeout(http.SendAsync(request), TimeSpan.FromSeconds(5));
                var body = JObject.Parse(await response.Content.ReadAsStringAsync());
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That((string)body["correlationId"], Is.EqualTo("partial-write"));
                Assert.That(body["items"].Select(item => item["status"].ToObject<TagGatewayWriteStatus>()), Is.EqualTo(new[]
                {
                    TagGatewayWriteStatus.Succeeded, TagGatewayWriteStatus.Uncertain, TagGatewayWriteStatus.NotAttempted,
                }));
                Assert.That((bool)body["items"][0]["succeeded"], Is.True);
                Assert.That((string)body["items"][1]["tagName"], Is.EqualTo("B"));
            }
            finally { await gateway.StopAsync(CancellationToken.None); }
        }

        private static InduLinkWebSocketClient CreateSocketClient(
            int port, InduLinkWebGatewayOptions options)
        {
            return new InduLinkWebSocketClient(new InduLinkWebSocketClientOptions
            {
                Uri = new Uri($"ws://127.0.0.1:{port}/ws/v1/tags"),
                ApiKey = options.ApiKey,
                AutoReconnect = false
            });
        }

        [Test]
        public async Task DeliverSnapshotBeforeChangesArrivingDuringRead()
        {
            const double INITIAL = 42.5;
            const double LATEST = 55;
            var port = ReserveTcpPort();
            var options = CreateOptions(port);
            var fake = new FakeTagGateway();
            var tag = new TagGatewayReadItem("plc-1", "temperature");
            var snapshot = await fake.ReadAsync(new[] { tag });
            fake.ReadHandler = _ =>
            {
                // 快照读取完成前已经有两个变化，只允许在首帧后推送最新值。
                fake.PublishValue(48);
                fake.PublishValue(LATEST);
                return Task.FromResult(snapshot);
            };

            using var gateway = new InduLinkWebGateway(fake, options);
            using var client = CreateSocketClient(port, options);
            var messages = System.Threading.Channels.Channel.CreateUnbounded<JObject>();
            client.MessageReceived += (_, args) =>
                messages.Writer.TryWrite(JObject.Parse(args.Text));
            await gateway.StartAsync(default);
            await client.ConnectAsync(default);
            var item = new JObject { ["device"] = tag.DeviceName, ["tag"] = tag.TagName };
            var command = new JObject { ["type"] = "subscribe", ["items"] = new JArray(item) };
            await client.SendTextAsync(command.ToString(), default);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var first = await messages.Reader.ReadAsync(timeout.Token);
            var second = await messages.Reader.ReadAsync(timeout.Token);
            Assert.That((string)first["type"], Is.EqualTo("snapshot"));
            Assert.That((double)first["items"][0]["value"], Is.EqualTo(INITIAL));
            Assert.That((string)second["type"], Is.EqualTo("change"));
            Assert.That((double)second["items"][0]["value"], Is.EqualTo(LATEST));
        }

        [Test]
        public async Task StopWithIdleUpgradedConnectionAndRestart()
        {
            var port = ReserveTcpPort();
            var options = CreateOptions(port);
            using var gateway = new InduLinkWebGateway(new FakeTagGateway(), options);
            using var client = CreateSocketClient(port, options);
            var ready = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            client.MessageReceived += (_, _) => ready.TrySetResult(true);
            var deadline = TimeSpan.FromSeconds(5);
            await gateway.StartAsync(default);
            await client.ConnectAsync(default);
            // 等首条响应，确保升级请求已结束，随后由服务端单独发起停止。
            await client.SendTextAsync("{\"type\":\"ping\"}", default);
            await ready.Task.WaitAsync(deadline);
            await gateway.StopAsync(default).WaitAsync(deadline);
            Assert.That(gateway.WebSocketSessions, Is.Empty);
            await gateway.StartAsync(default);
            Assert.That(gateway.IsRunning, Is.True);
            await gateway.StopAsync(default).WaitAsync(deadline);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task RejectFailedSubscriptionWithoutLeavingPushActive(bool fail_read)
        {
            var port = ReserveTcpPort();
            var fake = new FakeTagGateway();
            var options = CreateOptions(port);
            if (fail_read)
                fake.ReadHandler = _ => throw new InvalidOperationException("snapshot failed");
            using var gateway = new InduLinkWebGateway(fake, options);
            using var client = CreateSocketClient(port, options);
            var rejected = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var changed = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            client.MessageReceived += (_, args) =>
            {
                var type = (string)JObject.Parse(args.Text)["type"];
                if (type == "error") rejected.TrySetResult(true);
                if (type == "change") changed.TrySetResult(true);
            };
            await gateway.StartAsync(default);
            await client.ConnectAsync(default);
            var items = new JArray(new JObject { ["device"] = "plc-1", ["tag"] = "temperature" });
            if (!fail_read)
                items.Add(new JObject { ["device"] = "plc-1", ["tag"] = "missing" });
            var command = new JObject { ["type"] = "subscribe", ["items"] = items };
            await client.SendTextAsync(command.ToString(), default);
            await rejected.Task.WaitAsync(TimeSpan.FromSeconds(5));
            // 失败的订阅不应继续接收前面校验成功的点位。
            fake.PublishValue(55);
            await Task.Delay(300);
            Assert.That(changed.Task.IsCompleted, Is.False);
        }

        [Test]
        public async Task WebSocket_SubscribeSendsSnapshot_ThenOnlyChangedValues()
        {
            var port = ReserveTcpPort();
            var fake = new FakeTagGateway();
            var options = CreateOptions(port);
            options.HeartbeatInterval = TimeSpan.FromSeconds(30);
            using (var gateway = new InduLinkWebGateway(fake, options))
            using (var client = new InduLinkWebSocketClient(new InduLinkWebSocketClientOptions
            {
                Uri = new Uri("ws://127.0.0.1:" + port + "/ws/v1/tags"),
                ApiKey = options.ApiKey,
                AutoReconnect = false,
            }))
            {
                var snapshot = new TaskCompletionSource<JObject>(TaskCreationOptions.RunContinuationsAsynchronously);
                var change = new TaskCompletionSource<JObject>(TaskCreationOptions.RunContinuationsAsynchronously);
                client.MessageReceived += (sender, args) =>
                {
                    var message = JObject.Parse(args.Text);
                    if ((string)message["type"] == "snapshot") snapshot.TrySetResult(message);
                    if ((string)message["type"] == "change") change.TrySetResult(message);
                };

                await gateway.StartAsync(CancellationToken.None);
                try
                {
                    await client.ConnectAsync(CancellationToken.None);
                    await client.SendTextAsync(
                        "{\"type\":\"subscribe\",\"correlationId\":\"sub-1\",\"items\":[{\"device\":\"plc-1\",\"tag\":\"temperature\"}]}",
                        CancellationToken.None);

                    var first = await WithTimeout(snapshot.Task, TimeSpan.FromSeconds(5));
                    Assert.That((double)first["items"][0]["value"], Is.EqualTo(42.5d));

                    fake.PublishValue(42.5d);
                    await Task.Delay(200);
                    Assert.That(change.Task.IsCompleted, Is.False, "An unchanged value must not be pushed.");

                    fake.PublishValue(43.0d);
                    var changed = await WithTimeout(change.Task, TimeSpan.FromSeconds(5));
                    Assert.That((double)changed["items"][0]["value"], Is.EqualTo(43.0d));
                }
                finally
                {
                    await client.CloseAsync(CancellationToken.None);
                    await gateway.StopAsync(CancellationToken.None);
                }
            }
        }

        [Test]
        public void HttpApiClient_RejectsResponseAboveConfiguredLimit()
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(new byte[32]),
            };
            using (var http = new HttpClient(new StubHttpHandler(response)))
            using (var client = new HttpApiClient(http, new HttpApiClientOptions { MaxResponseContentBytes = 8 }))
            {
                Assert.ThrowsAsync<HttpResponseTooLargeException>(() => client.SendAsync(
                    new HttpApiRequest(HttpMethod.Get, new Uri("http://127.0.0.1/test")),
                    CancellationToken.None));
            }
        }

        [Test]
        public void Gateway_RejectsInsecureNonLoopbackListener()
        {
            var options = new InduLinkWebGatewayOptions
            {
                ListenPrefix = "http://192.0.2.10:8088/",
                ApiKey = "test-key",
            };
            options.AllowedOrigins.Add("https://example.test");
            Assert.Throws<ArgumentException>(() => new InduLinkWebGateway(new FakeTagGateway(), options));
        }

        [Test]
        public void Gateway_RequiresApiKeyEvenOnLoopback()
        {
            var options = new InduLinkWebGatewayOptions
            {
                ListenPrefix = "http://127.0.0.1:8088/",
                RequireApiKey = false,
            };
            options.AllowedOrigins.Add("https://trusted.example");

            Assert.Throws<ArgumentException>(() => new InduLinkWebGateway(new FakeTagGateway(), options));
        }

        [Test]
        public async Task StandaloneWebSocketServer_ReceivesAndBroadcastsMessages()
        {
            var port = ReserveTcpPort();
            var serverOptions = new InduLinkWebSocketServerOptions
            {
                ListenPrefix = "http://127.0.0.1:" + port + "/",
                WebSocketPath = "/ws/",
                ApiKey = "server-test-key",
                ShutdownTimeout = TimeSpan.FromSeconds(2),
            };
            using (var server = new InduLinkWebSocketServer(serverOptions))
            using (var client = new InduLinkWebSocketClient(new InduLinkWebSocketClientOptions
            {
                Uri = new Uri("ws://127.0.0.1:" + port + "/ws/"),
                ApiKey = serverOptions.ApiKey,
                AutoReconnect = false,
            }))
            {
                var receivedByServer = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                var receivedByClient = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
                server.MessageReceived += (sender, args) => receivedByServer.TrySetResult(args.Text);
                client.MessageReceived += (sender, args) =>
                {
                    if (args.MessageType == System.Net.WebSockets.WebSocketMessageType.Binary)
                        receivedByClient.TrySetResult(args.Payload);
                };

                await server.StartAsync(CancellationToken.None);
                try
                {
                    await client.ConnectAsync(CancellationToken.None);
                    await client.SendTextAsync("hello-server", CancellationToken.None);
                    Assert.That(await WithTimeout(receivedByServer.Task, TimeSpan.FromSeconds(5)), Is.EqualTo("hello-server"));

                    await server.BroadcastBinaryAsync(new byte[] { 1, 2, 3 }, CancellationToken.None);
                    CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, await WithTimeout(receivedByClient.Task, TimeSpan.FromSeconds(5)));
                }
                finally
                {
                    await client.CloseAsync(CancellationToken.None);
                    await server.StopAsync(CancellationToken.None);
                }
            }
        }

        [Test]
        public async Task StandaloneWebSocketServer_OriginOnlyModeRejectsMissingOrigin()
        {
            var port = ReserveTcpPort();
            var serverOptions = new InduLinkWebSocketServerOptions
            {
                ListenPrefix = "http://127.0.0.1:" + port + "/",
                WebSocketPath = "/ws/",
                RequireApiKey = false,
                ShutdownTimeout = TimeSpan.FromSeconds(2),
            };
            serverOptions.AllowedOrigins.Add("https://trusted.example");

            using (var server = new InduLinkWebSocketServer(serverOptions))
            using (var missingOriginClient = new InduLinkWebSocketClient(new InduLinkWebSocketClientOptions
            {
                Uri = new Uri("ws://127.0.0.1:" + port + "/ws/"),
                AutoReconnect = false,
            }))
            using (var allowedOriginClient = new InduLinkWebSocketClient(new InduLinkWebSocketClientOptions
            {
                Uri = new Uri("ws://127.0.0.1:" + port + "/ws/"),
                Origin = "https://trusted.example",
                AutoReconnect = false,
            }))
            {
                await server.StartAsync(CancellationToken.None);
                try
                {
                    Assert.ThrowsAsync<System.Net.WebSockets.WebSocketException>(
                        () => missingOriginClient.ConnectAsync(CancellationToken.None));

                    await allowedOriginClient.ConnectAsync(CancellationToken.None);
                    Assert.That(allowedOriginClient.IsConnected, Is.True);
                }
                finally
                {
                    await allowedOriginClient.CloseAsync(CancellationToken.None);
                    await server.StopAsync(CancellationToken.None);
                }
            }
        }

        private static InduLinkWebGatewayOptions CreateOptions(int port)
        {
            return new InduLinkWebGatewayOptions
            {
                ListenPrefix = "http://127.0.0.1:" + port + "/",
                ApiKey = "unit-test-api-key",
                ShutdownTimeout = TimeSpan.FromSeconds(2),
            };
        }

        private static int ReserveTcpPort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try { return ((IPEndPoint)listener.LocalEndpoint).Port; }
            finally { listener.Stop(); }
        }

        private static async Task<T> WithTimeout<T>(Task<T> task, TimeSpan timeout)
        {
            if (await Task.WhenAny(task, Task.Delay(timeout)) != task)
                throw new TimeoutException("The expected asynchronous result was not received.");
            return await task;
        }

        private sealed class StubHttpHandler : HttpMessageHandler
        {
            private readonly HttpResponseMessage _response;
            internal StubHttpHandler(HttpResponseMessage response) { _response = response; }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Task.FromResult(_response);
            }
        }

        private sealed class FakeTagGateway : IInduLinkTagGateway
        {
            private double _value = 42.5d;

            internal Func<CancellationToken, Task<IReadOnlyList<TagGatewayValue>>> ReadHandler { get; set; }
            internal Func<CancellationToken, Task<IReadOnlyList<TagGatewayWriteResult>>> WriteHandler { get; set; }

            internal FakeTagGateway()
            {
                Options = new InduLinkTagGatewayOptions();
                Devices = new[]
                {
                    new TagGatewayDevice("plc-1", ConnectionStatus.Connected, DateTimeOffset.UtcNow, 0, null),
                };
            }

            public InduLinkTagGatewayOptions Options { get; private set; }
            public IReadOnlyList<TagGatewayDevice> Devices { get; private set; }
            public event EventHandler<TagGatewayValuesChangedEventArgs> ValuesChanged;
            public event EventHandler<TagGatewayDeviceStateChangedEventArgs> DeviceStateChanged
            {
                add { }
                remove { }
            }

            public IReadOnlyList<TagGatewayTag> GetTags(string deviceName)
            {
                if (!string.Equals(deviceName, "plc-1", StringComparison.OrdinalIgnoreCase))
                    throw new KeyNotFoundException("Device was not found: " + deviceName);
                return new[] { new TagGatewayTag("temperature", DataType.Double, 1, false, null) };
            }

            public Task<IReadOnlyList<TagGatewayValue>> ReadAsync(IReadOnlyCollection<TagGatewayReadItem> items, CancellationToken cancellationToken = default(CancellationToken))
            {
                if (ReadHandler != null) return ReadHandler(cancellationToken);
                IReadOnlyList<TagGatewayValue> values = items.Select(item => CreateValue(_value)).ToList();
                return Task.FromResult(values);
            }

            public Task<IReadOnlyList<TagGatewayWriteResult>> WriteAsync(IReadOnlyCollection<TagGatewayWriteItem> items, CancellationToken cancellationToken = default(CancellationToken))
            {
                if (WriteHandler != null) return WriteHandler(cancellationToken);
                IReadOnlyList<TagGatewayWriteResult> results = items.Select(item => TagGatewayWriteResult.Failure(item.DeviceName, item.TagName, "Read-only test tag.")).ToList();
                return Task.FromResult(results);
            }

            public Task<TagGatewayValue> ReadAddressAsync(TagGatewayRawReadItem item, CancellationToken cancellationToken = default(CancellationToken))
            {
                return Task.FromResult(CreateValue(_value));
            }

            internal void PublishValue(double value)
            {
                _value = value;
                ValuesChanged?.Invoke(this, new TagGatewayValuesChangedEventArgs(new[] { CreateValue(value) }, DateTimeOffset.UtcNow));
            }

            private static TagGatewayValue CreateValue(double value)
            {
                return new TagGatewayValue("plc-1", "temperature", DataType.Double, value, QualityStatus.Good, DateTimeOffset.UtcNow, null, null);
            }
        }
    }
}
