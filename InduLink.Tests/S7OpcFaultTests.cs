using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Protocols.OpcUa;
using InduLink.Protocols.S7;
using InduLink.Runtime;
using InduLink.Simulation;
using NUnit.Framework;

namespace InduLink.Tests
{
    [TestFixture, NonParallelizable]
    public class S7OpcFaultTests
    {
        [Test, Category("Snap7Integration")]
        public async Task Snap7FaultsRetainWritesAndRestartResetsDb()
        {
            var executable = Environment.GetEnvironmentVariable("INDULINK_TEST_SNAP7_SERVER");
            if (string.IsNullOrEmpty(executable)) Assert.Ignore("需要本机 Snap7Server。");
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            await using var simulator = new Snap7Simulator(executable, port: port, points: new[] { "INT DB1.DBW2=7" });
            await simulator.StartAsync();
            using var client = new SiemensS7Client(new SiemensS7ClientOptions
            {
                DeviceId = "snap7",
                Host = "127.0.0.1",
                Port = port,
                AutoReconnect = false,
                ConnectTimeoutMilliseconds = 2000,
                OperationTimeoutMilliseconds = 750
            });
            const string ADDRESS = "DB1.DBW2";
            await client.ConnectAsync();
            Assert.AreEqual(7, await client.ReadInt16Async(ADDRESS));
            simulator.Faults.SetNextReadFault(SimulationReadFault.CorruptValue);
            Assert.AreEqual(263, await client.ReadInt16Async(ADDRESS));
            Assert.AreEqual(7, await client.ReadInt16Async(ADDRESS));
            simulator.Faults.DropNextWriteReply();
            Assert.CatchAsync<Exception>(async () => await client.WriteAsync(ADDRESS, (short)42));
            Assert.IsFalse(simulator.Faults.IsWriteReplyPending);
            await client.DisconnectAsync();
            await simulator.SimulateDisconnectAsync();
            await simulator.RestoreConnectionAsync();
            await client.ConnectAsync();
            Assert.AreEqual(42, await client.ReadInt16Async(ADDRESS));
            simulator.Faults.Configure(timeoutPercent: 100);
            var result = await client.ReadAsync(new ReadRequest("snap7", ADDRESS, DataType.Int16), default);
            Assert.AreEqual(QualityStatus.Bad, result.Quality);
            simulator.Faults.Clear();
            await client.DisconnectAsync();
            await simulator.RestartAsync();
            await client.ConnectAsync();
            Assert.AreEqual(7, await client.ReadInt16Async(ADDRESS));
            simulator.SetBadReadByte(3);
            Assert.AreEqual(12.5f, await client.ReadFloatAsync("DB1.DBD8"));
            var failed = await client.ReadAsync(new ReadRequest("snap7", ADDRESS, DataType.Int16), default);
            Assert.AreEqual(QualityStatus.Bad, failed.Quality);
            Assert.AreEqual(1, simulator.Faults.Count);
        }

        [Test, Category("SimulatorIntegration")]
        public async Task OpcUaRequestFaultsOnlyAffectPointValues()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            var directory = Directory.CreateTempSubdirectory("ua-fault-");
            try
            {
                await using var simulator = new OpcUaSimulator(
                    new[] { new SimulationPoint("Value", DataType.Int16, "7"),
                        new SimulationPoint("Other", DataType.Int16, "9") },
                    $"opc.tcp://localhost:{port}/Fault", certificateStoreDirectory: directory.FullName);
                await simulator.StartAsync();
                using var client = new OpcUaClient(new OpcUaClientOptions
                {
                    DeviceId = "ua",
                    EndpointUrl = simulator.Endpoint,
                    UseSecurity = false
                });
                var address = simulator.GetNodeId("Value");
                simulator.Faults.SetNextReadFault(SimulationReadFault.CorruptValue);
                await client.ConnectAsync();
                Assert.AreEqual(6, await client.ReadInt16Async(address));
                Assert.AreEqual(7, await client.ReadInt16Async(address));
                simulator.Faults.DropNextWriteReply();
                Assert.CatchAsync<Exception>(async () =>
                    await client.WriteAsync(new WriteRequest("ua", address, DataType.Int16, (short)42), default));
                Assert.AreEqual(42, simulator.ReadValues()[0].Value);
                Assert.IsFalse(simulator.Faults.IsWriteReplyPending);
                await client.DisconnectAsync();
                await client.ConnectAsync();
                Assert.AreEqual(42, await client.ReadInt16Async(address));
                simulator.Faults.SetNextReadFault(SimulationReadFault.Timeout);
                Assert.CatchAsync<Exception>(async () => await client.ReadInt16Async(address));
                Assert.AreEqual(3, simulator.Faults.Count);
                await client.DisconnectAsync();
                await client.ConnectAsync();
                simulator.SetBadReadNode("Value");
                var values = await client.ReadManyAsync(new[]
                {
                    new ReadRequest("ua", address, DataType.Int16),
                    new ReadRequest("ua", simulator.GetNodeId("Other"), DataType.Int16)
                }, default);
                Assert.AreEqual(QualityStatus.Bad, values.Values[0].Quality);
                Assert.AreEqual(9, values.Values[1].Value);
                simulator.SetBadReadNode(null);
                simulator.Faults.SetNextReadFault(SimulationReadFault.Disconnect);
                Assert.CatchAsync<Exception>(async () => await client.ReadInt16Async(address));
                Assert.AreEqual("读取时关闭会话", simulator.Faults.LastFault);
            }
            finally { directory.Delete(true); }
        }
    }
}
