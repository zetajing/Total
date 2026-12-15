using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Diagnostics;
using InduLink.Exceptions;
using InduLink.Runtime.Configuration;

namespace InduLink.Runtime
{
    /// <summary>表示 DeviceHost 管理的一台设备，并代理按点位名称的读写操作。</summary>
    public sealed partial class InduLinkHostedDevice : IDisposable, IAsyncDisposable
    {
        private readonly InduLinkDeviceConfig _config;
        private readonly Action<InduLinkDeviceStateChangedEventArgs> _stateChanged;
        private readonly Action<InduLinkDeviceValuesEventArgs> _valuesReceived;
        private readonly IInduLinkLogger _logger;
        private readonly SemaphoreSlim _lifecycleGate = new SemaphoreSlim(1, 1);
        private CancellationTokenSource _runCancellation;
        private Task _reconnectTask;
        private string _subscriptionId;
        private volatile DeviceSampleCache _samples;
        private string _lastError;
        private int _started;
        private int _disposed;
        private readonly object _stopSync = new object();
        private readonly TimeSpan _shutdownTimeout;
        private volatile bool _is_reconnect_paused;
        private readonly SemaphoreSlim _reconnect_slots;
        private readonly int _max_reconnect_multiplier;
        private Task _stopTask;
        private Task _disposeTask;

        internal InduLinkHostedDevice(
            InduLinkDeviceConfig config,
            InduLinkConfiguredClient device,
            Action<InduLinkDeviceStateChangedEventArgs> stateChanged,
            Action<InduLinkDeviceValuesEventArgs> valuesReceived,
            IInduLinkLogger logger,
            TimeSpan shutdownTimeout,
            SemaphoreSlim reconnect_slots,
            int max_multiplier)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            Device = device ?? throw new ArgumentNullException(nameof(device));
            _stateChanged = stateChanged ?? throw new ArgumentNullException(nameof(stateChanged));
            _valuesReceived = valuesReceived ?? throw new ArgumentNullException(nameof(valuesReceived));
            _logger = logger ?? NullInduLinkLogger.Instance;
            _shutdownTimeout = shutdownTimeout;
            _reconnect_slots = reconnect_slots;
            _max_reconnect_multiplier = max_multiplier;
            if (device.Client is IHostedReconnectClient managed)
                managed.UseHostReconnect();
        }

        /// <summary>获取 devices.json 中的设备配置。</summary>
        public InduLinkDeviceConfig Config { get { return _config; } }

        /// <summary>获取已加载点位表和协议客户端的设备运行时。</summary>
        public InduLinkConfiguredClient Device { get; private set; }

        /// <summary>获取最近一次连接或轮询错误。</summary>
        public string LastError { get { return _lastError; } }

        /// <summary>获取底层客户端的健康快照。</summary>
        public HealthSnapshot Health { get { return Device.Client.GetHealth(); } }

        /// <summary>获取该设备是否已由主机启动。</summary>
        public bool IsStarted { get { return Volatile.Read(ref _started) != 0; } }

        /// <summary>只取本次连接的有效样本，不发起通信。变化订阅长时间无新样本会过期。</summary>
        public bool TryGetFresh<TValue>(string name, TimeSpan max_age, out TValue value)
        {
            value = default;
            var samples = _samples;
            if (samples == null || !IsStarted || !Device.Client.IsConnected) return false;
            if (!samples.TryGetFresh(name, max_age, out value)) return false;
            // 复制数组时可能已经断线或切换订阅，返回前重新核对连接归属。
            if (ReferenceEquals(samples, _samples) && IsStarted && Device.Client.IsConnected)
                return true;
            value = default;
            return false;
        }

        /// <summary>优先使用有效样本，未命中时同一连接的同一点位只刷新一次。</summary>
        public async Task<TValue> ReadCachedOrRefreshAsync<TValue>(
            string name, TimeSpan max_age, CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();
            if (max_age <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(max_age));
            var tag = Device.Tags.Get(name);
            var samples = _samples;
            if (samples == null || !IsStarted || !Device.Client.IsConnected)
                throw new InduLinkConnectionException("设备未连接或订阅未就绪。");

            var value = await samples.ReadOrRefreshAsync<TValue>(Device, tag, max_age, token)
                .ConfigureAwait(false);
            if (!ReferenceEquals(_samples, samples) || !IsStarted || !Device.Client.IsConnected)
                throw new InduLinkConnectionException("刷新期间连接已切换。");
            return value;
        }

        /// <summary>按点位名称读取原始数据值。</summary>
        public Task<DataValue> ReadAsync(string tagName, CancellationToken cancellationToken = default)
        {
            return Device.ReadAsync(tagName, cancellationToken);
        }

        /// <summary>按点位名称读取强类型数据。</summary>
        public Task<T> ReadAsync<T>(string tagName, CancellationToken cancellationToken = default)
        {
            return Device.ReadAsync<T>(tagName, cancellationToken);
        }

        /// <summary>读取该设备点位表中的全部点位。</summary>
        public Task<InduLinkTagReadResult> ReadManyAsync(CancellationToken cancellationToken = default)
        {
            return Device.ReadManyAsync(cancellationToken);
        }

        /// <summary>按业务名称读取至少两个点位；单个名称可用集合重载。</summary>
        public Task<InduLinkTagReadResult> ReadManyAsync(string firstTagName, string secondTagName, params string[] additionalTagNames)
        {
            return Device.ReadManyAsync(firstTagName, secondTagName, additionalTagNames);
        }

        /// <summary>按业务名称读取指定点位，并允许取消本次读取。</summary>
        public Task<InduLinkTagReadResult> ReadManyAsync(
            IReadOnlyCollection<string> tagNames,
            CancellationToken cancellationToken)
        {
            return Device.ReadManyAsync(tagNames, cancellationToken);
        }

        /// <summary>按点位名称写入一个值。</summary>
        public Task WriteAsync(string tagName, object value, CancellationToken cancellationToken = default)
        {
            return Device.WriteAsync(tagName, value, cancellationToken);
        }

        /// <summary>按点位名称批量写入值。</summary>
        public Task WriteManyAsync(IReadOnlyDictionary<string, object> values, CancellationToken cancellationToken = default)
        {
            return Device.WriteManyAsync(values, cancellationToken);
        }

        internal async Task StartAsync(CancellationToken cancellationToken)
        {
            if (Volatile.Read(ref _disposed) != 0) throw new ObjectDisposedException(nameof(InduLinkHostedDevice));
            if (Interlocked.CompareExchange(ref _started, 1, 0) != 0)
            {
                return;
            }

            _is_reconnect_paused = false;
            var runCancellation = new CancellationTokenSource();
            _runCancellation = runCancellation;
            try
            {
                await ConnectAndSubscribeAsync(false, cancellationToken).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                _reconnectTask = Task.Run(() => ReconnectLoopAsync(runCancellation.Token));
            }
            catch
            {
                runCancellation.Cancel();
                if (await CleanupFailedStartAsync().ConfigureAwait(false))
                {
                    _reconnectTask = null;
                    _runCancellation = null;
                    runCancellation.Dispose();
                    Interlocked.Exchange(ref _started, 0);
                }
                throw;
            }
        }

        internal async Task StopAsync(CancellationToken cancellationToken)
        {
            await GetStopTask().WaitAsync(cancellationToken).ConfigureAwait(false);
        }

        private Task GetStopTask()
        {
            lock (_stopSync)
            {
                if (_stopTask != null && !_stopTask.IsCompleted) return _stopTask;
                if (Volatile.Read(ref _started) == 0) return Task.CompletedTask;
                if (_stopTask == null || _stopTask.IsCompleted)
                    _stopTask = Task.Run(StopCoreAsync);
                return _stopTask;
            }
        }

        private async Task StopCoreAsync()
        {
            if (Volatile.Read(ref _started) == 0)
            {
                return;
            }

            var runCancellation = _runCancellation;
            if (runCancellation != null)
            {
                runCancellation.Cancel();
            }

            var reconnectTask = _reconnectTask;
            if (reconnectTask != null)
            {
                try
                {
                    await reconnectTask.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                    when (runCancellation?.IsCancellationRequested == true)
                {
                    // 正常停止时仍要继续释放订阅和连接。
                    _logger.Trace("Reconnect loop stopped: " + Device.DeviceName);
                }
            }

            await _lifecycleGate.WaitAsync().ConfigureAwait(false);
            try
            {
                await StopSubscriptionAsync(CancellationToken.None).ConfigureAwait(false);
                if (Device.Client.IsConnected)
                {
                    await Device.DisconnectAsync(CancellationToken.None).ConfigureAwait(false);
                }

                _lastError = null;
                Interlocked.Exchange(ref _started, 0);
                RaiseStateChanged();
            }
            finally
            {
                _lifecycleGate.Release();
            }

            _reconnectTask = null;
            _runCancellation = null;
            if (runCancellation != null) runCancellation.Dispose();
        }

        /// <summary>停止后台任务并释放底层协议客户端。</summary>
        public void Dispose()
        {
            DisposeAsync().AsTask().GetAwaiter().GetResult();
        }

        /// <summary>异步停止后台任务并释放底层协议客户端。</summary>
        public async ValueTask DisposeAsync()
        {
            try { await DisposeFullyAsync().WaitAsync(_shutdownTimeout).ConfigureAwait(false); }
            catch (TimeoutException ex) { _logger.Error("Hosted device disposal deferred until active tasks finish.", ex); }
        }

        internal Task DisposeFullyAsync()
        {
            lock (_stopSync)
            {
                if (_disposeTask != null) return _disposeTask;
                Interlocked.Exchange(ref _disposed, 1);
                CloseStreams();
                return _disposeTask = Task.Run(DisposeCoreAsync);
            }
        }

        private async Task DisposeCoreAsync()
        {
            try
            {
                await GetStopTask().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.Error("Hosted device stop during disposal failed.", ex);
            }
            finally
            {
                try { await Device.DisposeAsync().ConfigureAwait(false); }
                finally { _lifecycleGate.Dispose(); }
            }
        }

        internal void PauseReconnect()
        {
            _is_reconnect_paused = true;
        }

        private async Task<bool> ReconnectAsync(CancellationToken token)
        {
            // 等待名额时不持有设备生命周期锁，停止宿主可以直接取消排队。
            await _reconnect_slots.WaitAsync(token).ConfigureAwait(false);
            try
            {
                token.ThrowIfCancellationRequested();
                if (_is_reconnect_paused) return false;
                Interlocked.Increment(ref _reconnect_attempts);
                return await ConnectAndSubscribeAsync(true, token).ConfigureAwait(false);
            }
            finally
            {
                _reconnect_slots.Release();
            }
        }

        private async Task ReconnectLoopAsync(CancellationToken cancellationToken)
        {
            var interval_ms = _config.Runtime.ReconnectDelayMilliseconds;
            var delay_ms = interval_ms;
            while (!cancellationToken.IsCancellationRequested)
            {
                var is_healthy = false;
                try
                {
                    await Task.Delay(delay_ms, cancellationToken).ConfigureAwait(false);
                    if (!Device.Client.IsConnected ||
                        Health.Status == ConnectionStatus.Faulted ||
                        string.IsNullOrWhiteSpace(_subscriptionId))
                    {
                        is_healthy = await ReconnectAsync(cancellationToken).ConfigureAwait(false);
                    }
                    else is_healthy = true;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (OperationCanceledException ex)
                {
                    _lastError = ex.Message;
                    _logger.Error("Device reconnect operation was cancelled unexpectedly: " + Device.DeviceName, ex);
                    RaiseStateChanged();
                }
                catch (Exception ex)
                {
                    _lastError = ex.Message;
                    _logger.Error("Device reconnect loop failed: " + Device.DeviceName, ex);
                    RaiseStateChanged();
                }
                delay_ms = CalculateReconnectDelay(
                    interval_ms, delay_ms, _max_reconnect_multiplier, is_healthy);
            }
        }

        internal static int CalculateReconnectDelay(
            int interval_ms, int previous_ms, int max_multiplier, bool is_healthy)
        {
            if (is_healthy) return interval_ms;

            // 用长整型计算上限，避免配置较大时溢出成负数或无限等待。
            const long BACKOFF_FACTOR = 2;
            var limit_ms = Math.Min(int.MaxValue, (long)interval_ms * max_multiplier);
            return (int)Math.Min(limit_ms, previous_ms * BACKOFF_FACTOR);
        }

        private async Task<bool> ConnectAndSubscribeAsync(
            bool reconnecting, CancellationToken cancellationToken)
        {
            await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await RestoreDeviceAsync(reconnecting, cancellationToken).ConfigureAwait(false);
                _lastError = null;
                RaiseStateChanged();
                return true;
            }
            catch (OperationCanceledException)
            {
                _samples = null;
                throw;
            }
            catch (Exception error)
            {
                _lastError = error.Message;
                _samples = null;
                _logger.Error("Device connect failed: " + Device.DeviceName, error);
                RaiseStateChanged();
                return false;
            }
            finally
            {
                _lifecycleGate.Release();
            }
        }

        private async Task RestoreDeviceAsync(bool is_reconnecting, CancellationToken token)
        {
            _is_reconnecting = is_reconnecting;
            _is_connecting = !is_reconnecting;
            try
            {
                if (is_reconnecting)
                {
                    await StopSubscriptionAsync(token).ConfigureAwait(false);
                    if (Device.Client.IsConnected)
                        await Device.DisconnectAsync(token).ConfigureAwait(false);
                }

                if (!Device.Client.IsConnected)
                {
                    RaiseStateChanged();
                    await Device.ConnectAsync(token).ConfigureAwait(false);
                }

                if (string.IsNullOrWhiteSpace(_subscriptionId))
                    await SubscribeDeviceAsync(token).ConfigureAwait(false);
            }
            finally
            {
                // 结果通知前先清除过渡状态，否则事件处理器会读取到上一阶段。
                _is_connecting = false;
                _is_reconnecting = false;
            }
        }

        private async Task SubscribeDeviceAsync(CancellationToken token)
        {
            var request = new SubscriptionRequest(
                Device.DeviceName + ".devicehost",
                Device.Client.DeviceId,
                CreateReadRequests(),
                TimeSpan.FromMilliseconds(_config.Runtime.PollingIntervalMilliseconds),
                _config.Runtime.ReportOnChangeOnly);
            var samples = new DeviceSampleCache(
                Device.Client.Kind, Device.Tags.Tags, lifetime: _runCancellation.Token);
            _samples = samples;
            _subscriptionId = await Device.Client.SubscribeAsync(
                request, (_, args) => OnSubscriptionReceived(samples, args), token)
                .ConfigureAwait(false);
        }

        private async Task StopSubscriptionAsync(CancellationToken cancellationToken)
        {
            // 旧订阅退出期间的迟到回调不能恢复上一连接的缓存。
            _samples = null;
            if (string.IsNullOrWhiteSpace(_subscriptionId))
            {
                return;
            }

            var subscriptionId = _subscriptionId;
            await Device.Client.UnsubscribeAsync(subscriptionId, cancellationToken).ConfigureAwait(false);
            if (string.Equals(_subscriptionId, subscriptionId, StringComparison.Ordinal))
                _subscriptionId = null;
        }

        private async Task<bool> CleanupFailedStartAsync()
        {
            var succeeded = true;
            await _lifecycleGate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
            try
            {
                try { await StopSubscriptionAsync(CancellationToken.None).ConfigureAwait(false); }
                catch (Exception ex)
                {
                    succeeded = false;
                    _logger.Error("Device failed-start subscription cleanup failed: " + Device.DeviceName, ex);
                }

                if (Device.Client.IsConnected)
                {
                    try { await Device.DisconnectAsync(CancellationToken.None).ConfigureAwait(false); }
                    catch (Exception ex)
                    {
                        succeeded = false;
                        _logger.Error("Device failed-start disconnect failed: " + Device.DeviceName, ex);
                    }
                }
            }
            finally
            {
                _lifecycleGate.Release();
            }
            return succeeded;
        }

        private IReadOnlyCollection<ReadRequest> CreateReadRequests()
        {
            var requests = new List<ReadRequest>();
            foreach (var tag in Device.Tags.Tags)
            {
                requests.Add(new ReadRequest(Device.Client.DeviceId, tag.Address, tag.DataType, tag.Length));
            }

            return requests;
        }

        private void OnSubscriptionReceived(DeviceSampleCache samples, SubscriptionEvent args)
        {
            if (!ReferenceEquals(_samples, samples)) return;
            try
            {
                var tags = MatchTags(args.Values);
                samples.Update(args.Values);
                if (!ReferenceEquals(_samples, samples)) return;
                var batch = new InduLinkDeviceValuesEventArgs(
                    Device.DeviceName, tags, args.Values, args.Timestamp);
                PublishToStreams(batch);
                _valuesReceived(batch);
            }
            catch (Exception ex)
            {
                _logger.Error("Device values event handler failed: " + Device.DeviceName, ex);
            }
        }

        private IReadOnlyList<InduLinkTag> MatchTags(IReadOnlyList<DataValue> values)
        {
            var tags = Device.Tags.Tags;
            // 整表轮询通常已按点表排序。原生通知和乱序批次必须根据地址重新匹配。
            if (tags.Count == values.Count)
            {
                int index = 0;
                while (index < tags.Count && tags[index].Address == values[index].Address)
                    index++;
                if (index == tags.Count) return tags;
            }

            var matched = new InduLinkTag[values.Count];
            for (int i = 0; i < values.Count; i++)
                matched[i] = Device.Tags.GetByAddress(values[i].Address);
            return matched;
        }

        private void RaiseStateChanged()
        {
            _stateChanged(new InduLinkDeviceStateChangedEventArgs(Device.DeviceName, Health, _lastError));
        }
    }

    /// <summary>提供托管设备状态变化时的健康快照和错误信息。</summary>
    public sealed class InduLinkDeviceStateChangedEventArgs : EventArgs
    {
        /// <summary>创建设备状态变化事件。</summary>
        public InduLinkDeviceStateChangedEventArgs(string deviceName, HealthSnapshot health, string errorMessage)
        {
            DeviceName = deviceName;
            Health = health;
            ErrorMessage = errorMessage;
        }

        /// <summary>获取设备名称。</summary>
        public string DeviceName { get; private set; }

        /// <summary>获取最新健康快照。</summary>
        public HealthSnapshot Health { get; private set; }

        /// <summary>获取最近一次连接或轮询错误。</summary>
        public string ErrorMessage { get; private set; }
    }

    /// <summary>提供托管设备一轮批量读取的点位和数据值。</summary>
    public sealed class InduLinkDeviceValuesEventArgs : EventArgs
    {
        /// <summary>创建设备批量读取事件。</summary>
        public InduLinkDeviceValuesEventArgs(string deviceName, IReadOnlyList<InduLinkTag> tags, IReadOnlyList<DataValue> values, DateTimeOffset timestamp)
        {
            DeviceName = deviceName;
            Tags = tags ?? throw new ArgumentNullException(nameof(tags));
            Values = values ?? throw new ArgumentNullException(nameof(values));
            Timestamp = timestamp;
        }

        /// <summary>获取设备名称。</summary>
        public string DeviceName { get; private set; }

        /// <summary>获取与 Values 索引对应的点位定义。</summary>
        public IReadOnlyList<InduLinkTag> Tags { get; private set; }

        /// <summary>获取本轮批量读取的数据值。</summary>
        public IReadOnlyList<DataValue> Values { get; private set; }

        /// <summary>获取本轮数据的接收时间。</summary>
        public DateTimeOffset Timestamp { get; private set; }
    }
}
