using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Exceptions;
using Opc.Ua;
using DataValue = InduLink.Abstractions.DataValue;
using ReadRequest = InduLink.Abstractions.ReadRequest;
using Opc.Ua.Client;
using UaMonitoredItem = Opc.Ua.Client.MonitoredItem;
using UaSubscription = Opc.Ua.Client.Subscription;
using UaMonitoredItemNotificationEventArgs = Opc.Ua.Client.MonitoredItemNotificationEventArgs;

namespace InduLink.Protocols.OpcUa
{
    // 重连只替换驱动句柄，保留业务订阅和回调。
    public sealed partial class OpcUaClient
    {
        public async Task<string> SubscribeNativeAsync(
            SubscriptionRequest request,
            EventHandler<SubscriptionEvent> handler,
            CancellationToken cancellationToken)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (!string.Equals(DeviceId, request.DeviceId, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Subscription device ID does not match the client device ID.", nameof(request));
            if (request.Items == null || request.Items.Count == 0)
                throw new ArgumentException("Subscription must contain at least one read request.", nameof(request));
            foreach (var item in request.Items)
            {
                if (!string.Equals(DeviceId, item.DeviceId, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Subscription item device ID does not match the client device ID.", nameof(request));
            }

            var subscriptionId = NativeSubscriptionPrefix + request.SubscriptionKey;
            var registration = new NativeSubscriptionRegistration(subscriptionId, request, handler);
            // 等锁期间可能取消，提前登记会让重试误判为重复订阅。
            var has_added = false;
            await _nativeSubscriptionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                has_added = _nativeSubscriptions.TryAdd(subscriptionId, registration);
                if (!has_added)
                    throw new InvalidOperationException(
                        $"Subscription '{request.SubscriptionKey}' already exists.");
                var session = GetConnectedSession();
                await InstallNativeSubscriptionAsync(session, registration, cancellationToken).ConfigureAwait(false);
                Logger.Info(string.Format(
                    "OPC UA native subscription started | Key={0} | Device={1} | Items={2} | Interval={3}ms",
                    request.SubscriptionKey,
                    DeviceId,
                    request.Items.Count,
                    request.Interval.TotalMilliseconds));
                return subscriptionId;
            }
            catch
            {
                if (has_added) _nativeSubscriptions.TryRemove(subscriptionId, out _);
                DisposeSubscription(registration.DetachSubscription());
                throw;
            }
            finally
            {
                _nativeSubscriptionGate.Release();
            }
        }

        public async Task<bool> TryUnsubscribeNativeAsync(string subscriptionId, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(subscriptionId) ||
                !subscriptionId.StartsWith(NativeSubscriptionPrefix, StringComparison.OrdinalIgnoreCase))
                return false;

            await _nativeSubscriptionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                NativeSubscriptionRegistration registration;
                if (!_nativeSubscriptions.TryRemove(subscriptionId, out registration))
                    return true;

                var subscription = registration.DetachSubscription();
                var session = Volatile.Read(ref _session);
                try
                {
                    if (session != null && subscription != null && session.Connected)
                        await session.RemoveSubscriptionAsync(subscription, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    Logger.Warn("OPC UA native subscription removal failed; local registration was removed. " + ex.Message);
                }
                finally
                {
                    DisposeSubscription(subscription);
                }

                Logger.Info("OPC UA native subscription stopped | Key=" + subscriptionId);
                return true;
            }
            finally
            {
                _nativeSubscriptionGate.Release();
            }
        }

        private async Task RestoreNativeSubscriptionsAsync(ISession session, CancellationToken cancellationToken)
        {
            foreach (var registration in _nativeSubscriptions.Values.ToArray())
            {
                cancellationToken.ThrowIfCancellationRequested();
                await InstallNativeSubscriptionAsync(session, registration, cancellationToken).ConfigureAwait(false);
            }
        }

        private async Task InstallNativeSubscriptionAsync(
            ISession session,
            NativeSubscriptionRegistration registration,
            CancellationToken cancellationToken)
        {
            var subscription = new UaSubscription(null, new SubscriptionOptions());
            subscription.DisplayName = "InduLink-" + registration.Id;
            subscription.PublishingInterval = (int)Math.Min(int.MaxValue,
                Math.Max(50d, registration.Request.Interval.TotalMilliseconds));
            subscription.KeepAliveCount = 10;
            subscription.LifetimeCount = 30;
            subscription.TimestampsToReturn = TimestampsToReturn.Both;
            subscription.SequentialPublishing = true;
            subscription.PublishingEnabled = true;

            var items = new List<NativeSubscriptionItem>();
            try
            {
                foreach (var request in registration.Request.Items)
                {
                    var monitoredItem = new UaMonitoredItem(null, new MonitoredItemOptions());
                    monitoredItem.DisplayName = request.Address;
                    monitoredItem.StartNodeId = ParseNodeId(request.Address);
                    monitoredItem.AttributeId = Attributes.Value;
                    monitoredItem.SamplingInterval = (int)Math.Min(int.MaxValue,
                        Math.Max(0d, registration.Request.Interval.TotalMilliseconds));
                    monitoredItem.QueueSize = 1;
                    monitoredItem.DiscardOldest = true;
                    monitoredItem.MonitoringMode = MonitoringMode.Reporting;
                    monitoredItem.Notification += (item, args) => OnMonitoredItemNotification(registration, item, args);
                    subscription.AddItem(monitoredItem);
                    items.Add(new NativeSubscriptionItem(monitoredItem, request));
                }

                session.AddSubscription(subscription);
                registration.AttachSubscription(subscription, items);
                await subscription.CreateAsync(cancellationToken).ConfigureAwait(false);
                EnsureCurrentSession(session);
            }
            catch
            {
                registration.DetachSubscription(subscription);
                try { await session.RemoveSubscriptionAsync(subscription, CancellationToken.None).ConfigureAwait(false); }
                catch (Exception error) { Logger.Error("OPC UA removal failed.", error); }
                DisposeSubscription(subscription);
                throw;
            }
        }

        private void OnMonitoredItemNotification(
            NativeSubscriptionRegistration registration,
            UaMonitoredItem monitoredItem,
            UaMonitoredItemNotificationEventArgs args)
        {
            try
            {
                ReadRequest request;
                if (!registration.TryGetRequest(monitoredItem, out request))
                    return;

                var values = monitoredItem.DequeueValues();
                if (values == null)
                    return;

                foreach (var value in values)
                {
                    var handler = registration.Handler;
                    if (handler == null)
                        continue;

                    var converted = ConvertValue(request, value);
                    IReadOnlyList<DataValue> snapshot;
                    if (!registration.TryBuildSnapshot(monitoredItem, converted, out snapshot))
                        continue;

                    handler(this, new SubscriptionEvent(
                        registration.Id,
                        snapshot,
                        converted.Timestamp));
                }
            }
            catch (Exception ex)
            {
                Logger.Error("OPC UA native subscription handler failed | Key=" + registration.Id, ex);
            }
        }

        private sealed class NativeSubscriptionRegistration
        {
            private readonly object _sync = new object();
            private UaSubscription _subscription;
            private List<NativeSubscriptionItem> _items = new List<NativeSubscriptionItem>();
            private Dictionary<UaMonitoredItem, ReadRequest> _requestsByItem =
                new Dictionary<UaMonitoredItem, ReadRequest>();
            private Dictionary<UaMonitoredItem, DataValue> _latestValues =
                new Dictionary<UaMonitoredItem, DataValue>();

            public NativeSubscriptionRegistration(
                string id,
                SubscriptionRequest request,
                EventHandler<SubscriptionEvent> handler)
            {
                Id = id;
                Request = request;
                Handler = handler;
            }

            public string Id { get; private set; }
            public SubscriptionRequest Request { get; private set; }
            public EventHandler<SubscriptionEvent> Handler { get; private set; }

            public void AttachSubscription(
                UaSubscription subscription,
                List<NativeSubscriptionItem> items)
            {
                lock (_sync)
                {
                    _subscription = subscription;
                    _items = items;
                    _requestsByItem = items.ToDictionary(item => item.MonitoredItem, item => item.Request);
                    _latestValues = new Dictionary<UaMonitoredItem, DataValue>();
                }
            }

            public UaSubscription DetachSubscription(UaSubscription expected = null)
            {
                lock (_sync)
                {
                    if (expected != null && !ReferenceEquals(_subscription, expected))
                        return null;

                    var subscription = _subscription;
                    _subscription = null;
                    _items = new List<NativeSubscriptionItem>();
                    _requestsByItem = new Dictionary<UaMonitoredItem, ReadRequest>();
                    _latestValues = new Dictionary<UaMonitoredItem, DataValue>();
                    return subscription;
                }
            }

            public bool TryGetRequest(UaMonitoredItem item, out ReadRequest request)
            {
                lock (_sync)
                    return _requestsByItem.TryGetValue(item, out request);
            }

            public bool TryBuildSnapshot(
                UaMonitoredItem item,
                DataValue value,
                out IReadOnlyList<DataValue> snapshot)
            {
                lock (_sync)
                {
                    if (!_requestsByItem.ContainsKey(item))
                    {
                        snapshot = null;
                        return false;
                    }

                    _latestValues[item] = value;
                    if (_latestValues.Count < _items.Count)
                    {
                        snapshot = null;
                        return false;
                    }

                    var ordered = new List<DataValue>(_items.Count);
                    foreach (var entry in _items)
                        ordered.Add(_latestValues[entry.MonitoredItem]);

                    snapshot = ordered;
                    return true;
                }
            }
        }

        private sealed class NativeSubscriptionItem
        {
            public NativeSubscriptionItem(UaMonitoredItem monitoredItem, ReadRequest request)
            {
                MonitoredItem = monitoredItem;
                Request = request;
            }

            public UaMonitoredItem MonitoredItem { get; private set; }
            public ReadRequest Request { get; private set; }
        }
    }
}
