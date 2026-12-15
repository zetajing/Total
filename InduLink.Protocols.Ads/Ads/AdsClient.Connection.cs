using System;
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
            if (IsConnected) return;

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

                var state = await OpenTransportAsync(client, cancellationToken)
                    .ConfigureAwait(false);
                client.Timeout = _options.OperationTimeoutMilliseconds;
                await ActivateConnectionAsync(client, state, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                await CloseClientAsync(client, CancellationToken.None).ConfigureAwait(false);
                throw;
            }
            catch (Exception error)
            {
                await CloseClientAsync(client, CancellationToken.None).ConfigureAwait(false);
                throw new InduLinkConnectionException("ADS 连接或恢复订阅失败。", error);
            }
        }

        private async Task<AdsDeviceStateSnapshot> OpenTransportAsync(
            BeckhoffAdsClient client, CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(_options.AmsNetId))
                await client.ConnectAsync(_options.Port, token).ConfigureAwait(false);
            else
                await client.ConnectAsync(new AmsNetId(_options.AmsNetId), _options.Port, token)
                    .ConfigureAwait(false);

            token.ThrowIfCancellationRequested();
            if (!_options.ValidateTargetStateOnConnect) return null;

            var result = await client.ReadStateAsync(token).ConfigureAwait(false);
            EnsureSucceeded(result, "ADS target state probe");
            return new AdsDeviceStateSnapshot(
                result.State.AdsState.ToString(), result.State.DeviceState,
                result.TimeStamp == default ? DateTimeOffset.UtcNow : result.TimeStamp);
        }

        internal async Task ActivateConnectionAsync(
            BeckhoffAdsClient client, AdsDeviceStateSnapshot state, CancellationToken token)
        {
            // 切换和恢复必须串行，避免并发新增订阅被重复安装。
            await _nativeGate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                var previous = GetClientSnapshot();
                if (previous != null)
                {
                    // 旧连接失效后只能丢弃旧编号，不能交给新连接删除。
                    DeleteNativeNotificationHandles(null);
                    await CloseClientAsync(previous, CancellationToken.None).ConfigureAwait(false);
                }

                lock (_clientSync)
                {
                    _handle_cache.Attach(client);
                    _is_restoring = true;
                    _adsClient = client;
                    _transportLost = 0;
                }
                await RestoreNotificationsAsync(client, state, token).ConfigureAwait(false);
            }
            finally
            {
                _nativeGate.Release();
            }
        }

        private async Task RestoreNotificationsAsync(
            BeckhoffAdsClient client, AdsDeviceStateSnapshot state, CancellationToken token)
        {
            try
            {
                foreach (var registration in _nativeSubscriptions.Values)
                {
                    await InstallNativeSubscriptionAsync(registration, token)
                        .ConfigureAwait(false);
                }

                token.ThrowIfCancellationRequested();
                lock (_clientSync)
                {
                    GetConnectedClient();
                    if (state != null) _deviceState = state;
                    _is_restoring = false;
                }
            }
            catch
            {
                // 保留逻辑订阅供下次重连，撤销本轮成功安装的通知。
                lock (_clientSync)
                {
                    _transportLost = 1;
                    _is_restoring = false;
                }
                await DeleteNativeNotificationHandlesAsync(client, CancellationToken.None)
                    .ConfigureAwait(false);
                throw;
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

        private async Task<uint> GetVariableHandleAsync(
            BeckhoffAdsClient client, string address, CancellationToken cancellation_token)
        {
            if (_handle_cache.TryGet(client, address, out var cached)) return cached;

            var result = await client.CreateVariableHandleAsync(address, cancellation_token)
                .ConfigureAwait(false);
            EnsureSucceeded(result, "ADS create handle '" + address + "'");
            if (_handle_cache.TryAdd(client, address, result.Handle)) return result.Handle;

            // 释放重复或迟到的句柄需要调用驱动，不能占用缓存锁。
            ReleaseHandle(client, result.Handle);
            if (_handle_cache.TryGet(client, address, out cached)) return cached;
            throw new InduLinkConnectionException("ADS 创建句柄时连接已关闭。");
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
            try
            {
                await DeleteVariableHandlesAsync(client, cancellationToken).ConfigureAwait(false);
                if (client.IsConnected)
                    await client.DisconnectAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) { Logger.Warn("ADS client disconnect failed: " + ex.Message); }
            finally
            {
                DetachAndDisposeClient(client);
            }
        }

        private async Task DeleteVariableHandlesAsync(BeckhoffAdsClient client, CancellationToken cancellationToken)
        {
            var handles = _handle_cache.Detach(client);
            foreach (var item in handles)
            {
                try
                {
                    await client.DeleteVariableHandleAsync(item.Value, cancellationToken)
                        .ConfigureAwait(false);
                }
                catch (Exception error)
                {
                    // 单个句柄可能已经失效，仍需释放其余句柄。
                    Logger.Warn($"ADS variable handle cleanup failed | Address={item.Key} | " +
                        error.Message);
                }
            }
        }

        private void CloseClient(BeckhoffAdsClient client)
        {
            if (client == null) return;
            try
            {
                var handles = _handle_cache.Detach(client);
                foreach (var item in handles)
                    ReleaseHandle(client, item.Value);

                if (client.IsConnected) client.Disconnect();
            }
            catch (Exception error)
            {
                Logger.Warn("ADS client disconnect failed: " + error.Message);
            }
            finally
            {
                // 同步超时清理和异步断开都必须解绑事件。
                DetachAndDisposeClient(client);
            }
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
            try { client.Dispose(); }
            catch (Exception error) { Logger.Warn("ADS client dispose failed: " + error.Message); }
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
