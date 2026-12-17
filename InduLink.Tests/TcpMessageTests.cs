using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using InduLink.Exceptions;
using InduLink.Protocols.Socket;
using InduLink.Transport;
using NUnit.Framework;

namespace InduLink.Tests;

[TestFixture]
public class TcpMessageTests
{
    private static readonly TimeSpan LIMIT = TimeSpan.FromSeconds(5);
    private const string HOST = "127.0.0.1";

    private static async Task<T> NextAsync<T>(Channel<T> channel)
    {
        return await channel.Reader.ReadAsync().AsTask().WaitAsync(LIMIT);
    }

    private static async Task<TcpMessageServer> StartServerAsync(TcpMessageOptions options = null)
    {
        var server = new TcpMessageServer(IPAddress.Loopback, 0, options);
        await server.StartAsync().WaitAsync(LIMIT);
        return server;
    }

    [Test]
    public async Task TwoClientsHaveIndependentFramesAndTargetedReplies()
    {
        await using var server = await StartServerAsync();
        var messages = Channel.CreateUnbounded<TcpMessageEventArgs>();
        server.MessageReceived += (_, message) => messages.Writer.TryWrite(message);
        int port = server.LocalEndPoint.Port;
        using var left = new TcpClient();
        using var right = new TcpClient();
        await left.ConnectAsync(HOST, port);
        await right.ConnectAsync(HOST, port);

        await left.GetStream().WriteAsync("L"u8.ToArray());
        await right.GetStream().WriteAsync("RIGHT\r\nB\r\n"u8.ToArray());
        var first = await NextAsync(messages);
        var second = await NextAsync(messages);
        await left.GetStream().WriteAsync("EFT\r\n"u8.ToArray());
        var third = await NextAsync(messages);
        Assert.That(first.Text, Is.EqualTo("RIGHT"));
        Assert.That(second.Session, Is.SameAs(first.Session));
        Assert.That(second.Hex, Is.EqualTo("42"));
        Assert.That(third.Text, Is.EqualTo("LEFT"));
        Assert.That(third.Session.Id, Is.Not.EqualTo(first.Session.Id));
        Assert.That(server.ClientCount, Is.EqualTo(2));

        await server.SendAsync(first.Session.Id, "R"u8.ToArray());
        await server.BroadcastAsync("A"u8.ToArray());
        byte[] reply = new byte[6];
        await right.GetStream().ReadExactlyAsync(reply.AsMemory()).AsTask().WaitAsync(LIMIT);
        Assert.That(Encoding.UTF8.GetString(reply), Is.EqualTo("R\r\nA\r\n"));
        await left.GetStream().ReadExactlyAsync(reply.AsMemory(0, 3)).AsTask().WaitAsync(LIMIT);
        Assert.That(Encoding.UTF8.GetString(reply, 0, 3), Is.EqualTo("A\r\n"));
        Assert.That(first.Session.BytesSent, Is.EqualTo(6));
        Assert.That(first.Session.BytesReceived, Is.EqualTo(10));
        Assert.That(first.Session.LastReceivedUtc, Is.Not.Null);
        Assert.That(first.Session.LastSentUtc, Is.Not.Null);
    }

    [Test]
    public async Task IdlePastLegacyTimeoutStillReceivesAndCallbackFailureIsIsolated()
    {
        await using var server = await StartServerAsync();
        var sessions = Channel.CreateUnbounded<TcpMessageSession>();
        server.Connected += (_, session) => sessions.Writer.TryWrite(session);
        await using var client = new TcpMessageClient(HOST, server.LocalEndPoint.Port);
        var messages = Channel.CreateUnbounded<TcpMessageEventArgs>();
        var errors = Channel.CreateUnbounded<Exception>();
        client.Error += (_, error) => errors.Writer.TryWrite(error.Exception);
        client.MessageReceived += (_, _) => throw new InvalidOperationException("模拟回调故障");
        client.MessageReceived += (_, message) => messages.Writer.TryWrite(message);

        await Task.WhenAll(client.ConnectAsync(), client.ConnectAsync());
        var target = await NextAsync(sessions);
        await Task.Delay(5200);
        await target.SendTextAsync("条码001");
        Assert.That((await NextAsync(messages)).Text, Is.EqualTo("条码001"));
        Assert.That(await NextAsync(errors), Is.TypeOf<InvalidOperationException>());
        Assert.That(server.ClientCount, Is.EqualTo(1));
        Assert.That(client.IsConnected, Is.True);
        await Task.WhenAll(client.DisconnectAsync(), client.DisconnectAsync()).WaitAsync(LIMIT);
        Assert.That(client.IsRunning, Is.False);
    }

    [Test]
    public async Task ReconnectDropsPartialFrameAndOldSessionCannotSend()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var options = new TcpMessageOptions { AutoReconnect = true, ReconnectDelay = TimeSpan.FromMilliseconds(120) };
        await using var client = new TcpMessageClient(HOST, port, options);
        var messages = Channel.CreateUnbounded<TcpMessageEventArgs>();
        var errors = Channel.CreateUnbounded<Exception>();
        client.Error += (_, error) => errors.Writer.TryWrite(error.Exception);
        client.MessageReceived += (_, message) => messages.Writer.TryWrite(message);

        await client.ConnectAsync();
        var old_session = client.Session;
        using (var peer = await listener.AcceptTcpClientAsync().WaitAsync(LIMIT))
            await peer.GetStream().WriteAsync("partial"u8.ToArray());
        Assert.That(await NextAsync(errors), Is.TypeOf<InvalidDataException>());

        using var next = await listener.AcceptTcpClientAsync().WaitAsync(LIMIT);
        await next.GetStream().WriteAsync("new\r\n"u8.ToArray());
        var message = await NextAsync(messages);
        Assert.That(message.Text, Is.EqualTo("new"));
        Assert.That(message.Session.Id, Is.Not.EqualTo(old_session.Id));
        Assert.ThrowsAsync<IOException>(async () => await old_session.SendTextAsync("old"));
        Assert.That(next.Available, Is.Zero);
    }

    [Test]
    public async Task StopCancelsReconnectDelayAndDoesNotRestart()
    {
        await using var server = await StartServerAsync();
        var options = new TcpMessageOptions { AutoReconnect = true, ReconnectDelay = TimeSpan.FromSeconds(30) };
        await using var client = new TcpMessageClient(HOST, server.LocalEndPoint.Port, options);
        var disconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        client.Disconnected += (_, _) => disconnected.TrySetResult();
        await client.ConnectAsync();
        await server.StopAsync();
        await disconnected.Task.WaitAsync(LIMIT);
        Assert.That(client.IsReconnecting, Is.True);
        await client.DisconnectAsync().WaitAsync(LIMIT);
        Assert.That(client.IsReconnecting, Is.False);
        Assert.That(client.IsRunning, Is.False);
    }

    [Test]
    public async Task HeartbeatDoesNotMaskMissingInboundTraffic()
    {
        await using var server = await StartServerAsync();
        var frames = Channel.CreateUnbounded<TcpMessageEventArgs>();
        server.MessageReceived += (_, message) => frames.Writer.TryWrite(message);
        var options = new TcpMessageOptions
        {
            HeartbeatInterval = TimeSpan.FromMilliseconds(120),
            HeartbeatPayload = "PING"u8.ToArray(),
            IdleTimeout = TimeSpan.FromMilliseconds(800)
        };
        await using var client = new TcpMessageClient(HOST, server.LocalEndPoint.Port, options);
        var errors = Channel.CreateUnbounded<Exception>();
        client.Error += (_, error) => errors.Writer.TryWrite(error.Exception);
        await client.ConnectAsync();
        Assert.That((await NextAsync(frames)).Text, Is.EqualTo("PING"));
        Assert.That(await NextAsync(errors), Is.TypeOf<TimeoutException>());
        await client.DisconnectAsync().WaitAsync(LIMIT);
    }

    [TestCase("fixed")]
    [TestCase("length")]
    [TestCase("raw")]
    public async Task BinaryAndHexRoundTrip(string mode)
    {
        var options = new TcpMessageOptions
        {
            CreateFramer = mode switch
            {
                "fixed" => () => new FixedLengthMessageFramer(3),
                "length" => () => new LengthPrefixMessageFramer(2, 1024),
                _ => null
            }
        };
        await using var server = await StartServerAsync(options);
        var frames = Channel.CreateUnbounded<TcpMessageEventArgs>();
        server.MessageReceived += (_, message) => frames.Writer.TryWrite(message);
        await using var client = new TcpMessageClient(HOST, server.LocalEndPoint.Port, options);
        await client.ConnectAsync();
        await client.SendHexAsync("00 AB FF");
        var message = await NextAsync(frames);
        if (mode == "raw")
        {
            // 原始模式不承诺一次读取就是一次发送。
            string hex = message.Hex;
            while (hex.Length < 6)
                hex += (await NextAsync(frames)).Hex;
            Assert.That(hex, Is.EqualTo("00ABFF"));
        }
        else
        {
            Assert.That(message.Hex, Is.EqualTo("00ABFF"));
        }
        Assert.Throws<FormatException>(() => { _ = client.SendHexAsync("XYZ"); });
    }

    [Test]
    public async Task OversizedFrameClosesOnlyOffendingSession()
    {
        var options = new TcpMessageOptions { CreateFramer = () => new DelimiterMessageFramer(new byte[] { 10 }, 4) };
        await using var server = await StartServerAsync(options);
        var errors = Channel.CreateUnbounded<Exception>();
        var frames = Channel.CreateUnbounded<TcpMessageEventArgs>();
        server.Error += (_, error) => errors.Writer.TryWrite(error.Exception);
        server.MessageReceived += (_, message) => frames.Writer.TryWrite(message);
        using var bad = new TcpClient();
        await bad.ConnectAsync(HOST, server.LocalEndPoint.Port);
        await using var good = new TcpMessageClient(HOST, server.LocalEndPoint.Port, options);
        await good.ConnectAsync();
        await bad.GetStream().WriteAsync("12345"u8.ToArray());
        Assert.That(await NextAsync(errors), Is.TypeOf<InduLinkProtocolException>());
        await good.SendTextAsync("OK");
        Assert.That((await NextAsync(frames)).Text, Is.EqualTo("OK"));
    }

    [Test]
    public async Task ConcurrentWritesStayFramedAndStopAllowsRestart()
    {
        await using var server = await StartServerAsync();
        var frames = Channel.CreateUnbounded<TcpMessageEventArgs>();
        server.MessageReceived += (_, message) => frames.Writer.TryWrite(message);
        await using var client = new TcpMessageClient(HOST, server.LocalEndPoint.Port);
        await client.ConnectAsync();
        await Task.WhenAll(Enumerable.Range(0, 100).Select(i => client.SendTextAsync(i.ToString())));
        var received = new int[100];
        for (int i = 0; i < received.Length; i++)
            received[i] = int.Parse((await NextAsync(frames)).Text);
        Assert.That(received, Is.EquivalentTo(Enumerable.Range(0, 100)));
        await server.StopAsync().WaitAsync(LIMIT);
        Assert.That(server.ClientCount, Is.Zero);
        await server.StartAsync();
        Assert.That(server.LocalEndPoint.Port, Is.GreaterThan(0));
    }

    [Test]
    public async Task StopWaitsForCallbackAndRejectsOverlappingRestart()
    {
        await using var server = await StartServerAsync();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim(false);
        server.MessageReceived += (_, _) =>
        {
            entered.TrySetResult();
            release.Wait(LIMIT);
        };
        await using var client = new TcpMessageClient(HOST, server.LocalEndPoint.Port);
        await client.ConnectAsync();
        await client.SendTextAsync("A");
        await entered.Task.WaitAsync(LIMIT);
        var stopping = server.StopAsync();
        try
        {
            Assert.That(stopping.IsCompleted, Is.False);
            Assert.Throws<InvalidOperationException>(() => { _ = server.StartAsync(); });
        }
        finally
        {
            release.Set();
        }
        await stopping.WaitAsync(LIMIT);
        await server.StartAsync();
        Assert.That(server.ClientCount, Is.Zero);
    }

    [Test]
    public async Task SessionLimitRejectsExtraClientsWithoutDroppingExistingClient()
    {
        await using var server = await StartServerAsync(new TcpMessageOptions { MaxClients = 1 });
        var accepted = Channel.CreateUnbounded<TcpMessageSession>();
        var errors = Channel.CreateUnbounded<Exception>();
        server.Connected += (_, session) => accepted.Writer.TryWrite(session);
        server.Error += (_, error) => errors.Writer.TryWrite(error.Exception);
        await using var first = new TcpMessageClient(HOST, server.LocalEndPoint.Port);
        await first.ConnectAsync();
        var session = await NextAsync(accepted);
        using var extra = new TcpClient();
        await extra.ConnectAsync(HOST, server.LocalEndPoint.Port);
        Assert.That(await NextAsync(errors), Is.TypeOf<InvalidOperationException>());
        Assert.That(server.Sessions.Single().Id, Is.EqualTo(session.Id));
        await first.SendTextAsync("OK");
    }

    [Test]
    public async Task InvalidInputDoesNotSendOrCloseTheCurrentSession()
    {
        var options = new TcpMessageOptions
        {
            Encoding = Encoding.Unicode,
            CreateFramer = () => new FixedLengthMessageFramer(4)
        };
        await using var server = await StartServerAsync(options);
        var messages = Channel.CreateUnbounded<TcpMessageEventArgs>();
        server.MessageReceived += (_, message) => messages.Writer.TryWrite(message);
        await using var client = new TcpMessageClient(HOST, server.LocalEndPoint.Port, options);
        await client.ConnectAsync();
        Assert.Throws<InduLinkProtocolException>(() => { _ = client.SendTextAsync("ABC"); });
        Assert.Throws<OperationCanceledException>(() =>
        {
            _ = client.SendTextAsync("AB", new CancellationToken(true));
        });
        await client.SendTextAsync("中文");
        Assert.That((await NextAsync(messages)).Text, Is.EqualTo("中文"));
        Assert.That(client.Session.BytesSent, Is.EqualTo(4));
    }

    [Test]
    public async Task InitialConnectionFailureIsNotRetriedAndCancelledStartDoesNotRun()
    {
        using var occupied = new TcpListener(IPAddress.Loopback, 0);
        occupied.Start();
        int port = ((IPEndPoint)occupied.LocalEndpoint).Port;
        await using var server = new TcpMessageServer(IPAddress.Loopback, port);
        Assert.ThrowsAsync<SocketException>(async () => await server.StartAsync());
        occupied.Stop();
        await using var client = new TcpMessageClient(HOST, port, new TcpMessageOptions { AutoReconnect = true });
        Assert.ThrowsAsync<SocketException>(async () => await client.ConnectAsync());
        Assert.That(client.IsRunning, Is.False);
        Assert.Throws<OperationCanceledException>(() => { _ = server.StartAsync(new CancellationToken(true)); });
        await server.StartAsync();
        await client.ConnectAsync();
        await client.DisposeAsync();
        Assert.Throws<ObjectDisposedException>(() => { _ = client.ConnectAsync(); });
    }
}
