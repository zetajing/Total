using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Runtime.Configuration;
using InduLink.Diagnostics;

namespace InduLink.Runtime
{
    public sealed class InduLinkDeviceHostOptions
    {
        /// <summary>首次连接的最大并发设备数，设为 1 可按配置顺序启动。</summary>
        public int MaxConcurrentStarts { get; set; } = 4;

        private const int DEFAULT_RECONNECT_LIMIT = 4;

        /// <summary>同一宿主同时恢复连接和订阅的设备上限，避免网络恢复时集中请求。</summary>
        public int MaxConcurrentReconnects { get; set; } = DEFAULT_RECONNECT_LIMIT;

        /// <summary>一次主机停止或释放调用的总等待预算；未退出任务继续受跟踪。</summary>
        public TimeSpan ShutdownTimeout { get; set; } = TimeSpan.FromSeconds(10);
    }

    /// <summary>承载多个配置化设备的运行时，负责启动、轮询、状态通知和断线重连。</summary>
    public sealed class InduLinkDeviceHost : IDisposable, IAsyncDisposable
    {
        private readonly Dictionary<string, InduLinkHostedDevice> _devices = new Dictionary<string, InduLinkHostedDevice>(StringComparer.OrdinalIgnoreCase);
        private readonly IInduLinkLogger _logger;
        private readonly SemaphoreSlim _lifecycleGate = new SemaphoreSlim(1, 1);
        private readonly int _start_limit;
        private readonly object _startup_sync = new();
        private CancellationTokenSource _startup;
        private Task _cancel_start = Task.CompletedTask;
        private int _started;
        private Task _stop_task = Task.CompletedTask;
        private int _disposed;
        private readonly TimeSpan _shutdownTimeout;
        private readonly SemaphoreSlim _reconnect_slots;
        private readonly object _dispose_sync = new();
        private Task _dispose_task;

        /// <summary>使用已解析配置创建设备主机，clientFactory 可用于自定义协议客户端或测试。</summary>
        public InduLinkDeviceHost(
            InduLinkSdkConfig config,
            string configDirectory,
            Func<InduLinkDeviceConfig, IInduLinkClient> clientFactory,
            IInduLinkLogger logger = null,
            InduLinkDeviceHostOptions options = null)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (string.IsNullOrWhiteSpace(configDirectory)) throw new ArgumentException("Config directory cannot be null or empty.", nameof(configDirectory));
            if (clientFactory == null) throw new ArgumentNullException(nameof(clientFactory));

            _logger = logger ?? NullInduLinkLogger.Instance;
            options ??= new InduLinkDeviceHostOptions();
            _start_limit = options.MaxConcurrentStarts;
            if (_start_limit <= 0)
                throw new ArgumentOutOfRangeException(nameof(options.MaxConcurrentStarts));
            var limit = options.MaxConcurrentReconnects;
            if (limit <= 0)
                throw new ArgumentOutOfRangeException(nameof(options.MaxConcurrentReconnects));
            _shutdownTimeout = options.ShutdownTimeout;
            if (_shutdownTimeout <= TimeSpan.Zero || _shutdownTimeout.TotalMilliseconds > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(options), "ShutdownTimeout must be positive and fit the cancellation timer.");
            if (config.Devices == null)
            {
                throw new InvalidOperationException("Device configuration collection cannot be null.");
            }

            _reconnect_slots = new SemaphoreSlim(limit, limit);
            try
            {
                foreach (var deviceConfig in config.Devices)
                {
                    if (deviceConfig == null || !deviceConfig.Enabled)
                    {
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(deviceConfig.Name))
                    {
                        throw new InvalidOperationException("Enabled device name cannot be null or empty.");
                    }

                    if (_devices.ContainsKey(deviceConfig.Name))
                    {
                        throw new InvalidOperationException("Duplicate enabled device name: " + deviceConfig.Name);
                    }

                    if (deviceConfig.Runtime == null || deviceConfig.Runtime.PollingIntervalMilliseconds <= 0)
                    {
                        throw new InvalidOperationException("pollingIntervalMilliseconds must be greater than zero for device: " + deviceConfig.Name);
                    }

                    if (deviceConfig.Runtime.ReconnectDelayMilliseconds <= 0)
                    {
                        throw new InvalidOperationException("reconnectDelayMilliseconds must be greater than zero for device: " + deviceConfig.Name);
                    }

                    InduLinkConfiguredClient configuredClient = null;
                    try
                    {
                        var tags = TagTable.Load(deviceConfig.ResolvePointsFile(configDirectory), ProtocolAddressComparer.ForProtocol(deviceConfig.Protocol));
                        configuredClient = new InduLinkConfiguredClient(deviceConfig.Name, clientFactory(deviceConfig), tags);
                        var hostedDevice = new InduLinkHostedDevice(
                            deviceConfig,
                            configuredClient,
                            RaiseStateChanged,
                            RaiseValuesReceived,
                            _logger,
                            _shutdownTimeout,
                            _reconnect_slots);
                        _devices.Add(deviceConfig.Name, hostedDevice);
                        configuredClient = null;
                    }
                    finally
                    {
                        if (configuredClient != null) configuredClient.Dispose();
                    }
                }
            }
            catch
            {
                foreach (var device in _devices.Values) device.Dispose();
                _devices.Clear();
                _reconnect_slots.Dispose();
                throw;
            }
        }

        /// <summary>获取所有已启用的托管设备。</summary>
        public IReadOnlyDictionary<string, InduLinkHostedDevice> Devices { get { return _devices; } }

        /// <summary>设备连接状态或错误变化时触发。</summary>
        public event EventHandler<InduLinkDeviceStateChangedEventArgs> DeviceStateChanged;

        /// <summary>设备轮询读取到一组点位时触发。</summary>
        public event EventHandler<InduLinkDeviceValuesEventArgs> ValuesReceived;

        /// <summary>启动全部已启用设备；单台设备连接失败不会阻止其他设备运行。</summary>
        public async Task StartAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                ThrowIfDisposed();
                // 超时只结束调用方等待。清理结束前不能启动第二组连接和订阅。
                if (!_stop_task.IsCompleted)
                    throw new InvalidOperationException("Device shutdown is still in progress.");
                if (_stop_task.IsFaulted || _stop_task.IsCanceled)
                    throw new InvalidOperationException("Retry StopAsync before restarting.");
                if (Volatile.Read(ref _started) != 0) return;

                using var startup = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                lock (_startup_sync)
                {
                    ThrowIfDisposed();
                    _startup = startup;
                }
                try
                {
                    // 独立设备并发首连，等待所有已开始的连接退出后才能回滚。
                    var options = new ParallelOptions
                    {
                        MaxDegreeOfParallelism = _start_limit,
                        CancellationToken = startup.Token
                    };
                    await Parallel.ForEachAsync(_devices.Values, options, async (device, token) =>
                    {
                        await device.StartAsync(token).ConfigureAwait(false);
                    }).ConfigureAwait(false);
                    startup.Token.ThrowIfCancellationRequested();
                    Volatile.Write(ref _started, 1);
                }
                catch
                {
                    PauseReconnects();
                    var pending = new List<Task<bool>>();
                    foreach (var device in _devices.Values)
                    {
                        if (device.IsStarted) pending.Add(RollbackDeviceAsync(device));
                    }
                    var failures = await Task.WhenAll(pending).ConfigureAwait(false);
                    Volatile.Write(ref _started, Array.Exists(failures, failed => failed) ? 1 : 0);
                    throw;
                }
                finally
                {
                    lock (_startup_sync) _startup = null;
                    try { await _cancel_start.ConfigureAwait(false); }
                    catch (Exception error) { _logger.Error("Startup cancellation callback failed.", error); }
                    _cancel_start = Task.CompletedTask;
                }
            }
            finally
            {
                _lifecycleGate.Release();
            }
        }

        private async Task<bool> RollbackDeviceAsync(InduLinkHostedDevice device)
        {
            try
            {
                await device.StopAsync(CancellationToken.None).ConfigureAwait(false);
                return false;
            }
            catch (Exception error)
            {
                _logger.Error("Device start rollback failed: " + device.Device.DeviceName, error);
                return true;
            }
        }

        private void CancelStartup()
        {
            // 先通知首连取消，再等待生命周期锁。取消回调由启动任务跟踪。
            lock (_startup_sync)
            {
                if (_startup != null && !_startup.IsCancellationRequested)
                    _cancel_start = _startup.CancelAsync();
            }
        }

        private void PauseReconnects()
        {
            // 先停止所有设备获取名额，避免某台先退出时把名额交给尚未收到取消的设备。
            foreach (var device in _devices.Values) device.PauseReconnect();
        }

        private async Task StopDevicesAsync()
        {
            PauseReconnects();
            var tasks = new List<Task>();
            foreach (var device in _devices.Values)
                tasks.Add(device.StopAsync(CancellationToken.None));

            var stopping = Task.WhenAll(tasks);
            try
            {
                await stopping.ConfigureAwait(false);
                // 调用方可能已超时，必须由实际完成清理的任务复位。
                Volatile.Write(ref _started, 0);
            }
            catch when (stopping.IsFaulted)
            {
                var error = new AggregateException(
                    "One or more devices failed to stop.", stopping.Exception.InnerExceptions);
                _logger.Error("Device host stop failed.", error);
                throw error;
            }
        }

        /// <summary>停止全部设备的轮询与重连任务并断开连接。</summary>
        public async Task StopAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            CancelStartup();
            using var budget = new CancellationTokenSource(_shutdownTimeout);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, budget.Token);
            var token = linked.Token;
            try
            {
                await _lifecycleGate.WaitAsync(token).ConfigureAwait(false);
                try
                {
                    ThrowIfDisposed();
                    if (Volatile.Read(ref _started) == 0) return;

                    if (_stop_task.IsCompleted)
                        _stop_task = StopDevicesAsync();

                    await _stop_task.WaitAsync(token).ConfigureAwait(false);
                }
                finally
                {
                    _lifecycleGate.Release();
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && budget.IsCancellationRequested)
            {
                throw new TimeoutException("Device host shutdown exceeded its configured budget; cleanup remains tracked.");
            }
        }

        /// <summary>按名称取得托管设备，名称匹配不区分大小写。</summary>
        public InduLinkHostedDevice Get(string deviceName)
        {
            if (string.IsNullOrWhiteSpace(deviceName)) throw new ArgumentException("Device name cannot be null or empty.", nameof(deviceName));

            InduLinkHostedDevice device;
            if (_devices.TryGetValue(deviceName, out device))
            {
                return device;
            }

            throw new KeyNotFoundException("Enabled device was not found: " + deviceName);
        }

        /// <summary>停止设备主机并释放所有底层协议客户端。</summary>
        public void Dispose()
        {
            DisposeAsync().AsTask().GetAwaiter().GetResult();
        }

        /// <summary>异步停止设备主机并释放全部底层协议客户端。</summary>
        public async ValueTask DisposeAsync()
        {
            Task cleanup;
            lock (_dispose_sync)
            {
                // 标记关闭和发布任务必须同步，避免后来的调用方误判设备已释放。
                if (_dispose_task == null)
                {
                    Volatile.Write(ref _disposed, 1);
                    _dispose_task = Task.Run(DisposeCoreAsync);
                }
                cleanup = _dispose_task;
            }

            try { await cleanup.WaitAsync(_shutdownTimeout).ConfigureAwait(false); }
            catch (TimeoutException error)
            {
                _logger.Error("Device host disposal deferred until active tasks finish.", error);
            }
        }

        private async Task DisposeCoreAsync()
        {
            CancelStartup();
            await _lifecycleGate.WaitAsync().ConfigureAwait(false);
            try
            {
                PauseReconnects();
                // 每台设备独立清理；总等待预算结束后，这些任务仍会继续完成释放。
                var tasks = new List<Task>();
                foreach (var device in _devices.Values)
                    tasks.Add(device.DisposeFullyAsync());
                var disposing = Task.WhenAll(tasks);
                try { await disposing.ConfigureAwait(false); }
                catch (Exception ex) { _logger.Error("Hosted device disposal failed.", disposing.Exception ?? ex); }
            }
            finally
            {
                _lifecycleGate.Release();
                _reconnect_slots.Dispose();
                _lifecycleGate.Dispose();
            }
        }

        private void RaiseStateChanged(InduLinkDeviceStateChangedEventArgs args)
        {
            NotifySubscribers(DeviceStateChanged, args);
        }

        private void RaiseValuesReceived(InduLinkDeviceValuesEventArgs args)
        {
            NotifySubscribers(ValuesReceived, args);
        }

        private void NotifySubscribers<TEvent>(EventHandler<TEvent> handlers, TEvent args)
            where TEvent : EventArgs
        {
            if (handlers == null) return;
            // 单个界面或业务回调异常不能阻断其余订阅者。
            foreach (EventHandler<TEvent> handler in handlers.GetInvocationList())
            {
                try
                {
                    handler(this, args);
                }
                catch (Exception ex)
                {
                    _logger.Error("设备事件处理失败 " + typeof(TEvent).Name, ex);
                }
            }
        }

        private void ThrowIfDisposed()
        {
            if (Volatile.Read(ref _disposed) != 0)
            {
                throw new ObjectDisposedException(nameof(InduLinkDeviceHost));
            }
        }
    }

}
