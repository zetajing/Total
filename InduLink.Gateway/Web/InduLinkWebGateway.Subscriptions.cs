using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Runtime;

namespace InduLink.Web.Gateway;

public sealed partial class InduLinkWebGateway
{
    private async Task SubscribeAsync(GatewaySession session,
        GatewaySubscriptionCommand command, CancellationToken token)
    {
        var items = command.Items.DistinctBy(
            item => SubscriptionKey(item.Device, item.Tag), StringComparer.OrdinalIgnoreCase);
        var requested = items.ToList();
        var additions = PrepareSubscriptions(session, requested);
        try
        {
            var reads = requested.Select(item =>
                new TagGatewayReadItem(item.Device, item.Tag)).ToList();
            var values = await _tagGateway.ReadAsync(reads, token).ConfigureAwait(false);
            var message = new
            {
                type = "snapshot", correlationId = command.CorrelationId,
                items = values, timestampUtc = DateTimeOffset.UtcNow
            };
            await SendJsonAsync(session, message, token).ConfigureAwait(false);
            ActivateSubscriptions(session, additions, values);
        }
        finally
        {
            // 同一会话串行接收命令。读或发送失败只撤销未生效的新增项。
            lock (session.SubscriptionSync) session.Staged.Clear();
        }
    }

    private List<GatewayReadItem> PrepareSubscriptions(
        GatewaySession session, List<GatewayReadItem> requested)
    {
        var additions = new List<GatewayReadItem>();
        foreach (var item in requested)
        {
            EnsureConfiguredTag(item.Device, item.Tag);
            var key = SubscriptionKey(item.Device, item.Tag);
            if (!session.Subscriptions.ContainsKey(key)) additions.Add(item);
        }
        if (session.Subscriptions.Count + additions.Count > _options.MaxSubscriptionsPerSession)
            throw new InvalidOperationException("The session subscription limit has been reached.");

        lock (session.SubscriptionSync)
        {
            foreach (var item in additions)
                session.Staged[SubscriptionKey(item.Device, item.Tag)] = null;
        }
        return additions;
    }

    private void ActivateSubscriptions(GatewaySession session, List<GatewayReadItem> additions,
        IReadOnlyList<TagGatewayValue> values)
    {
        var signatures = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var value in values)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.TagName)) continue;
            var key = SubscriptionKey(value.DeviceName, value.TagName);
            signatures[key] = CreateValueSignature(value);
        }

        bool has_changes = false;
        lock (session.SubscriptionSync)
        {
            foreach (var item in additions)
            {
                var key = SubscriptionKey(item.Device, item.Tag);
                var latest = session.Staged[key];
                session.Staged.Remove(key);
                session.Subscriptions[key] = new GatewaySubscription(item.Device, item.Tag);
                if (signatures.TryGetValue(key, out var signature))
                    session.ValueSignatures[key] = signature;
                if (latest != null && QueueChange(session, key, latest)) has_changes = true;
            }
        }
        if (has_changes) SignalPush(session);
    }

    private static void RemoveSubscriptions(GatewaySession session,
        IEnumerable<GatewayReadItem> items)
    {
        lock (session.SubscriptionSync)
        {
            foreach (var item in items)
            {
                var key = SubscriptionKey(item.Device, item.Tag);
                session.Subscriptions.TryRemove(key, out _);
                session.ValueSignatures.TryRemove(key, out _);
                session.PendingValues.TryRemove(key, out _);
            }
        }
    }

    private void TagGatewayOnValuesChanged(object sender, TagGatewayValuesChangedEventArgs args)
    {
        foreach (var session in _sessions.Values)
        {
            if (Volatile.Read(ref session.IsClosing) != 0) continue;
            bool has_changes = false;
            foreach (var value in args.Values)
            {
                if (value == null || string.IsNullOrWhiteSpace(value.TagName)) continue;
                var key = SubscriptionKey(value.DeviceName, value.TagName);
                lock (session.SubscriptionSync)
                {
                    // 首帧前每个点只保留最新变化，避免先收到变化再被旧快照覆盖。
                    if (session.Staged.ContainsKey(key)) session.Staged[key] = value;
                    else if (QueueChange(session, key, value)) has_changes = true;
                }
            }
            if (has_changes) SignalPush(session);
        }
    }

    private bool QueueChange(GatewaySession session, string key, TagGatewayValue value)
    {
        if (!session.Subscriptions.ContainsKey(key)) return false;
        var signature = CreateValueSignature(value);
        if (session.ValueSignatures.TryGetValue(key, out var previous) && previous == signature)
            return false;

        session.ValueSignatures[key] = signature;
        session.PendingValues[key] = value;
        return true;
    }
}
