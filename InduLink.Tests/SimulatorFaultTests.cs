using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Exceptions;
using InduLink.Protocols.Modbus;
using InduLink.Protocols.OpcUa;
using InduLink.Runtime;
using InduLink.Simulation;
using NUnit.Framework;

namespace InduLink.Tests
{
    [TestFixture, NonParallelizable, Category("SimulatorIntegration")]
    public sealed class SimulatorFaultTests
    {
        private static ModbusTcpSimulator CreateSimulator()
        {
            return new ModbusTcpSimulator(new[]
            {
                new SimulationPoint("HR0", DataType.Int16, "7"),
                new SimulationPoint("HR1", DataType.Int16, "8")
            }, port: 0);
        }

        private static byte[] ReadFrame(byte transaction, byte length = 1)
        {
            return new byte[] { 0, transaction, 0, 0, 0, 6, 1, 3, 0, 0, 0, length };
        }

        private static async Task<byte[]> ReadReplyAsync(NetworkStream stream, int size, CancellationToken token)
        {
            var bytes = new byte[size];
            await stream.ReadExactlyAsync(bytes, token);
            return bytes;
        }

        [Test]
        public async Task LostWriteReplyChangesMemoryAndReportsUncertainOnlyOnce()
        {
            await using var simulator = CreateSimulator();
            await simulator.StartAsync();
            using var client = ModbusTcpClient.Create("127.0.0.1", port: simulator.Port,
                deviceProfile: ModbusDeviceProfiles.Generic);
            await client.ConnectAsync();
            simulator.Faults.DropNextWriteReply();
            Assert.AreEqual(7, await client.ReadInt16Async("HR0"));
            var write = new WriteRequest(client.DeviceId, "HR0", DataType.Int16, (short)42,
                timeout: TimeSpan.FromMilliseconds(400));
            Assert.ThrowsAsync<InduLinkWriteUncertainException>(async () =>
                await client.WriteAsync(write, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(3)));
            Assert.AreEqual(42, simulator.ReadValues()[0].Value);
            Assert.AreEqual(1, simulator.Faults.Count);
            Assert.IsFalse(simulator.Faults.IsWriteReplyPending);

            await client.DisconnectAsync();
            await client.ConnectAsync();
            Assert.AreEqual(42, await client.ReadInt16Async("HR0"));
            await client.WriteAsync(new WriteRequest(client.DeviceId, "HR0", DataType.Int16, (short)43), default);
            Assert.AreEqual(43, await client.ReadInt16Async("HR0"));
        }

        [Test]
        public async Task OneShotTimeoutSkipsOnlyOneReadAndKeepsStreamInSync()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            await using var simulator = CreateSimulator();
            await simulator.StartAsync();
            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, simulator.Port, timeout.Token);
            var stream = client.GetStream();
            simulator.Faults.SetNextReadFault(ModbusReadFault.Timeout);
            simulator.SetValue("HR0", "20");
            Assert.AreEqual(20, simulator.ReadValues()[0].Value);
            // 先发送写帧，再拆分第一条读帧，第二条读帧的事务号应原样返回。
            var write = new byte[] { 0, 1, 0, 0, 0, 6, 1, 6, 0, 0, 0, 42 };
            await stream.WriteAsync(write, timeout.Token);
            Assert.AreEqual(write, await ReadReplyAsync(stream, write.Length, timeout.Token));
            var first = ReadFrame(2);
            await stream.WriteAsync(first.AsMemory(0, 4), timeout.Token);
            await stream.WriteAsync(first.AsMemory(4), timeout.Token);
            await stream.WriteAsync(ReadFrame(3), timeout.Token);
            var reply = await ReadReplyAsync(stream, 11, timeout.Token);
            Assert.AreEqual(new byte[] { 0, 3, 0, 0, 0, 5, 1, 3, 2, 0, 42 }, reply);
            Assert.AreEqual(1, simulator.Faults.Count);
        }

        [Test]
        public async Task ShortAndCorruptRepliesDoNotChangeStorageOrFollowingRequests()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            await using var simulator = CreateSimulator();
            await simulator.StartAsync();
            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, simulator.Port, timeout.Token);
            var stream = client.GetStream();
            simulator.Faults.SetNextReadFault(ModbusReadFault.ShortResponse);
            await stream.WriteAsync(ReadFrame(1), timeout.Token);
            Assert.AreEqual(new byte[] { 0, 1, 0, 0, 0, 4, 1, 3, 1, 0 }, await ReadReplyAsync(stream, 10, timeout.Token));
            simulator.Faults.SetNextReadFault(ModbusReadFault.CorruptValue);
            await stream.WriteAsync(ReadFrame(2), timeout.Token);
            Assert.AreEqual(new byte[] { 0, 2, 0, 0, 0, 5, 1, 3, 2, 1, 7 }, await ReadReplyAsync(stream, 11, timeout.Token));
            await stream.WriteAsync(ReadFrame(3), timeout.Token);
            Assert.AreEqual(new byte[] { 0, 3, 0, 0, 0, 5, 1, 3, 2, 0, 7 }, await ReadReplyAsync(stream, 11, timeout.Token));
        }

        [Test]
        public async Task BadAddressFailsOnlyOverlappingBlockAndDeviceErrorPreventsWrite()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            await using var simulator = CreateSimulator();
            await simulator.StartAsync();
            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, simulator.Port, timeout.Token);
            var stream = client.GetStream();
            simulator.Faults.Configure(badReadAddress: "HR1");
            await stream.WriteAsync(ReadFrame(1, 2), timeout.Token);
            Assert.AreEqual(new byte[] { 0, 1, 0, 0, 0, 3, 1, 0x83, 2 }, await ReadReplyAsync(stream, 9, timeout.Token));
            await stream.WriteAsync(ReadFrame(2), timeout.Token);
            Assert.AreEqual(7, (await ReadReplyAsync(stream, 11, timeout.Token))[10]);

            simulator.Faults.Configure(errorPercent: 100);
            Assert.Throws<ArgumentOutOfRangeException>(() => simulator.Faults.Configure(timeoutPercent: 70, errorPercent: 31));
            await stream.WriteAsync(new byte[] { 0, 3, 0, 0, 0, 6, 1, 6, 0, 0, 0, 99 }, timeout.Token);
            Assert.AreEqual(new byte[] { 0, 3, 0, 0, 0, 3, 1, 0x86, 4 }, await ReadReplyAsync(stream, 9, timeout.Token));
            Assert.AreEqual(7, simulator.ReadValues()[0].Value);
        }

        [Test]
        public async Task DelayDisconnectAndRestartPreservePortButOnlyRestartResetsPoints()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await using var simulator = CreateSimulator();
            await simulator.StartAsync();
            int port = simulator.Port;
            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, port, timeout.Token);
            simulator.Faults.Configure(delayMs: 100, jitterMs: 20);
            var timer = Stopwatch.StartNew();
            await client.GetStream().WriteAsync(ReadFrame(1), timeout.Token);
            await ReadReplyAsync(client.GetStream(), 11, timeout.Token);
            Assert.GreaterOrEqual(timer.ElapsedMilliseconds, 85);
            simulator.Faults.Clear();
            simulator.SetValue("HR0", "22");
            await simulator.SimulateDisconnectAsync();
            Assert.IsTrue(simulator.IsOffline);
            Assert.AreEqual(0, await client.GetStream().ReadAsync(new byte[1], timeout.Token));

            using var occupied = new TcpListener(IPAddress.Loopback, port);
            occupied.Start();
            Assert.ThrowsAsync<SocketException>(() => simulator.RestoreConnectionAsync());
            Assert.IsTrue(simulator.IsOffline);
            occupied.Stop();
            await simulator.RestoreConnectionAsync();
            Assert.IsFalse(simulator.IsOffline);
            Assert.AreEqual(22, simulator.ReadValues()[0].Value);
            await simulator.RestartAsync();
            Assert.AreEqual(port, simulator.Port);
            using var sdk = ModbusTcpClient.Create("127.0.0.1", port: port, deviceProfile: ModbusDeviceProfiles.Generic);
            await sdk.ConnectAsync();
            Assert.AreEqual(7, await sdk.ReadInt16Async("HR0"));
        }

        [Test]
        public async Task OpcUaOfflineRetainsValuesAndRestartRestoresInitialValues()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            var directory = Directory.CreateTempSubdirectory("simulator-test-");
            try
            {
                await using var simulator = new OpcUaSimulator(
                    new[] { new SimulationPoint("Speed", DataType.Int16, "9") },
                    $"opc.tcp://localhost:{port}/Simulator", certificateStoreDirectory: directory.FullName);
                await simulator.StartAsync();
                simulator.SetValue("Speed", "23");
                await simulator.SimulateDisconnectAsync();
                Assert.IsTrue(simulator.IsOffline);
                await simulator.RestoreConnectionAsync();
                using var client = new OpcUaClient(new OpcUaClientOptions
                {
                    DeviceId = "sim",
                    EndpointUrl = simulator.Endpoint,
                    UseSecurity = false
                });
                await client.ConnectAsync();
                Assert.AreEqual(23, await client.ReadInt16Async(simulator.GetNodeId("Speed")));
                await client.DisconnectAsync();
                await simulator.RestartAsync();
                await client.ConnectAsync();
                Assert.AreEqual(9, await client.ReadInt16Async(simulator.GetNodeId("Speed")));
                await client.DisconnectAsync();
            }
            finally { directory.Delete(true); }
        }

        [Test]
        public async Task ReadDisconnectAffectsOnlyRequestingSocket()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            await using var simulator = CreateSimulator();
            await simulator.StartAsync();
            using var first = new TcpClient();
            using var second = new TcpClient();
            await first.ConnectAsync(IPAddress.Loopback, simulator.Port, timeout.Token);
            await second.ConnectAsync(IPAddress.Loopback, simulator.Port, timeout.Token);
            simulator.Faults.SetNextReadFault(ModbusReadFault.Disconnect);
            await first.GetStream().WriteAsync(ReadFrame(1), timeout.Token);
            Assert.AreEqual(0, await first.GetStream().ReadAsync(new byte[1], timeout.Token));
            await second.GetStream().WriteAsync(ReadFrame(2), timeout.Token);
            Assert.AreEqual(7, (await ReadReplyAsync(second.GetStream(), 11, timeout.Token))[10]);
        }

        [Test]
        public async Task SustainedTimeoutAndLongDelayAreIsolatedAndCanBeStopped()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await using var first = CreateSimulator();
            await using var second = CreateSimulator();
            await Task.WhenAll(first.StartAsync(), second.StartAsync());
            first.Faults.Configure(timeoutPercent: 100);
            using var stalled = new TcpClient();
            await stalled.ConnectAsync(IPAddress.Loopback, first.Port, timeout.Token);
            var stream = stalled.GetStream();
            await stream.WriteAsync(ReadFrame(1), timeout.Token);
            await stream.WriteAsync(ReadFrame(2), timeout.Token);
            using var healthy = ModbusTcpClient.Create("127.0.0.1", port: second.Port,
                deviceProfile: ModbusDeviceProfiles.Generic);
            await healthy.ConnectAsync();
            Assert.AreEqual(7, await healthy.ReadInt16Async("HR0"));
            while (first.Faults.Count < 2) await Task.Delay(10, timeout.Token);
            Assert.AreEqual(0, stalled.Available);
            first.Faults.Configure(delayMs: 60000);
            first.Faults.SetNextReadFault(ModbusReadFault.Timeout);
            await stream.WriteAsync(ReadFrame(3), timeout.Token);
            while (first.Faults.PendingRead != ModbusReadFault.None) await Task.Delay(10, timeout.Token);
            await Task.WhenAll(first.SimulateDisconnectAsync(), second.SimulateDisconnectAsync())
                .WaitAsync(TimeSpan.FromSeconds(2));
            await Task.WhenAll(first.RestoreConnectionAsync(), second.RestoreConnectionAsync());
            await first.StopAsync();
            Assert.AreEqual(0, first.Faults.Count);
        }
    }
}
