using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Diagnostics;
using InduLink.Protocols.Mqtt;
using InduLink.Protocols.Socket;
using InduLink.Runtime;
using InduLink.Runtime.Polling;
using InduLink.Web.WebSockets;
using NUnit.Framework;

namespace InduLink.Tests;

public sealed class DeviceExperienceTests
{
    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    [Test]
    public async Task WebSocketReceivesMultipleMessagesAndTargetedReply()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var token = timeout.Token;
        int port = FreePort();
        using var server = new InduLinkWebSocketServer(new InduLinkWebSocketServerOptions
        {
            ListenPrefix = $"http://127.0.0.1:{port}/",
            WebSocketPath = "/ws/",
            RequireApiKey = false,
            AllowedOrigins = { "http://127.0.0.1" }
        });
        using var client = new InduLinkWebSocketClient(new InduLinkWebSocketClientOptions
        {
            Uri = new Uri($"ws://127.0.0.1:{port}/ws/"),
            Origin = "http://127.0.0.1"
        });
        var requests = Channel.CreateBounded<WebSocketMessageEventArgs>(2);
        var replies = Channel.CreateBounded<string>(2);
        server.MessageReceived += (_, message) => requests.Writer.TryWrite(message);
        client.MessageReceived += (_, message) => replies.Writer.TryWrite(message.Text);
        await server.StartAsync(token);
        await client.ConnectAsync(token);
        foreach (string text in new[] { "扫码1", "扫码2" })
        {
            await client.SendTextAsync(text, token);
            var message = await requests.Reader.ReadAsync(token);
            Assert.AreEqual(text, message.Text);
            await server.SendTextAsync(message.SessionId, text, token);
            Assert.AreEqual(text, await replies.Reader.ReadAsync(token));
        }
        await server.BroadcastTextAsync("all", token);
        Assert.AreEqual("all", await replies.Reader.ReadAsync(token));
        await client.CloseAsync(token);
        await server.StopAsync(token);
    }

    [Test]
    public async Task MqttDeliversBurstAndRemovesFilter()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var token = timeout.Token;
        int port = FreePort();
        using var broker = new MqttBrokerService(new MqttBrokerOptions
        {
            BindAddress = "127.0.0.1", Port = port,
            Credentials = new Dictionary<string, string> { ["test"] = "loopback" }
        });
        await using var client = new MqttClient(new MqttClientOptions
        {
            Host = "127.0.0.1", Port = port, DeviceId = "events",
            Username = "test", Password = "loopback"
        });
        var messages = Channel.CreateBounded<string>(4);
        client.MessageReceived += (_, args) => messages.Writer.TryWrite(Encoding.UTF8.GetString(args.Payload));
        await broker.StartAsync(token);
        await client.ConnectAsync(token);
        await client.SubscribeTopicAsync("demo/#", token);
        Assert.AreEqual("demo/#", client.SubscribedTopics[0]);
        foreach (string text in new[] { "一", "二", "三" }) await client.PublishTextAsync("demo/barcode", text, token);
        foreach (string text in new[] { "一", "二", "三" }) Assert.AreEqual(text, await messages.Reader.ReadAsync(token));
        await client.UnsubscribeTopicAsync("demo/#", token);
        Assert.IsEmpty(client.SubscribedTopics);
    }

    [Test]
    public async Task PollingReturnsValueAndInvalidatesAfterStop()
    {
        await using var client = new TestDevice("poll");
        await client.ConnectAsync(default);
        await using var point = await client.MonitorFloatAsync("value", 100);
        var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        point.SampleReceived += (_, _) => signal.TrySetResult();
        await signal.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(12.5f, point.Value);
        await Task.WhenAll(point.StopAsync(), point.StopAsync());
        Assert.IsFalse(point.IsValid);
        Assert.IsTrue(client.IsConnected);
    }

    [Test]
    public async Task EdgeResetsAfterBadQualityAndReconnect()
    {
        await using var device = new NativeDevice("edge");
        await device.ConnectAsync(default);
        await using var point = await device.MonitorBoolAsync("run", 200);
        var edges = new List<string>();
        point.RisingEdge += (_, _) => edges.Add("up");
        point.FallingEdge += (_, _) => edges.Add("down");
        device.Emit(true);
        device.Emit(true);
        device.Emit(false);
        device.Emit(true, QualityStatus.Bad);
        Assert.IsNull(point.Value);
        device.Emit(true);
        device.Emit(false);
        await device.DisconnectAsync(default);
        await device.ConnectAsync(default);
        Assert.IsNull(point.Value);
        device.Emit(true);
        device.Emit(false);
        device.Emit(true);
        CollectionAssert.AreEqual(new[] { "down", "down", "down", "up" }, edges);
    }

    [Test]
    public async Task NativeMonitorUsesCorrectTypeAndRejectsLateNotifications()
    {
        await using var client = new NativeDevice("native");
        await client.ConnectAsync(default);
        var monitor = await client.MonitorInt32Async("counter", 120);
        Assert.AreEqual(DataType.Int32, client.Type);
        client.Emit(1);
        client.Emit(2);
        Assert.AreEqual(2, monitor.Value);
        await monitor.DisposeAsync();
        client.Emit(3);
        Assert.AreEqual(2, monitor.LastSample.Value);
        Assert.AreEqual(1, client.Removed);
        await using var temperature = await client.MonitorFloatAsync("temperature", 120);
        client.Emit(10.5f);
        Assert.AreEqual(10.5f, temperature.Value);
    }

    [Test]
    public async Task DiagnosticsCaptureDoesNotReadDevice()
    {
        await using var device = new TestDevice("status");
        await device.ConnectAsync(default);
        var before = device.GetDeviceStatus();
        var after = device.GetDeviceStatus();
        Assert.IsTrue(before.IsConnected);
        Assert.AreEqual("status", after.DeviceId);
        Assert.AreEqual(before.Counters.TotalOperations, after.Counters.TotalOperations);
        await device.DisconnectAsync(default);
        Assert.IsFalse(device.GetDeviceStatus().IsConnected);
        Assert.IsTrue(before.IsConnected);
    }

    [Test]
    public async Task TwoDevicesWithSameAddressRemainIndependent()
    {
        await using var first = new NativeDevice("left");
        await using var second = new NativeDevice("right");
        await Task.WhenAll(first.ConnectAsync(default), second.ConnectAsync(default));
        await using var left = await first.MonitorFloatAsync("same", 100);
        await using var right = await second.MonitorFloatAsync("same", 100);
        first.Emit(1f);
        second.Emit(2f);
        await left.StopAsync();
        first.Emit(3f);
        second.Emit(4f);
        Assert.IsNull(left.Value);
        Assert.AreEqual(4f, right.Value);
    }

    [Test]
    public async Task SerialSplitsFramesAndSerializesWrites()
    {
        var stream = new ScriptedStream();
        await using var serial = new SerialMessageClient(() => stream);
        var messages = Channel.CreateBounded<string>(3);
        serial.MessageReceived += (_, args) => messages.Writer.TryWrite(args.Text);
        await serial.OpenAsync();
        await serial.OpenAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        Assert.AreEqual("A", await messages.Reader.ReadAsync(timeout.Token));
        Assert.AreEqual("B", await messages.Reader.ReadAsync(timeout.Token));
        await serial.SendTextAsync("C");
        await serial.SendHexAsync("44");
        Assert.AreEqual("C\r\nD\r\n", Encoding.ASCII.GetString(stream.ToArray()));
        Assert.AreEqual(6, serial.BytesReceived);
        Assert.AreEqual(6, serial.BytesSent);
        await serial.CloseAsync();
        Assert.IsFalse(serial.IsOpen);
        Assert.ThrowsAsync<InvalidOperationException>(() => serial.SendTextAsync("stale"));
    }

    [Test]
    public async Task SerialRejectsConflictingFramingAndCanRetryFailedOpen()
    {
        await using var invalid = new SerialMessageClient(() => new ScriptedStream()) { IdleFrameMilliseconds = 100 };
        Assert.Throws<ArgumentException>(() => { _ = invalid.OpenAsync(); });
        int count = 0;
        await using var port = new SerialMessageClient(() => ++count == 1 ? throw new IOException() : new ScriptedStream());
        Assert.ThrowsAsync<IOException>(() => port.OpenAsync());
        await port.CloseAsync();
        await port.OpenAsync();
        Assert.IsTrue(port.IsOpen);
    }

    [Test]
    public async Task SerialReopenDropsPartialFrameAndCloseCancelsRetry()
    {
        int opened = 0;
        await using var serial = new SerialMessageClient(() =>
            ++opened == 1 ? new MemoryStream("unfinished"u8.ToArray()) : new ScriptedStream())
        {
            AutoReconnect = true,
            ReconnectDelay = TimeSpan.FromMilliseconds(100)
        };
        var first = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        serial.MessageReceived += (_, args) => first.TrySetResult(args.Text);
        await serial.OpenAsync();
        Assert.AreEqual("A", await first.Task.WaitAsync(TimeSpan.FromSeconds(3)));
        await serial.CloseAsync();
        Assert.AreEqual(2, opened);
    }

    [Test]
    public async Task SerialIdleModeCombinesChunks()
    {
        await using var serial = new SerialMessageClient(() => new ScriptedStream())
        {
            Framer = null,
            IdleFrameMilliseconds = 50
        };
        var first = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        serial.MessageReceived += (_, args) => first.TrySetResult(args.Text);
        await serial.OpenAsync();
        Assert.AreEqual("A\r\nB\r\n", await first.Task.WaitAsync(TimeSpan.FromSeconds(3)));
    }

    [Test]
    public async Task PollingOldTimestampIsNotUsable()
    {
        await using var device = new TestDevice("expired") { Age = TimeSpan.FromMinutes(1) };
        await device.ConnectAsync(default);
        await using var monitor = await device.MonitorFloatAsync("x", 100);
        var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        monitor.SampleReceived += (_, _) => signal.TrySetResult();
        await signal.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.IsTrue(monitor.IsExpired);
        Assert.IsNull(monitor.Value);
    }

    private sealed class ScriptedStream : MemoryStream
    {
        private int _index;
        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_index++ == 0) return Encoding.ASCII.GetBytes("A\r", buffer);
            if (_index == 2) return Encoding.ASCII.GetBytes("\nB\r\n", buffer);
            Thread.Sleep(10);
            throw new TimeoutException();
        }
    }

    private class TestDevice : InduLinkClientBase
    {
        private bool _online;
        public TimeSpan Age { get; init; }
        public TestDevice(string id) : base(id, ProtocolKind.SiemensS7, new PollingScheduler(), null) { }
        public override bool IsConnected => _online;
        protected override Task ConnectCoreAsync(CancellationToken token)
        {
            _online = true;
            return Task.CompletedTask;
        }
        protected override Task DisconnectCoreAsync(CancellationToken token)
        {
            _online = false;
            return Task.CompletedTask;
        }
        protected override Task<DataValue> ReadCoreAsync(ReadRequest request, CancellationToken token) =>
            Task.FromResult(new DataValue(request.Address, request.DataType, 12.5f, null,
                QualityStatus.Good, DateTimeOffset.UtcNow - Age, null));
        protected override Task WriteCoreAsync(WriteRequest request, CancellationToken token) =>
            throw new NotSupportedException();
    }

    private sealed class NativeDevice : TestDevice, INativeSubscriptionClient
    {
        private EventHandler<SubscriptionEvent> _callback;
        public NativeDevice(string id) : base(id) { }
        public DataType Type { get; private set; }
        public int Removed { get; private set; }
        public Task<string> SubscribeNativeAsync(SubscriptionRequest request, EventHandler<SubscriptionEvent> handler,
            CancellationToken token)
        {
            _callback = handler;
            foreach (var point in request.Items) Type = point.DataType;
            return Task.FromResult("native");
        }
        public Task<bool> TryUnsubscribeNativeAsync(string id, CancellationToken token)
        {
            Removed++;
            return Task.FromResult(true);
        }
        public void Emit(object value, QualityStatus quality = QualityStatus.Good)
        {
            var sample = new DataValue("value", Type, value, null, quality, DateTimeOffset.UtcNow, null);
            _callback(this, new SubscriptionEvent("native", new[] { sample }, sample.Timestamp));
        }
    }
}
