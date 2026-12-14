using System;
using InduLink.Abstractions;
using InduLink.Runtime;
using NUnit.Framework;

namespace InduLink.Tests;

[TestFixture]
public sealed class DeviceSampleCacheTests
{
    private const string ADDRESS = "D0";
    private const string TAG = "Speed";
    private const short VALUE = 10;
    private static readonly TimeSpan LIFETIME = TimeSpan.FromSeconds(5);

    [Test]
    public void RejectFutureSampleEvenAfterClockCatchesUp()
    {
        var clock = new SampleClock();
        var cache = CreateCache(clock);
        cache.Update(new[] { CreateValue(clock.Utc) });
        Assert.That(cache.TryGetFresh<short>(TAG, LIFETIME, out _), Is.True);
        cache.Update(new[] { CreateValue(clock.Utc + LIFETIME) });
        Assert.That(cache.TryGetFresh<short>(TAG, LIFETIME, out _), Is.False);
        clock.Utc += LIFETIME;
        clock.Elapsed += LIFETIME;
        Assert.That(cache.TryGetFresh<short>(TAG, LIFETIME, out _), Is.False);
    }

    [Test]
    public void CountTransitTimeWhenClockRollsBack()
    {
        var clock = new SampleClock();
        var cache = CreateCache(clock);
        var transit = TimeSpan.FromSeconds(2);
        cache.Update(new[] { CreateValue(clock.Utc - transit) });
        // 计时器走过三秒后系统时钟被拨回，样本实际已到有效期边界。
        clock.Elapsed = LIFETIME - transit;
        Assert.That(cache.TryGetFresh<short>(TAG, LIFETIME, out _), Is.True);
        clock.Elapsed += TimeSpan.FromTicks(1);
        Assert.That(cache.TryGetFresh<short>(TAG, LIFETIME, out _), Is.False);
    }

    [Test]
    public void InvalidatePreviousValueOnBadQuality()
    {
        var clock = new SampleClock();
        var cache = CreateCache(clock);
        cache.Update(new[] { CreateValue(clock.Utc) });
        cache.Update(new[] { CreateValue(clock.Utc, QualityStatus.Bad) });
        Assert.That(cache.TryGetFresh<short>(TAG, LIFETIME, out _), Is.False);
        cache.Update(new[] { CreateValue(clock.Utc) });
        Assert.That(cache.TryGetFresh<short>(TAG, LIFETIME, out var value), Is.True);
        Assert.That(value, Is.EqualTo(VALUE));
    }

    private static DeviceSampleCache CreateCache(TimeProvider clock)
    {
        var tag = new InduLinkTag(ADDRESS, DataType.Int16, name: TAG);
        return new DeviceSampleCache(ProtocolKind.ModbusTcp, new[] { tag }, clock);
    }

    private static DataValue CreateValue(DateTimeOffset timestamp,
        QualityStatus quality = QualityStatus.Good)
    {
        return new DataValue(ADDRESS, DataType.Int16, VALUE, null, quality, timestamp, null);
    }

    private sealed class SampleClock : TimeProvider
    {
        public DateTimeOffset Utc { get; set; } = DateTimeOffset.UnixEpoch;
        public TimeSpan Elapsed { get; set; }
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => Elapsed.Ticks;
        public override DateTimeOffset GetUtcNow() => Utc;
    }
}
