using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Diagnostics;
using InduLink.Runtime;
using NUnit.Framework;

namespace InduLink.Tests;

public sealed partial class LifecycleStabilityTests
{
    [Test]
    public async Task RestoreSubscriptionWithoutRepeatingTheSameErrorLog()
    {
        const string NAME = "line-1";
        const int LIMIT_MS = 400;
        const int FAILURES = 2;
        const int WAIT_SECONDS = 5;
        var directory = CreatePointDirectory();
        try
        {
            var device = Device(NAME);
            device.Runtime.MaxReconnectDelayMilliseconds = LIMIT_MS;
            var client = new LifecycleClient(NAME);
            var logger = new RecoveryLogger();
            await using var host = new InduLinkDeviceHost(
                Config(device), directory, _ => client, logger);
            var restored = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            host.DeviceStateChanged += (_, args) =>
            {
                if (args.ErrorMessage == null && client.UnsubscribeCalls > FAILURES)
                    restored.TrySetResult(true);
            };
            await host.StartAsync();

            // 模拟旧订阅连续两次无法释放，第三次允许恢复。
            client.UnsubscribeFailuresRemaining = FAILURES;
            await client.DisconnectAsync(CancellationToken.None);
            await restored.Task.WaitAsync(TimeSpan.FromSeconds(WAIT_SECONDS));

            var snapshot = host.Get(NAME).GetMonitoringSnapshot();
            Assert.That(snapshot.HasSubscription, Is.True);
            Assert.That(snapshot.IsConnected, Is.True);
            Assert.That(snapshot.ReconnectAttempts, Is.EqualTo(FAILURES + 1));
            Assert.That(logger.Errors, Is.EqualTo(1));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private sealed class RecoveryLogger : IInduLinkLogger
    {
        public int Errors { get; private set; }
        public void Trace(string message) => TestContext.WriteLine(message);
        public void Info(string message) => TestContext.WriteLine(message);
        public void Warn(string message) => TestContext.WriteLine(message);

        public void Error(string message, Exception exception)
        {
            Errors++;
            TestContext.WriteLine(message + exception.Message);
        }
    }
}
