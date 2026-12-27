using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Protocols.Modbus;
using InduLink.Protocols.OpcUa;
using InduLink.Protocols.S7;
using InduLink.Simulation;
using NUnit.Framework;

namespace InduLink.Tests
{
    [TestFixture, NonParallelizable]
    public sealed class SimulatorSoakTests
    {
        [Test, Explicit("仅手动执行本机三协议持续读写测试")]
        public async Task RunThreeProtocolSoak()
        {
            var executable = Environment.GetEnvironmentVariable("INDULINK_TEST_SNAP7_SERVER");
            Assert.IsTrue(File.Exists(executable), "请指定本机 Snap7Server 可执行文件。");
            int minutes = int.Parse(Environment.GetEnvironmentVariable("INDULINK_SOAK_MINUTES") ?? "30");
            Assert.That(minutes, Is.InRange(1, 1440));
            var directory = Directory.CreateTempSubdirectory("indulink-soak-");
            try
            {
                await RunAsync(executable, directory.FullName, TimeSpan.FromMinutes(minutes));
            }
            finally { directory.Delete(true); }
        }

        private static int GetFreePort()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }

        private static async Task RunAsync(string executable, string directory, TimeSpan duration)
        {
            int port = GetFreePort();
            await using var s7 = new Snap7Simulator(executable, port: port);
            await s7.StartAsync();
            var points = new[]
            {
                new SimulationPoint("HR0", DataType.Int16, "0"),
                new SimulationPoint("HR1", DataType.Int16, "0")
            };
            await using var modbus = new ModbusTcpSimulator(points, port: 0);
            await modbus.StartAsync();
            await using var opc = new OpcUaSimulator(points, $"opc.tcp://localhost:{GetFreePort()}/Soak",
                certificateStoreDirectory: directory);
            await opc.StartAsync();
            bool reconnect = Environment.GetEnvironmentVariable("INDULINK_SOAK_RECONNECT") == "1";
            if (reconnect)
            {
                // 混合场景增加随机响应时间，保证重连前后的值仍可逐笔核对。
                s7.Faults.Configure(jitterMs: 5);
                modbus.Faults.Configure(jitterMs: 5);
                opc.Faults.Configure(jitterMs: 5);
            }

            // 每个连接独占一个点，第二个连接写负数，避免误读另一连接的值仍然通过。
            using var cancel = new CancellationTokenSource(duration + TimeSpan.FromSeconds(60));
            var counts = new long[6];
            var tasks = new Task[6];
            var timer = Stopwatch.StartNew();
            for (int i = 0; i < 2; i++)
            {
                var siemens = new SiemensS7Client(new SiemensS7ClientOptions
                {
                    DeviceId = "s7" + i,
                    Host = "127.0.0.1",
                    Port = port,
                    AutoReconnect = false
                });
                var tcp = ModbusTcpClient.Create("127.0.0.1", port: modbus.Port, deviceProfile: ModbusDeviceProfiles.Generic);
                var ua = new OpcUaClient(new OpcUaClientOptions
                {
                    DeviceId = "ua" + i,
                    EndpointUrl = opc.Endpoint,
                    UseSecurity = false
                });
                tasks[i] = VerifyLoopAsync(siemens, "DB1.DBW" + (2 * i), i, counts, duration, cancel, reconnect);
                tasks[i + 2] = VerifyLoopAsync(tcp, "HR" + i, i + 2, counts, duration, cancel, reconnect);
                tasks[i + 4] = VerifyLoopAsync(ua, opc.GetNodeId("HR" + i), i + 4, counts, duration, cancel, reconnect);
            }

            using var process = Process.GetCurrentProcess();
            var completed = Task.WhenAll(tasks);
            TestContext.Progress.WriteLine("seconds,s7a,s7b,mba,mbb,uaa,uab,privateBytes,heapBytes,handles,threads");
            do
            {
                await Task.WhenAny(completed, Task.Delay(TimeSpan.FromSeconds(30)));
                process.Refresh();
                TestContext.Progress.WriteLine($"{(int)timer.Elapsed.TotalSeconds},{string.Join(",", counts)}," +
                    $"{process.PrivateMemorySize64},{GC.GetTotalMemory(false)},{process.HandleCount},{process.Threads.Count}");
            } while (!completed.IsCompleted);
            await completed;
            Assert.That(counts, Has.All.GreaterThan(0L));
            Assert.IsNull(s7.LastError);
            Assert.IsNull(modbus.LastError);
            Assert.IsNull(opc.LastError);
        }

        private static async Task VerifyLoopAsync(IInduLinkClient client, string address, int index, long[] counts,
            TimeSpan duration, CancellationTokenSource cancel, bool reconnect)
        {
            using var connection = client;
            try
            {
                var token = cancel.Token;
                await client.ConnectAsync(token);
                var read = new ReadRequest(client.DeviceId, address, DataType.Int16);
                int sign = index % 2 == 0 ? 1 : -1;
                var timer = Stopwatch.StartNew();
                while (timer.Elapsed < duration)
                {
                    short value = (short)(sign * (counts[index] % 30000 + 1));
                    var write = new WriteRequest(client.DeviceId, address, DataType.Int16, value);
                    await client.WriteAsync(write, token);
                    // 每 2000 次在写确认后主动换连接，确保新连接能读回前一连接的结果。
                    if (reconnect && (counts[index] + 1) % 2000 == 0)
                    {
                        await client.DisconnectAsync(token);
                        await client.ConnectAsync(token);
                    }
                    var result = await client.ReadAsync(read, token);
                    if (result.Quality != QualityStatus.Good || !value.Equals(result.Value))
                        Assert.Fail($"{client.Kind} {address} 写入 {value}，读回 {result.Value}，质量 {result.Quality}");
                    Interlocked.Increment(ref counts[index]);
                    await Task.Delay(10, token);
                }
                await client.DisconnectAsync(token);
            }
            catch
            {
                cancel.Cancel();
                throw;
            }
        }
    }
}
