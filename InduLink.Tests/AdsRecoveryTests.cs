using System;
using System.Collections;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Exceptions;
using InduLink.Protocols.Ads;
using NUnit.Framework;
using BeckhoffClient = TwinCAT.Ads.AdsClient;

namespace InduLink.Tests;

[TestFixture]
public sealed class AdsRecoveryTests
{
    private const string ID = "ads:any:offline";

    [Test]
    public async Task PreserveSubscriptionWhenTransportDropsDuringRestore()
    {
        using var client = AdsClient.Create();
        var subscriptions = SeedSubscription(client);
        var state = new AdsDeviceStateSnapshot("Run", 0, DateTimeOffset.UtcNow);

        // 未连接的驱动模拟探测后断线，不访问真实路由。
        var transport = new BeckhoffClient();
        Assert.ThrowsAsync<InduLinkConnectionException>(() =>
            client.ActivateConnectionAsync(transport, state, CancellationToken.None));

        Assert.That(client.IsConnected, Is.False);
        Assert.That(client.LastDeviceState, Is.Null);
        Assert.That(subscriptions.Contains(ID), Is.True);
        await client.TryUnsubscribeNativeAsync(ID, CancellationToken.None);
        Assert.That(subscriptions.Count, Is.Zero);
    }

    private static IDictionary SeedSubscription(AdsClient client)
    {
        // 模拟上次连接留下的配置，避免为测试开放生产订阅表的写权限。
        var type = typeof(AdsClient);
        var field = type.GetField("_nativeSubscriptions",
            BindingFlags.Instance | BindingFlags.NonPublic);
        var subscriptions = (IDictionary)field.GetValue(client);
        var registration = type.GetNestedType("NativeSubscriptionRegistration",
            BindingFlags.NonPublic);
        var factory = registration.GetMethod("ForAny");
        var arguments = new object[]
        {
            ID, "MAIN.Count", typeof(int), null, TimeSpan.FromSeconds(1), true, null
        };
        subscriptions.Add(ID, factory.Invoke(null, arguments));
        return subscriptions;
    }
}
