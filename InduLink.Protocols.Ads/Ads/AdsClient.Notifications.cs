using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using TwinCAT.Ads;
using BeckhoffAdsClient = TwinCAT.Ads.AdsClient;

namespace InduLink.Protocols.Ads
{
    public sealed partial class AdsClient
    {
        private async Task InstallNativeSubscriptionAsync(NativeSubscriptionRegistration registration, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var client = GetConnectedClient();
            var installed = new List<NotificationBinding>();
            try
            {
                foreach (var binding in registration.Bindings)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var mode = registration.ReportOnChangeOnly ? AdsTransMode.OnChange : AdsTransMode.Cyclic;
                    var settings = new NotificationSettings(mode, ToAdsMilliseconds(registration.Interval), 0);
                    var arguments = binding.Arguments;
                    if (arguments == null && binding.ValueType == typeof(string))
                    {
                        var access = await ResolveAnyAccessOptionsAsync(client, binding.VariableName, binding.ValueType, null, cancellationToken).ConfigureAwait(false);
                        arguments = access.Arguments;
                        binding.Arguments = arguments;
                    }
                    var result = await client.AddDeviceNotificationExAsync(
                        binding.VariableName,
                        settings,
                        binding,
                        binding.ValueType,
                        arguments,
                        cancellationToken).ConfigureAwait(false);
                    EnsureSucceeded(result, "ADS add notification '" + binding.VariableName + "'");
                    binding.Handle = result.Handle;
                    lock (_notificationSync) { _notificationBindings[binding.Handle] = binding; }
                    installed.Add(binding);
                }
            }
            catch
            {
                foreach (var binding in installed)
                {
                    lock (_notificationSync) { _notificationBindings.Remove(binding.Handle); }
                    try { await client.DeleteDeviceNotificationAsync(binding.Handle, CancellationToken.None).ConfigureAwait(false); }
                    catch (Exception ex) { Logger.Warn("ADS notification cleanup failed: " + ex.Message); }
                    binding.Handle = 0;
                }
                throw;
            }
        }

        private async Task DeleteNativeNotificationHandlesAsync(
            BeckhoffAdsClient client,
            CancellationToken cancellationToken,
            NativeSubscriptionRegistration only = null)
        {
            var bindings = (only == null ? _nativeSubscriptions.Values.SelectMany(x => x.Bindings) : only.Bindings).ToList();
            foreach (var binding in bindings)
            {
                var handle = binding.Handle;
                if (handle == 0) continue;
                lock (_notificationSync) { _notificationBindings.Remove(handle); }
                binding.Handle = 0;
                if (client == null) continue;
                try { await client.DeleteDeviceNotificationAsync(handle, cancellationToken).ConfigureAwait(false); }
                catch (Exception ex) { Logger.Warn("ADS notification delete failed: " + ex.Message); }
            }
        }

        private void DeleteNativeNotificationHandles(BeckhoffAdsClient client)
        {
            var bindings = _nativeSubscriptions.Values.SelectMany(x => x.Bindings).ToList();
            foreach (var binding in bindings)
            {
                var handle = binding.Handle;
                if (handle == 0) continue;
                lock (_notificationSync) { _notificationBindings.Remove(handle); }
                binding.Handle = 0;
                if (client == null) continue;
                try { client.DeleteDeviceNotification(handle); }
                catch (Exception ex) { Logger.Warn("ADS notification delete failed: " + ex.Message); }
            }
        }

        private void OnAdsNotification(object sender, AdsNotificationExEventArgs eventArgs)
        {
            NotificationBinding binding;
            lock (_clientSync)
            {
                // 连接和句柄必须属于同一时刻，重连后驱动可能复用相同的通知编号。
                if (!ReferenceEquals(sender, _adsClient) || _transportLost != 0) return;
                lock (_notificationSync)
                {
                    if (!_notificationBindings.TryGetValue(eventArgs.Handle, out binding)) return;
                }
            }

            var timestamp = eventArgs.TimeStamp == default(DateTimeOffset) ? DateTimeOffset.UtcNow : eventArgs.TimeStamp;
            try
            {
                if (binding.AnyHandler != null)
                {
                    binding.AnyHandler(this, new AdsValueNotificationEventArgs(
                        binding.Registration.Id,
                        binding.VariableName,
                        eventArgs.Value,
                        timestamp));
                    return;
                }

                var request = binding.Request;
                binding.Registration.Handler(this, new SubscriptionEvent(
                    binding.Registration.Id,
                    new[] { new DataValue(request.Address, request.DataType, AdsTypeCodec.ConvertForRead(request.DataType, eventArgs.Value), null, QualityStatus.Good, timestamp, null) },
                    timestamp));
            }
            catch (Exception ex)
            {
                Logger.Error("ADS notification handler failed | Variable=" + binding.VariableName, ex);
            }
        }
    }
}
