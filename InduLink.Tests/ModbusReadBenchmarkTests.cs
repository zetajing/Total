using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Protocols.Modbus;
using InduLink.Runtime;
using InduLink.Simulation;
using NUnit.Framework;

namespace InduLink.Tests;

[TestFixture, NonParallelizable]
public sealed class ModbusReadBenchmarkTests
{
    private const int WARMUP = 10;
    private const int ROUNDS = 100;
    private const double P95 = 0.95;
    private const string DEVICE = "modbus";
    private const string PREFIX = "HR";

    [Test, Explicit("单独运行以减少其他测试对进程分配计数的影响")]
    public async Task MeasureModbusLoopbackReads()
    {
        var counts = new[] { 1, 10, 100, 500, 1000 };
        var points = Enumerable.Range(0, counts.Max()).Select(index =>
            new SimulationPoint(PREFIX + index, DataType.Int16,
                index.ToString(CultureInfo.InvariantCulture)));
        await using var simulator = new ModbusTcpSimulator(points, port: 0);
        await simulator.StartAsync();
        using var client = new ModbusTcpClient(new ModbusTcpClientOptions
        {
            DeviceId = DEVICE, Host = "127.0.0.1", Port = simulator.Port,
            DeviceProfile = ModbusDeviceProfiles.Generic
        });
        await client.ConnectAsync();
        var path = Path.Combine(TestContext.CurrentContext.WorkDirectory,
            $"modbus-{Guid.NewGuid():N}.csv");
        using (var log = new StreamWriter(path))
        {
            log.WriteLine("points,round,elapsed_us,process_allocated_bytes");
            foreach (var count in counts) await MeasureBatchAsync(client, count, log);
        }
        TestContext.Progress.WriteLine(path);
        TestContext.AddTestAttachment(path);
    }

    private static async Task MeasureBatchAsync(ModbusTcpClient client, int count, StreamWriter log)
    {
        var requests = Enumerable.Range(0, count).Select(index =>
            new ReadRequest(DEVICE, PREFIX + index, DataType.Int16)).ToArray();
        var times = new double[ROUNDS];
        var allocations = new long[ROUNDS];
        for (int i = -WARMUP; i < ROUNDS; i++)
        {
            // 异步收发会切换线程，进程分配量包含模拟器和驱动两端。
            var before = GC.GetTotalAllocatedBytes(true);
            var start = Stopwatch.GetTimestamp();
            var result = await client.ReadManyAsync(requests, CancellationToken.None);
            var elapsed = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            var allocated = GC.GetTotalAllocatedBytes(true) - before;
            CheckValues(result, count);
            if (i < 0) continue;
            times[i] = elapsed;
            allocations[i] = allocated;
            log.WriteLine(FormattableString.Invariant($"{count},{i + 1},{elapsed:F1},{allocated}"));
        }
        Array.Sort(times);
        var p95 = times[(int)Math.Ceiling(ROUNDS * P95) - 1];
        TestContext.Progress.WriteLine(
            $"{count} points: avg {times.Average():F1} us, p95 {p95:F1} us, " +
            $"avg {allocations.Average():F0} bytes");
    }

    private static void CheckValues(BatchReadResult result, int count)
    {
        if (result.Values.Count != count) Assert.Fail("返回点数不一致");
        for (int i = 0; i < count; i++)
        {
            var sample = result.Values[i];
            if (sample.Quality != QualityStatus.Good || !Equals(sample.Value, (short)i))
                Assert.Fail($"HR{i} 返回错误，{sample.ErrorMessage}");
        }
    }
}
