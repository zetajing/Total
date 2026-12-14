using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Runtime;
using NUnit.Framework;

namespace InduLink.Tests;

public sealed partial class LifecycleStabilityTests
{
    private const int DEVICE_COUNT = 16;
    private const int CAPACITY = 4;
    private const int BURST = 32;
    private const int SAMPLE_SECONDS = 10;
    private const int DEFAULT_SECONDS = 120;
    private const int RECOVERY_SECONDS = 5;
    private const int CHECK_MS = 10;

    [Test, Explicit("单独运行，避免其他测试干扰进程资源采样")]
    public async Task MeasureHostRecoveryUnderLoad()
    {
        var seconds = Environment.GetEnvironmentVariable("INDULINK_SOAK_SECONDS");
        var duration = seconds == null ? DEFAULT_SECONDS : int.Parse(seconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(duration);
        var directory = CreatePointDirectory();
        try
        {
            var devices = Enumerable.Range(1, DEVICE_COUNT).Select(index => Device($"sim{index}"));
            var config = Config(devices.ToArray());
            var clients = config.Devices.ToDictionary(item => item.Name,
                item => new LifecycleClient(item.Name));

            await using var host = new InduLinkDeviceHost(config, directory,
                item => clients[item.Name]);
            var path = Path.Combine(TestContext.CurrentContext.WorkDirectory,
                $"recovery-{Guid.NewGuid():N}.csv");
            TestContext.Progress.WriteLine(path);
            using var log = new StreamWriter(path) { AutoFlush = true };
            log.WriteLine("seconds,cycles,batches,managed_bytes,private_bytes,threads,handles");
            await RunRecoveryCyclesAsync(host, clients, log, TimeSpan.FromSeconds(duration));
            TestContext.AddTestAttachment(path);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static async Task RunRecoveryCyclesAsync(InduLinkDeviceHost host,
        Dictionary<string, LifecycleClient> clients, StreamWriter log, TimeSpan duration)
    {
        await host.StartAsync();
        using var process = Process.GetCurrentProcess();
        var timer = Stopwatch.StartNew();
        var next_sample = TimeSpan.Zero;
        long cycles = 0;
        while (timer.Elapsed < duration)
        {
            foreach (var client in clients.Values)
                await client.DisconnectAsync(CancellationToken.None);

            cycles++;
            await WaitForRecoveryAsync(host, cycles);
            foreach (var pair in clients)
                CheckBurst(host.Get(pair.Key), pair.Value, cycles);

            if (timer.Elapsed < next_sample) continue;
            RecordResources(process, log, timer.Elapsed, cycles);
            next_sample = timer.Elapsed + TimeSpan.FromSeconds(SAMPLE_SECONDS);
        }
        RecordResources(process, log, timer.Elapsed, cycles);
        await host.StopAsync();
        Assert.That(clients.Values.All(client => !client.IsConnected), Is.True);
    }

    private static async Task WaitForRecoveryAsync(InduLinkDeviceHost host, long cycles)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(RECOVERY_SECONDS));
        foreach (var device in host.Devices.Values)
        {
            while (true)
            {
                var status = device.GetMonitoringSnapshot();
                if (status.IsConnected && status.HasSubscription &&
                    status.ReconnectAttempts >= cycles) break;
                await Task.Delay(CHECK_MS, timeout.Token);
            }
        }
    }

    private static void CheckBurst(InduLinkHostedDevice device, LifecycleClient client, long cycles)
    {
        // 故意不消费，确保慢订阅者不会让缓存无限增长。
        using (var stream = device.OpenValueStream(CAPACITY))
        {
            for (int i = 0; i < BURST; i++) client.Publish(GoodValue());
            Assert.That(stream.PendingBatches, Is.EqualTo(CAPACITY));
        }

        var snapshot = device.GetMonitoringSnapshot();
        Assert.That(snapshot.ActiveStreams, Is.Zero);
        Assert.That(snapshot.ReceivedBatches, Is.EqualTo(cycles * BURST));
        Assert.That(snapshot.DroppedBatches, Is.EqualTo(cycles * (BURST - CAPACITY)));
    }

    private static void RecordResources(Process process, StreamWriter log,
        TimeSpan elapsed, long cycles)
    {
        // 避免强制回收改变实际运行节奏，托管内存包含尚未回收的临时对象。
        process.Refresh();
        var batches = cycles * DEVICE_COUNT * BURST;
        log.WriteLine(string.Join(",", (long)elapsed.TotalSeconds, cycles, batches,
            GC.GetTotalMemory(false), process.PrivateMemorySize64, process.Threads.Count,
            process.HandleCount));
    }
}
