using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;

namespace InduLink.Protocols.Ads
{
    public sealed partial class AdsClient
    {
        public async Task<string> SubscribeNativeAsync(
            SubscriptionRequest request,
            EventHandler<SubscriptionEvent> handler,
            CancellationToken cancellationToken)
        {
            ValidateSubscriptionRequest(request, handler);
            var subscriptionId = NativeSubscriptionPrefix + request.SubscriptionKey;
            var registration = NativeSubscriptionRegistration.ForShared(subscriptionId, request, handler);

            await _nativeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (_nativeSubscriptions.ContainsKey(subscriptionId))
                    throw new InvalidOperationException("Subscription '" + request.SubscriptionKey + "' already exists.");

                _nativeSubscriptions.Add(subscriptionId, registration);
                try
                {
                    await InstallNativeSubscriptionAsync(registration, cancellationToken).ConfigureAwait(false);
                    Logger.Info(string.Format(
                        CultureInfo.InvariantCulture,
                        "ADS native subscription started | Key={0} | Device={1} | Items={2} | Interval={3}ms",
                        request.SubscriptionKey,
                        DeviceId,
                        request.Items.Count,
                        request.Interval.TotalMilliseconds));
                    return subscriptionId;
                }
                catch
                {
                    _nativeSubscriptions.Remove(subscriptionId);
                    throw;
                }
            }
            finally
            {
                _nativeGate.Release();
            }
        }

        public async Task<bool> TryUnsubscribeNativeAsync(string subscriptionId, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(subscriptionId) ||
                (!subscriptionId.StartsWith(NativeSubscriptionPrefix, StringComparison.OrdinalIgnoreCase) &&
                 !subscriptionId.StartsWith(AnySubscriptionPrefix, StringComparison.OrdinalIgnoreCase)))
                return false;

            await _nativeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (!_nativeSubscriptions.TryGetValue(subscriptionId, out var registration)) return true;
                _nativeSubscriptions.Remove(subscriptionId);
                await DeleteNativeNotificationHandlesAsync(GetClientSnapshot(), cancellationToken, registration).ConfigureAwait(false);
                Logger.Info("ADS native subscription stopped | Id=" + subscriptionId);
                return true;
            }
            finally
            {
                _nativeGate.Release();
            }
        }

        /// <summary>为结构体等任意 ADS 类型创建原生通知。返回值可传给 UnsubscribeAnyAsync。</summary>
        public async Task<string> SubscribeAnyAsync(
            string variableName,
            Type valueType,
            TimeSpan interval,
            EventHandler<AdsValueNotificationEventArgs> handler,
            bool reportOnChangeOnly = true,
            int[] args = null,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            var address = _parser.ParseTyped(variableName);
            if (valueType == null) throw new ArgumentNullException(nameof(valueType));
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (interval <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(interval));
            var registrationId = AnySubscriptionPrefix + Guid.NewGuid().ToString("N");
            var registration = NativeSubscriptionRegistration.ForAny(
                registrationId,
                address.Normalized,
                valueType,
                CopyArguments(args),
                interval,
                reportOnChangeOnly,
                handler);

            await _nativeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                _nativeSubscriptions.Add(registrationId, registration);
                try
                {
                    await InstallNativeSubscriptionAsync(registration, cancellationToken).ConfigureAwait(false);
                    return registrationId;
                }
                catch
                {
                    _nativeSubscriptions.Remove(registrationId);
                    throw;
                }
            }
            finally
            {
                _nativeGate.Release();
            }
        }

        /// <summary>取消 SubscribeAnyAsync 创建的订阅。</summary>
        public Task UnsubscribeAnyAsync(string subscriptionId, CancellationToken cancellationToken = default(CancellationToken))
        {
            return UnsubscribeAsync(subscriptionId, cancellationToken);
        }

        private void ValidateSubscriptionRequest(SubscriptionRequest request, EventHandler<SubscriptionEvent> handler)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (!string.Equals(DeviceId, request.DeviceId, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Subscription device ID does not match the client device ID.", nameof(request));
            if (request.Items == null || request.Items.Count == 0)
                throw new ArgumentException("Subscription must contain at least one read request.", nameof(request));
            foreach (var item in request.Items)
            {
                if (!string.Equals(DeviceId, item.DeviceId, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Subscription item device ID does not match the client device ID.", nameof(request));
                _parser.ParseTyped(item.Address);
                AdsTypeCodec.GetClrType(item.DataType);
                AdsTypeCodec.GetArguments(item.DataType, item.Length);
            }
        }

        private sealed class NativeSubscriptionRegistration
        {
            private NativeSubscriptionRegistration(string id, SubscriptionRequest request, EventHandler<SubscriptionEvent> handler,
                string anyVariableName, Type anyType, int[] anyArguments, TimeSpan interval, bool reportOnChangeOnly,
                EventHandler<AdsValueNotificationEventArgs> anyHandler)
            {
                Id = id;
                Request = request;
                Handler = handler;
                Interval = interval;
                ReportOnChangeOnly = reportOnChangeOnly;
                AnyHandler = anyHandler;
                Bindings = new List<NotificationBinding>();
                if (request != null)
                {
                    foreach (var item in request.Items)
                        Bindings.Add(new NotificationBinding(this, item, AdsTypeCodec.GetClrType(item.DataType), AdsTypeCodec.GetArguments(item.DataType, item.Length)));
                }
                else
                {
                    Bindings.Add(new NotificationBinding(this, anyVariableName, anyType, anyArguments));
                }
            }

            public static NativeSubscriptionRegistration ForShared(string id, SubscriptionRequest request, EventHandler<SubscriptionEvent> handler)
            {
                return new NativeSubscriptionRegistration(id, request, handler, null, null, null, request.Interval, request.ReportOnChangeOnly, null);
            }

            public static NativeSubscriptionRegistration ForAny(string id, string variableName, Type valueType, int[] arguments,
                TimeSpan interval, bool reportOnChangeOnly, EventHandler<AdsValueNotificationEventArgs> handler)
            {
                return new NativeSubscriptionRegistration(id, null, null, variableName, valueType, arguments, interval, reportOnChangeOnly, handler);
            }

            public string Id { get; private set; }
            public SubscriptionRequest Request { get; private set; }
            public EventHandler<SubscriptionEvent> Handler { get; private set; }
            public EventHandler<AdsValueNotificationEventArgs> AnyHandler { get; private set; }
            public TimeSpan Interval { get; private set; }
            public bool ReportOnChangeOnly { get; private set; }
            public List<NotificationBinding> Bindings { get; private set; }
        }

        private sealed class NotificationBinding
        {
            public NotificationBinding(NativeSubscriptionRegistration registration, ReadRequest request, Type valueType, int[] arguments)
            {
                Registration = registration;
                Request = request;
                VariableName = request.Address;
                ValueType = valueType;
                Arguments = arguments;
            }

            public NotificationBinding(NativeSubscriptionRegistration registration, string variableName, Type valueType, int[] arguments)
            {
                Registration = registration;
                VariableName = variableName;
                ValueType = valueType;
                Arguments = arguments;
            }

            public NativeSubscriptionRegistration Registration { get; private set; }
            public ReadRequest Request { get; private set; }
            public string VariableName { get; private set; }
            public Type ValueType { get; private set; }
            public int[] Arguments { get; set; }
            public uint Handle { get; set; }
            public EventHandler<AdsValueNotificationEventArgs> AnyHandler { get { return Registration.AnyHandler; } }
        }
    }
}
