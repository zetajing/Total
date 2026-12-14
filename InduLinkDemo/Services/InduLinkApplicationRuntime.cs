using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLinkDemo.Helpers;
using InduLink;
using InduLink.Abstractions;
using InduLink.Runtime.Configuration;
using InduLink.Diagnostics;
using InduLink.Protocols.Mc;
using InduLink.Protocols.Modbus;
using InduLink.Protocols.Mqtt;
using InduLink.Protocols.OpcUa;
using InduLink.Protocols.Redis;
using InduLink.Protocols.S7;
using InduLink.Protocols.Ads;
using InduLink.Runtime;

namespace InduLinkDemo.Services
{
    /// <summary>
    /// 产品层设备运行服务。应用层只负责启动、停止和展示，连接、轮询、重连、
    /// 点位解析等能力全部委托给 InduLink 的 InduLinkDeviceHost。
    /// </summary>
    public sealed class InduLinkApplicationRuntime : IDisposable
    {
        private readonly IInduLinkLogger _logger;
        private readonly SemaphoreSlim _lifecycleGate = new SemaphoreSlim(1, 1);
        private InduLinkDeviceHost _host;
        private InduLinkTagGateway _tagGateway;
        private int _disposed;

        public InduLinkApplicationRuntime(string configFilePath, IInduLinkLogger logger)
        {
            if (string.IsNullOrWhiteSpace(configFilePath))
                throw new ArgumentException("Config file path cannot be null or empty.", nameof(configFilePath));

            ConfigFilePath = Path.GetFullPath(configFilePath);
            _logger = logger ?? NullInduLinkLogger.Instance;
            Sdk = InduLinkSdk.CreateDefault(_logger);
        }

        public string ConfigFilePath { get; }
        public InduLinkSdk Sdk { get; }
        public bool IsLoaded { get { return _host != null; } }
        public bool IsRunning { get; private set; }
        public IInduLinkTagGateway TagGateway { get { return _tagGateway; } }

        public DeviceMonitoringSnapshot GetMonitoringSnapshot(string name)
        {
            var host = Volatile.Read(ref _host);
            if (host == null || !host.Devices.TryGetValue(name, out var device)) return null;
            try
            {
                return device.GetMonitoringSnapshot();
            }
            catch (ObjectDisposedException) when (host != Volatile.Read(ref _host))
            {
                // 重载切换宿主时，界面下一次刷新会读取新设备。
                return null;
            }
        }

        public event EventHandler<RuntimeDevicesChangedEventArgs> DevicesChanged;
        public event EventHandler<RuntimeDeviceStateEventArgs> DeviceStateChanged;
        public event EventHandler<RuntimeValuesEventArgs> ValuesReceived;
        public event EventHandler<EventArgs> TagGatewayChanged;

        public async Task EnsureLoadedAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (_host == null) CreateHost();
            }
            finally
            {
                _lifecycleGate.Release();
            }
        }

        public async Task ReloadAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await StopAndDisposeHostAsync(cancellationToken).ConfigureAwait(false);

                CreateHost();
            }
            finally
            {
                _lifecycleGate.Release();
            }
        }

        public async Task StartAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (_host == null)
                {
                    CreateHost();
                }

                await _host.StartAsync(cancellationToken).ConfigureAwait(false);
                IsRunning = true;
            }
            finally
            {
                _lifecycleGate.Release();
            }
        }

        public async Task StopAsync(CancellationToken cancellationToken = default)
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (_host != null) await _host.StopAsync(cancellationToken).ConfigureAwait(false);
                IsRunning = false;
            }
            finally
            {
                _lifecycleGate.Release();
            }
        }

        private async Task StopAndDisposeHostAsync(CancellationToken cancellationToken)
        {
            var host = _host;
            _host = null;
            var gateway = _tagGateway;
            _tagGateway = null;
            IsRunning = false;
            if (gateway != null)
            {
                gateway.Dispose();
                RaiseSafely(TagGatewayChanged, EventArgs.Empty, "点位网关状态处理失败");
            }
            if (host == null) return;

            host.DeviceStateChanged -= Host_DeviceStateChanged;
            host.ValuesReceived -= Host_ValuesReceived;
            // 此时旧宿主已经从运行服务摘除，取消等待也必须继续释放它。
            try
            {
                await host.StopAsync(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                await host.DisposeAsync().ConfigureAwait(false);
            }
        }

        private void Host_DeviceStateChanged(object sender, InduLinkDeviceStateChangedEventArgs e)
        {
            RaiseSafely(DeviceStateChanged, new RuntimeDeviceStateEventArgs(
                e.DeviceName,
                e.Health == null ? "未知" : e.Health.Status.ToString(),
                e.ErrorMessage ?? string.Empty), "设备状态处理失败");
        }

        private void Host_ValuesReceived(object sender, InduLinkDeviceValuesEventArgs e)
        {
            var values = new List<RuntimeValueInfo>();
            var count = Math.Min(e.Tags.Count, e.Values.Count);
            for (var i = 0; i < count; i++)
            {
                var tag = e.Tags[i];
                var value = e.Values[i];
                values.Add(new RuntimeValueInfo
                {
                    DeviceName = e.DeviceName,
                    TagName = tag.Name,
                    Address = tag.Address,
                    Value = value.Value == null
                        ? "<读取失败>"
                        : FormatHelper.FormatDisplayValue(value.Value),
                    Quality = value.Quality.ToString(),
                    Timestamp = e.Timestamp.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss.fff"),
                    Error = value.ErrorMessage ?? string.Empty,
                });
            }

            var sourceHost = sender as InduLinkDeviceHost;
            var client = sourceHost == null ? null : sourceHost.Get(e.DeviceName).Device.Client;
            RaiseSafely(ValuesReceived, new RuntimeValuesEventArgs(e.DeviceName, values, client, e.Values), "实时数据处理失败");
        }

        private void RaiseDevicesChanged(IReadOnlyList<RuntimeDeviceInfo> devices)
        {
            RaiseSafely(DevicesChanged, new RuntimeDevicesChangedEventArgs(devices), "设备列表处理失败");
        }

        private void CreateHost()
        {
            var host = Sdk.CreateDeviceHost(ConfigFilePath);
            host.DeviceStateChanged += Host_DeviceStateChanged;
            host.ValuesReceived += Host_ValuesReceived;
            _host = host;
            _tagGateway = new InduLinkTagGateway(host);
            RaiseSafely(TagGatewayChanged, EventArgs.Empty, "点位网关状态处理失败");

            RaiseDevicesChanged(host.Devices.Values.Select(device => new RuntimeDeviceInfo
            {
                Name = device.Config.Name,
                Protocol = device.Config.Protocol,
                Endpoint = FormatEndpoint(device.Config),
                State = "已加载",
                Error = string.Empty,
            }).ToList());
        }

        private void RaiseSafely<TEventArgs>(EventHandler<TEventArgs> handlers, TEventArgs args, string errorMessage)
            where TEventArgs : EventArgs
        {
            if (handlers == null) return;
            foreach (EventHandler<TEventArgs> handler in handlers.GetInvocationList())
            {
                try
                {
                    handler(this, args);
                }
                catch (Exception ex)
                {
                    _logger.Error(errorMessage, ex);
                }
            }
        }

        private static string FormatEndpoint(InduLinkDeviceConfig config)
        {
            if (config.Settings is ModbusTcpSettings modbusTcp) return modbusTcp.Host + ":" + modbusTcp.Port;
            if (config.Settings is ModbusRtuSettings modbusRtu) return modbusRtu.PortName;
            if (config.Settings is SiemensS7Settings s7) return s7.Host;
            if (config.Settings is MitsubishiMcSettings mc) return mc.Host + ":" + mc.Port;
            if (config.Settings is AdsSettings ads) return (string.IsNullOrWhiteSpace(ads.AmsNetId) ? "local" : ads.AmsNetId) + ":" + ads.Port;
            if (config.Settings is OpcUaSettings opcUa) return opcUa.EndpointUrl;
            if (config.Settings is MqttSettings mqtt) return mqtt.Host + ":" + mqtt.Port;
            if (config.Settings is RedisSettings redis) return redis.Host + ":" + redis.Port;
            return "-";
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            _lifecycleGate.Wait();
            try
            {
                StopAndDisposeHostAsync(CancellationToken.None).GetAwaiter().GetResult();
            }
            finally
            {
                _lifecycleGate.Release();
                _lifecycleGate.Dispose();
            }
        }

        private void ThrowIfDisposed()
        {
            if (Volatile.Read(ref _disposed) != 0)
                throw new ObjectDisposedException(nameof(InduLinkApplicationRuntime));
        }
    }

    public sealed class RuntimeDeviceInfo
    {
        public string Name { get; set; }
        public string Protocol { get; set; }
        public string Endpoint { get; set; }
        public string State { get; set; }
        public string Error { get; set; }
    }

    public sealed class RuntimeValueInfo
    {
        public string DeviceName { get; set; }
        public string TagName { get; set; }
        public string Address { get; set; }
        public string Value { get; set; }
        public string Quality { get; set; }
        public string Timestamp { get; set; }
        public string Error { get; set; }
    }

    public sealed class RuntimeDevicesChangedEventArgs : EventArgs
    {
        public RuntimeDevicesChangedEventArgs(IReadOnlyList<RuntimeDeviceInfo> devices) { Devices = devices; }
        public IReadOnlyList<RuntimeDeviceInfo> Devices { get; }
    }

    public sealed class RuntimeDeviceStateEventArgs : EventArgs
    {
        public RuntimeDeviceStateEventArgs(string deviceName, string state, string error)
        {
            DeviceName = deviceName;
            State = state;
            Error = error;
        }
        public string DeviceName { get; }
        public string State { get; }
        public string Error { get; }
    }

    public sealed class RuntimeValuesEventArgs : EventArgs
    {
        public RuntimeValuesEventArgs(
            string deviceName,
            IReadOnlyList<RuntimeValueInfo> values,
            IInduLinkClient client,
            IReadOnlyList<DataValue> rawValues)
        {
            DeviceName = deviceName;
            Values = values;
            Client = client;
            RawValues = rawValues;
        }
        public string DeviceName { get; }
        public IReadOnlyList<RuntimeValueInfo> Values { get; }
        public IInduLinkClient Client { get; }
        public IReadOnlyList<DataValue> RawValues { get; }
    }
}
