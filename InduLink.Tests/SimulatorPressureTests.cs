using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Protocols.Modbus;
using InduLink.Protocols.OpcUa;
using InduLink.Protocols.S7;
using InduLink.Runtime;
using InduLink.Simulation;
using NUnit.Framework;

namespace InduLink.Tests
{
    [TestFixture, NonParallelizable]
    public sealed class SimulatorPressureTests
    {
        private static int GetPort()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }

        private static int GetRounds(int normal)
        {
            string text = Environment.GetEnvironmentVariable("INDULINK_PRESSURE_ROUNDS");
            if (string.IsNullOrWhiteSpace(text)) return normal;
            int rounds = int.Parse(text);
            Assert.That(rounds, Is.InRange(1, 500));
            return rounds;
        }

        [Test, Category("SimulatorIntegration")]
        public async Task ModbusSingleFaultIsConsumedOnceAcrossClients()
        {
            await using var server = new ModbusTcpSimulator(new[] { new SimulationPoint("HR0", DataType.Int16, "7") }, port: 0);
            await server.StartAsync();
            await VerifyConcurrentReadsAsync("HR0", 263,
                () => ModbusTcpClient.Create("127.0.0.1", port: server.Port, deviceProfile: ModbusDeviceProfiles.Generic),
                () => server.Faults.SetNextReadFault(ModbusReadFault.CorruptValue));
        }

        [Test, Category("Snap7Integration")]
        public async Task Snap7SingleFaultIsConsumedOnceAcrossClients()
        {
            var executable = Environment.GetEnvironmentVariable("INDULINK_TEST_SNAP7_SERVER");
            if (string.IsNullOrEmpty(executable)) Assert.Ignore("请指定本机 Snap7Server。");
            int port = GetPort();
            await using var server = new Snap7Simulator(executable, port: port, points: new[] { "INT DB1.DBW2=7" });
            await server.StartAsync();
            await VerifyConcurrentReadsAsync("DB1.DBW2", 263,
                () => new SiemensS7Client(new SiemensS7ClientOptions
                {
                    DeviceId = "local",
                    Host = "127.0.0.1",
                    Port = port,
                    AutoReconnect = false
                }),
                () => server.Faults.SetNextReadFault(SimulationReadFault.CorruptValue));
        }

        [Test, Category("SimulatorIntegration")]
        public async Task OpcUaSingleFaultIsConsumedOnceAcrossClients()
        {
            var directory = Directory.CreateTempSubdirectory("indulink-concurrent-");
            try
            {
                await using var server = new OpcUaSimulator(new[] { new SimulationPoint("Value", DataType.Int16, "7") },
                    $"opc.tcp://localhost:{GetPort()}/Concurrent", certificateStoreDirectory: directory.FullName);
                await server.StartAsync();
                await VerifyConcurrentReadsAsync(server.GetNodeId("Value"), 6,
                    () => new OpcUaClient(new OpcUaClientOptions
                    {
                        DeviceId = "local",
                        EndpointUrl = server.Endpoint,
                        UseSecurity = false
                    }),
                    () => server.Faults.SetNextReadFault(SimulationReadFault.CorruptValue));
            }
            finally { directory.Delete(true); }
        }

        private static async Task VerifyConcurrentReadsAsync(string address, short changed,
            Func<IInduLinkClient> createClient, Action inject)
        {
            const int CLIENTS = 6;
            var clients = new IInduLinkClient[CLIENTS];
            try
            {
                using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
                for (int i = 0; i < CLIENTS; i++)
                {
                    clients[i] = createClient();
                    await clients[i].ConnectAsync(deadline.Token);
                }
                int rounds = GetRounds(20);
                for (int i = 0; i < rounds; i++)
                {
                    // 六个连接竞争一次故障，第二批不注入，验证没有污染内存或下一轮。
                    inject();
                    var first = await Task.WhenAll(clients.Select(client => client.ReadInt16Async(address, deadline.Token)));
                    Assert.AreEqual(1, first.Count(value => value == changed), $"故障轮次 {i + 1}");
                    Assert.AreEqual(CLIENTS - 1, first.Count(value => value == 7));
                    var second = await Task.WhenAll(clients.Select(client => client.ReadInt16Async(address, deadline.Token)));
                    Assert.That(second, Has.All.EqualTo((short)7));
                }
            }
            finally
            {
                foreach (var client in clients)
                    if (client != null) await client.DisposeAsync();
            }
        }

        [Test, Category("Snap7Integration")]
        public async Task Snap7RepeatedDisconnectClosesNewAndHalfOpenSessions()
        {
            var executable = Environment.GetEnvironmentVariable("INDULINK_TEST_SNAP7_SERVER");
            if (string.IsNullOrEmpty(executable)) Assert.Ignore("请指定本机 Snap7Server。");
            int port = GetPort();
            await using var server = new Snap7Simulator(executable, port: port);
            await server.StartAsync();
            int rounds = GetRounds(5);
            for (int i = 0; i < rounds; i++)
            {
                await DisconnectDuringAcceptAsync(port, server.SimulateDisconnectAsync);
                if (i % 5 == 4) await server.RestartAsync();
                else await server.RestoreConnectionAsync();
                using var client = new SiemensS7Client(new SiemensS7ClientOptions
                {
                    DeviceId = "local",
                    Host = "127.0.0.1",
                    Port = port,
                    AutoReconnect = false
                });
                await client.ConnectAsync();
                Assert.AreEqual(12.5f, await client.ReadFloatAsync("DB1.DBD8"), $"S7 恢复第 {i + 1} 轮");
                await client.DisconnectAsync();
            }
        }

        [Test, Category("SimulatorIntegration")]
        public async Task ModbusRepeatedDisconnectClosesNewAndHalfOpenSessions()
        {
            await using var server = new ModbusTcpSimulator(new[] { new SimulationPoint("HR0", DataType.Int16, "7") }, port: 0);
            await server.StartAsync();
            int rounds = GetRounds(5);
            for (int i = 0; i < rounds; i++)
            {
                await DisconnectDuringAcceptAsync(server.Port, () => server.SimulateDisconnectAsync());
                if (i % 5 == 4) await server.RestartAsync();
                else await server.RestoreConnectionAsync();
                using var client = ModbusTcpClient.Create("127.0.0.1", port: server.Port,
                    deviceProfile: ModbusDeviceProfiles.Generic);
                await client.ConnectAsync();
                Assert.AreEqual(7, await client.ReadInt16Async("HR0"), $"Modbus 恢复第 {i + 1} 轮");
                await client.DisconnectAsync();
            }
        }

        private static async Task DisconnectDuringAcceptAsync(int port, Func<Task> disconnect)
        {
            // 一个连接只发帧头的首字节，其余连接在服务关闭的同时接入。
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            var clients = Enumerable.Range(0, 16).Select(_ => new TcpClient()).ToArray();
            try
            {
                await clients[0].ConnectAsync(IPAddress.Loopback, port, limit.Token);
                await clients[0].GetStream().WriteAsync(new byte[] { 3 }, limit.Token);
                var connecting = clients.Skip(1).Select(client => ConnectDuringStopAsync(client, port, limit.Token)).ToArray();
                await disconnect().WaitAsync(TimeSpan.FromSeconds(3));
                await Task.WhenAll(connecting);
                await Task.WhenAll(clients.Where(client => client.Connected).Select(VerifyClosedAsync));
                using var probe = new TcpListener(IPAddress.Loopback, port);
                probe.Start();
            }
            finally
            {
                foreach (var client in clients) client.Dispose();
            }
        }

        private static async Task ConnectDuringStopAsync(TcpClient client, int port, CancellationToken token)
        {
            try { await client.ConnectAsync(IPAddress.Loopback, port, token); }
            catch (SocketException error) when (error.SocketErrorCode is SocketError.ConnectionRefused
                or SocketError.ConnectionReset or SocketError.ConnectionAborted)
            {
                // 停止时拒绝或复位连接属于正常结果。
                return;
            }
        }

        private static async Task VerifyClosedAsync(TcpClient client)
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            try
            {
                int received = await client.GetStream().ReadAsync(new byte[1], deadline.Token);
                Assert.AreEqual(0, received, "停止后的客户端仍在接收数据");
            }
            catch (IOException) { return; } // 服务端复位连接也表示已关闭。
        }

        [Test, Category("SimulatorIntegration")]
        public async Task OpcUaShutdownInterruptsDelayedReadsAndPreservesOnlyCommittedValues()
        {
            var directory = Directory.CreateTempSubdirectory("indulink-pressure-");
            try
            {
                await using var server = new OpcUaSimulator(new[] { new SimulationPoint("Counter", DataType.Int16, "5") },
                    $"opc.tcp://localhost:{GetPort()}/Pressure", certificateStoreDirectory: directory.FullName);
                await server.StartAsync();
                var address = server.GetNodeId("Counter");
                int rounds = GetRounds(2);
                for (int i = 0; i < rounds; i++)
                {
                    using var client = new OpcUaClient(new OpcUaClientOptions
                    {
                        DeviceId = "local",
                        EndpointUrl = server.Endpoint,
                        UseSecurity = false
                    });
                    await client.ConnectAsync();
                    short value = (short)(100 + i);
                    await client.WriteAsync(new WriteRequest("local", address, DataType.Int16, value), default);
                    server.Faults.Configure(delayMs: 60000);
                    server.Faults.SetNextReadFault(SimulationReadFault.CorruptValue);
                    var pending = client.ReadAsync(new ReadRequest("local", address, DataType.Int16), default);
                    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    while (server.Faults.PendingRead != SimulationReadFault.None) await Task.Delay(10, deadline.Token);

                    await server.SimulateDisconnectAsync().WaitAsync(TimeSpan.FromSeconds(15));
                    var result = await pending.WaitAsync(TimeSpan.FromSeconds(10));
                    Assert.AreEqual(QualityStatus.Bad, result.Quality);
                    server.Faults.Clear();
                    await client.DisconnectAsync();
                    if (i % 2 == 0) await server.RestoreConnectionAsync();
                    else await server.RestartAsync();
                    await client.ConnectAsync();
                    Assert.AreEqual(i % 2 == 0 ? value : 5, await client.ReadInt16Async(address));
                    await client.DisconnectAsync();
                }
            }
            finally { directory.Delete(true); }
        }
    }
}
