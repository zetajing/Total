using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Exceptions;
using TwinCAT;
using TwinCAT.Ads;
using BeckhoffAdsClient = TwinCAT.Ads.AdsClient;

namespace InduLink.Protocols.Ads
{
    public sealed partial class AdsClient
    {
        /// <summary>主动读取目标 PLC 的 ADS 状态，用于连接探测和诊断。</summary>
        public Task<AdsDeviceStateSnapshot> ReadDeviceStateAsync(CancellationToken cancellationToken = default(CancellationToken))
        {
            return ExecuteExclusiveAsync(async token =>
            {
                var client = GetConnectedClient();
                var result = await client.ReadStateAsync(token).ConfigureAwait(false);
                EnsureSucceeded(result, "ADS ReadState");
                var state = new AdsDeviceStateSnapshot(
                    result.State.AdsState.ToString(),
                    result.State.DeviceState,
                    result.TimeStamp == default(DateTimeOffset) ? DateTimeOffset.UtcNow : result.TimeStamp);
                lock (_clientSync) { _deviceState = state; }
                return state;
            }, cancellationToken);
        }

        protected override async Task ConnectCoreAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var existing = GetClientSnapshot();
            if (existing != null && existing.IsConnected && Volatile.Read(ref _transportLost) == 0) return;

            BeckhoffAdsClient client = null;
            try
            {
                var settings = _options.SynchronizeNotifications
                    ? AdsClientSettings.CompatibilityDefault
                    : AdsClientSettings.Default;
                settings.Timeout = _options.ConnectTimeoutMilliseconds;
                client = new BeckhoffAdsClient(settings);
                client.Timeout = _options.ConnectTimeoutMilliseconds;
                client.ConnectionStateChanged += _connectionStateHandler;
                client.AdsNotificationEx += _notificationHandler;

                if (string.IsNullOrWhiteSpace(_options.AmsNetId))
                    await client.ConnectAsync(_options.Port, cancellationToken).ConfigureAwait(false);
                else
                    await client.ConnectAsync(new AmsNetId(_options.AmsNetId), _options.Port, cancellationToken).ConfigureAwait(false);

                cancellationToken.ThrowIfCancellationRequested();
                if (_options.ValidateTargetStateOnConnect)
                {
                    var stateResult = await client.ReadStateAsync(cancellationToken).ConfigureAwait(false);
                    EnsureSucceeded(stateResult, "ADS target state probe");
                    lock (_clientSync)
                    {
                        _deviceState = new AdsDeviceStateSnapshot(
                            stateResult.State.AdsState.ToString(),
                            stateResult.State.DeviceState,
                            stateResult.TimeStamp == default(DateTimeOffset) ? DateTimeOffset.UtcNow : stateResult.TimeStamp);
                    }
                }

                client.Timeout = _options.OperationTimeoutMilliseconds;
                var previousClient = GetClientSnapshot();
                if (previousClient != null && !ReferenceEquals(previousClient, client))
                    await CloseClientAsync(previousClient, CancellationToken.None).ConfigureAwait(false);

                lock (_clientSync)
                {
                    _adsClient = client;
                    _transportLost = 0;
                }
                client = null;

                await _nativeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    foreach (var registration in _nativeSubscriptions.Values.ToList())
                    {
                        try { await InstallNativeSubscriptionAsync(registration, cancellationToken).ConfigureAwait(false); }
                        catch (OperationCanceledException) { throw; }
                        catch (Exception ex)
                        {
                            Logger.Warn("ADS subscription restore failed | Id=" + registration.Id + " | " + ex.Message);
                        }
                    }
                }
                finally
                {
                    _nativeGate.Release();
                }
            }
            catch (OperationCanceledException)
            {
                await CloseClientAsync(client ?? GetClientSnapshot(), CancellationToken.None).ConfigureAwait(false);
                throw;
            }
            catch (Exception ex)
            {
                await CloseClientAsync(client ?? GetClientSnapshot(), CancellationToken.None).ConfigureAwait(false);
                throw new InduLinkConnectionException("Failed to connect TwinCAT ADS endpoint.", ex);
            }
        }

        protected override async Task DisconnectCoreAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await _nativeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var client = GetClientSnapshot();
                await DeleteNativeNotificationHandlesAsync(client, cancellationToken).ConfigureAwait(false);
                await CloseClientAsync(client, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _nativeGate.Release();
            }
        }

        protected override void DisposeCore()
        {
            _nativeGate.Wait();
            try
            {
                var client = GetClientSnapshot();
                DeleteNativeNotificationHandles(client);
                _nativeSubscriptions.Clear();
                lock (_notificationSync) { _notificationBindings.Clear(); }
                CloseClient(client);
            }
            finally
            {
                _nativeGate.Release();
                _nativeGate.Dispose();
            }
        }

        private void OnConnectionStateChanged(object sender, ConnectionStateChangedEventArgs eventArgs)
        {
            var connected = eventArgs.NewState == ConnectionState.Connected;
            lock (_clientSync)
            {
                // Ignore events from a retired client. A transport Connected event does not
                // restore logical subscriptions; only ConnectCoreAsync can clear the loss.
                if (!ReferenceEquals(sender, _adsClient)) return;
                if (!connected)
                {
                    _transportLost = 1;
                    lock (_notificationSync) { _notificationBindings.Clear(); }
                }
            }
            if (!connected)
            {
                var detail = eventArgs.Exception == null ? string.Empty : " | " + eventArgs.Exception.Message;
                Logger.Warn("ADS connection state changed to " + eventArgs.NewState + detail);
            }
        }

        private async Task<uint> GetVariableHandleAsync(BeckhoffAdsClient client, string address, CancellationToken cancellationToken)
        {
            lock (_handleSync)
            {
                if (_variableHandles.TryGetValue(address, out var cached)) return cached;
            }

            var result = await client.CreateVariableHandleAsync(address, cancellationToken).ConfigureAwait(false);
            EnsureSucceeded(result, "ADS create handle '" + address + "'");
            uint existing;
            lock (_handleSync)
            {
                if (!_variableHandles.TryGetValue(address, out existing))
                {
                    _variableHandles[address] = result.Handle;
                    return result.Handle;
                }
            }

            // 释放重复句柄会调用驱动，不能占用保护整个缓存的锁。
            ReleaseHandle(client, result.Handle);
            return existing;
        }

        private void ReleaseHandle(BeckhoffAdsClient client, uint handle)
        {
            try
            {
                client.DeleteVariableHandle(handle);
            }
            catch (Exception error)
            {
                Logger.Warn($"ADS 释放句柄 {handle} 失败，{error.Message}");
            }
        }

        private async Task CloseClientAsync(BeckhoffAdsClient client, CancellationToken cancellationToken)
        {
            if (client == null) return;
            await DeleteVariableHandlesAsync(client, cancellationToken).ConfigureAwait(false);
            try
            {
                if (client.IsConnected) await client.DisconnectAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) { Logger.Warn("ADS client disconnect failed: " + ex.Message); }
            finally
            {
                DetachAndDisposeClient(client);
            }
        }

        private async Task DeleteVariableHandlesAsync(BeckhoffAdsClient client, CancellationToken cancellationToken)
        {
            KeyValuePair<string, uint>[] handles;
            lock (_handleSync)
            {
                handles = _variableHandles.ToArray();
                _variableHandles.Clear();
            }

            foreach (var item in handles)
            {
                try { await client.DeleteVariableHandleAsync(item.Value, cancellationToken).ConfigureAwait(false); }
                catch (Exception ex) { Logger.Warn("ADS variable handle cleanup failed | Address=" + item.Key + " | " + ex.Message); }
            }
        }

        private void CloseClient(BeckhoffAdsClient client)
        {
            if (client == null) return;
            KeyValuePair<string, uint>[] handles;
            lock (_handleSync)
            {
                handles = _variableHandles.ToArray();
                _variableHandles.Clear();
            }
            foreach (var item in handles)
            {
                ReleaseHandle(client, item.Value);
            }
            try { if (client.IsConnected) client.Disconnect(); } catch (Exception ex) { Logger.Warn("ADS client disconnect failed: " + ex.Message); }
            DetachAndDisposeClient(client);
        }

        private void DetachAndDisposeClient(BeckhoffAdsClient client)
        {
            lock (_clientSync)
            {
                if (ReferenceEquals(_adsClient, client))
                {
                    _adsClient = null;
                    _transportLost = 1;
                }
            }
            try { client.ConnectionStateChanged -= _connectionStateHandler; }
            catch (Exception error) { Logger.Warn("ADS 解除连接事件失败，" + error.Message); }
            try { client.AdsNotificationEx -= _notificationHandler; }
            catch (Exception error) { Logger.Warn("ADS 解除通知失败，" + error.Message); }
            try { client.Dispose(); } catch (Exception ex) { Logger.Warn("ADS client dispose failed: " + ex.Message); }
        }

        private BeckhoffAdsClient GetConnectedClient()
        {
            var client = GetClientSnapshot();
            if (client == null || !client.IsConnected || Volatile.Read(ref _transportLost) != 0)
                throw new InduLinkConnectionException("TwinCAT ADS client is not connected.");
            return client;
        }

        private BeckhoffAdsClient GetClientSnapshot()
        {
            lock (_clientSync) { return _adsClient; }
        }
    }
}
