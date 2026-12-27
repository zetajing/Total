using InduLink.Protocols.Ads;
using NUnit.Framework;
using BeckhoffClient = TwinCAT.Ads.AdsClient;

namespace InduLink.Tests;

[TestFixture]
public sealed class AdsHandleCacheTests
{
    private const string ADDRESS = "MAIN.Count";
    private const uint OLD_HANDLE = 42;
    private const uint NEW_HANDLE = 73;

    [Test]
    public void KeepActiveHandlesWhenProbeFails()
    {
        // 只使用客户端对象区分连接，不连接路由或 PLC。
        using var active = new BeckhoffClient();
        using var probe = new BeckhoffClient();
        var cache = new AdsHandleCache();
        cache.Attach(active);
        Assert.That(cache.TryAdd(active, ADDRESS, OLD_HANDLE), Is.True);
        Assert.That(cache.Detach(probe), Is.Empty);
        Assert.That(cache.TryGet(probe, ADDRESS, out _), Is.False);
        Assert.That(cache.TryGet(active, ADDRESS.ToLowerInvariant(), out var handle), Is.True);
        Assert.That(handle, Is.EqualTo(OLD_HANDLE));
    }

    [Test]
    public void RejectLateHandlesAfterReconnect()
    {
        using var previous = new BeckhoffClient();
        using var current = new BeckhoffClient();
        var cache = new AdsHandleCache();
        cache.Attach(previous);
        cache.TryAdd(previous, ADDRESS, OLD_HANDLE);
        var released = cache.Detach(previous);
        Assert.That(released, Has.Length.EqualTo(1));
        Assert.That(released[0].Value, Is.EqualTo(OLD_HANDLE));
        cache.Attach(current);
        Assert.That(cache.TryAdd(previous, ADDRESS, OLD_HANDLE), Is.False);
        Assert.That(cache.TryAdd(current, ADDRESS, NEW_HANDLE), Is.True);
        Assert.That(cache.TryAdd(current, ADDRESS, OLD_HANDLE), Is.False);
        Assert.That(cache.Detach(previous), Is.Empty);
        Assert.That(cache.TryGet(current, ADDRESS, out var handle), Is.True);
        Assert.That(handle, Is.EqualTo(NEW_HANDLE));
    }
}
