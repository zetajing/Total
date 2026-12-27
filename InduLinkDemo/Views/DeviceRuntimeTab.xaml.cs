using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Windows.Threading;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using InduLinkDemo.Services;

namespace InduLinkDemo.Views
{
    public partial class DeviceRuntimeTab : UserControl
    {
        private readonly ObservableCollection<RuntimeDeviceInfo> _devices = new ObservableCollection<RuntimeDeviceInfo>();
        private readonly ObservableCollection<RuntimeValueInfo> _values = new ObservableCollection<RuntimeValueInfo>();
        private DemoAppContext _ctx;
        private CancellationTokenSource _startup;
        private const int REFRESH_MS = 250;
        private readonly DispatcherTimer _refresh = new();
        private readonly object _sync = new();
        private readonly Dictionary<(string, string), RuntimeValueInfo> _pending = new();
        private readonly Dictionary<(string, string), int> _indices = new();

        public DeviceRuntimeTab()
        {
            InitializeComponent();
            DeviceGrid.ItemsSource = _devices;
            ValueGrid.ItemsSource = _values;
            _refresh.Interval = TimeSpan.FromMilliseconds(REFRESH_MS);
            _refresh.Tick += RefreshDisplay;
            Loaded += (_, _) => _refresh.Start();
            Unloaded += (_, _) => _refresh.Stop();
        }

        public async void Initialize(DemoAppContext ctx)
        {
            _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
            _ctx.Runtime.DevicesChanged += Runtime_DevicesChanged;
            _ctx.Runtime.DeviceStateChanged += Runtime_DeviceStateChanged;
            _ctx.Runtime.ValuesReceived += Runtime_ValuesReceived;
            await RunAsync("加载设备配置", () => _ctx.Runtime.ReloadAsync());
        }

        private async void ReloadButton_Click(object sender, RoutedEventArgs e)
        {
            await RunAsync("重新加载设备配置", () => _ctx.Runtime.ReloadAsync());
        }

        private async void StartButton_Click(object sender, RoutedEventArgs e)
        {
            using var startup = new CancellationTokenSource();
            _startup = startup;
            try
            {
                await RunAsync("启动设备运行中心", () => _ctx.Runtime.StartAsync(startup.Token));
            }
            finally
            {
                _startup = null;
            }
        }

        private async void StopButton_Click(object sender, RoutedEventArgs e)
        {
            // 应用层启动期间持有生命周期锁，直接取消本次启动并等待宿主回滚。
            if (_startup != null)
            {
                StopButton.IsEnabled = false;
                RuntimeStatusTextBlock.Text = "正在取消启动…";
                try { await _startup.CancelAsync(); }
                catch (Exception error) { _ctx.HandleError("取消启动失败。", error, true); }
                return;
            }
            await RunAsync("停止设备运行中心", () => _ctx.Runtime.StopAsync());
        }

        private void Runtime_DevicesChanged(object sender, RuntimeDevicesChangedEventArgs e)
        {
            lock (_sync) _pending.Clear();
            _ctx.RunOnUi(() =>
            {
                _indices.Clear();
                _values.Clear();
                _devices.Clear();
                foreach (var device in e.Devices) _devices.Add(device);
                if (_devices.Count > 0) DeviceGrid.SelectedIndex = 0;
                UpdateSummary();
            });
        }

        private void Runtime_DeviceStateChanged(object sender, RuntimeDeviceStateEventArgs e)
        {
            _ctx.RunOnUi(() =>
            {
                var current = _devices.FirstOrDefault(device => string.Equals(device.Name, e.DeviceName, StringComparison.OrdinalIgnoreCase));
                if (current == null) return;
                var index = _devices.IndexOf(current);
                bool is_selected = DeviceGrid.SelectedItem == current;
                _devices[index] = new RuntimeDeviceInfo
                {
                    Name = current.Name,
                    Protocol = current.Protocol,
                    Endpoint = current.Endpoint,
                    State = e.State,
                    Error = e.Error,
                };
                if (is_selected) DeviceGrid.SelectedItem = _devices[index];
                UpdateSummary();
            });
        }

        private void Runtime_ValuesReceived(object sender, RuntimeValuesEventArgs e)
        {
            // 仅合并界面更新。历史记录和网关仍能接收原始事件。
            lock (_sync)
            {
                foreach (var value in e.Values)
                    _pending[(value.DeviceName, value.Address)] = value;
            }
        }

        private void RefreshDisplay(object sender, EventArgs args)
        {
            if (_ctx == null || !IsVisible) return;
            RefreshDiagnostics();
            ApplyPendingValues();
        }

        private void ApplyPendingValues()
        {
            RuntimeValueInfo[] changed;
            lock (_sync)
            {
                if (_pending.Count == 0) return;
                changed = _pending.Values.ToArray();
                _pending.Clear();
            }

            foreach (var value in changed)
            {
                var key = (value.DeviceName, value.Address);
                if (_indices.TryGetValue(key, out var index))
                {
                    _values[index] = value;
                    continue;
                }
                _indices.Add(key, _values.Count);
                _values.Add(value);
            }
            UpdateSummary();
        }

        private void RefreshDiagnostics()
        {
            if (DeviceGrid.SelectedItem is not RuntimeDeviceInfo device)
            {
                DiagnosticsText.Text = "选择设备查看通信诊断";
                return;
            }

            var snapshot = _ctx.Runtime.GetMonitoringSnapshot(device.Name);
            if (snapshot == null)
            {
                DiagnosticsText.Text = "正在切换设备配置";
                return;
            }

            var stats = snapshot.Communication;
            var time = snapshot.LastReceivedUtc?.ToLocalTime().ToString("HH:mm:ss.fff");
            var state = snapshot.HasSubscription ? "已订阅" : "未订阅";
            DiagnosticsText.Text =
                $"{device.Name} · {state} · 最近接收 {time ?? "--"} · 接收 {snapshot.ReceivedBatches} 批" +
                $" · 重连尝试 {snapshot.ReconnectAttempts} · 等待 {stats.WaitingOperations}" +
                $" · 排队超时 {stats.QueueTimeoutCount} · 总超时 {stats.TimeoutCount}";
        }

        private void UpdateSummary()
        {
            var connectedCount = _devices.Count(device =>
                string.Equals(device.State, "Connected", StringComparison.OrdinalIgnoreCase));
            var issueCount = _devices.Count(device =>
                !string.IsNullOrWhiteSpace(device.Error) ||
                string.Equals(device.State, "Faulted", StringComparison.OrdinalIgnoreCase));

            DeviceCountTextBlock.Text = _devices.Count.ToString();
            ConnectedCountTextBlock.Text = connectedCount.ToString();
            IssueCountTextBlock.Text = issueCount.ToString();
            PointCountTextBlock.Text = _values.Count.ToString();
        }

        private async Task RunAsync(string actionName, Func<Task> action)
        {
            SetBusy(true);
            try
            {
                RuntimeStatusTextBlock.Text = actionName + "...";
                RuntimeStatusTextBlock.Foreground = Brushes.DarkGoldenrod;
                await action();
                UpdateSummary();
                RuntimeStatusTextBlock.Text = actionName + "完成，共 " + _devices.Count + " 台启用设备。";
                RuntimeStatusTextBlock.Foreground = Brushes.ForestGreen;
                _ctx.SetHeaderStatus(actionName + "完成", Brushes.LightGreen);
                _ctx.DemoLogger.Info(actionName + "完成。devices=" + _devices.Count);
            }
            catch (OperationCanceledException) when (_startup?.IsCancellationRequested == true)
            {
                UpdateSummary();
                RuntimeStatusTextBlock.Text = "启动已取消";
                RuntimeStatusTextBlock.Foreground = Brushes.DarkGoldenrod;
                _ctx.SetHeaderStatus("启动已取消", Brushes.LightGray);
            }
            catch (Exception ex)
            {
                RuntimeStatusTextBlock.Text = actionName + "失败：" + ex.Message;
                RuntimeStatusTextBlock.Foreground = Brushes.IndianRed;
                _ctx.HandleError(actionName + "失败。", ex, true);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void SetBusy(bool busy)
        {
            ReloadButton.IsEnabled = !busy && !_ctx.Runtime.IsRunning;
            StartButton.IsEnabled = !busy && !_ctx.Runtime.IsRunning;
            StopButton.IsEnabled = busy ? _startup != null : _ctx.Runtime.IsRunning;
        }
    }
}
