using System;
using InduLink.Runtime;
using NUnit.Framework;

namespace InduLink.Tests;

public sealed class DeviceReconnectPolicyTests
{
    private const int BASE_MS = 1000;
    private const int MAX_MS = 2000;
    private const int MIN_RETRY_MS = 1600;
    private const int MINUTE_MS = 60_000;

    [Test]
    public void LimitRepeatedLogsWithoutHidingNewFailures()
    {
        var policy = new DeviceReconnectPolicy(BASE_MS, MAX_MS);
        var error = new TimeoutException("device offline");
        Assert.That(policy.RecordFailureAndCheckLog(error, 0), Is.True);
        Assert.That(policy.GetDelayMilliseconds(), Is.EqualTo(BASE_MS));
        Assert.That(policy.RecordFailureAndCheckLog(error, 1), Is.False);
        Assert.That(policy.GetDelayMilliseconds(), Is.InRange(MIN_RETRY_MS, MAX_MS));
        Assert.That(policy.RecordFailureAndCheckLog(error, MINUTE_MS), Is.True);
        var changed = new TimeoutException("subscription failed");
        Assert.That(policy.RecordFailureAndCheckLog(changed, MINUTE_MS), Is.True);
        Assert.That(policy.GetDelayMilliseconds(), Is.InRange(MIN_RETRY_MS, MAX_MS));

        // 恢复后立即出现相同故障也必须记录。
        policy.Reset();
        Assert.That(policy.GetDelayMilliseconds(), Is.EqualTo(BASE_MS));
        Assert.That(policy.RecordFailureAndCheckLog(changed, MINUTE_MS), Is.True);
    }

    [Test]
    public void PreserveFixedDelayByDefault()
    {
        var policy = new DeviceReconnectPolicy(BASE_MS, 0);
        var error = new TimeoutException();
        policy.RecordFailureAndCheckLog(error, 0);
        policy.RecordFailureAndCheckLog(error, 1);
        Assert.That(policy.GetDelayMilliseconds(), Is.EqualTo(BASE_MS));
    }

    [Test]
    public void RejectLimitBelowBaseDelay()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new DeviceReconnectPolicy(BASE_MS, BASE_MS - 1));
    }
}
