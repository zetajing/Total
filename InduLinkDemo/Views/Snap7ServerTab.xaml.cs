using System;
using System.Threading;
using System.Windows.Threading;
using InduLink.Simulation;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using InduLinkDemo.Helpers;

namespace InduLinkDemo.Views
{
    /// <summary>独立管理本地 Snap7Server sidecar 进程。</summary>
    public partial class Snap7ServerTab : UserControl
    {
        private DemoAppContext _ctx;
        private Snap7Simulator _server;
        private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);
        private readonly DispatcherTimer _restart = new DispatcherTimer();
        private readonly DispatcherTimer _refresh = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        private int _period;
        private int _restarts;

        public Snap7ServerTab()
        {
            InitializeComponent();
            _restart.Tick += Restart_Click;
            _refresh.Tick += (_, _) => UpdateSnap7ServerStatus();
            S7Faults.StateChanged += (_, _) => UpdateSnap7ServerStatus();
        }

        public void Initialize(DemoAppContext ctx)
        {
            _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
            UpdateSnap7ServerStatus();
        }

        public async Task ResetSnap7ServerAsync()
        {
            await _gate.WaitAsync();
            try { await StopServerAsync(); }
            finally
            {
                _gate.Release();
                UpdateSnap7ServerStatus();
            }
        }

        private async Task StopServerAsync()
        {
            _restart.Stop();
            _refresh.Stop();
            _period = _restarts = 0;
            PeriodBox.Text = "0";
            var server = _server;
            _server = null;
            if (server != null) await server.DisposeAsync();
        }

        private async void StartSnap7ServerButton_Click(object sender, RoutedEventArgs e)
        {
            try { await StartServerAsync(FindSnap7ServerExecutable()); }
            catch (Exception error) { ReportError(error); }
        }

        internal async Task StartServerAsync(string executable)
        {
            if (!_gate.Wait(0)) return;
            IsEnabled = false;
            try
            {
                var address = ParseHelper.RequireText(Snap7ServerAddressTextBox.Text, "监听地址");
                int port = ParseHelper.ParseIntValue(Snap7ServerPortTextBox.Text, "端口");
                if (!float.TryParse(Snap7ServerFloatTextBox.Text, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out float initial) || !float.IsFinite(initial))
                    throw new FormatException("REAL 初值必须是有限数字。");

                var points = ParseSnap7ServerPointSpecs(Snap7ServerPointsTextBox.Text);
                await StopServerAsync();
                _server = new Snap7Simulator(executable, address, port, initial,
                    Snap7ServerBoolCheckBox.IsChecked == true, points);
                await _server.StartAsync();
                S7Faults.Attach(_server);
                _refresh.Start();
                SetHeaderStatus("Snap7Server 已启动", Brushes.LightGreen);
                LogInfo($"Snap7Server 已启动 {address}:{port}，初始点位 {points.Length + 2} 个。");
            }
            catch
            {
                await StopServerAsync();
                throw;
            }
            finally
            {
                IsEnabled = true;
                _gate.Release();
                UpdateSnap7ServerStatus();
            }
        }

        private async void StopSnap7ServerButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await ResetSnap7ServerAsync();
                SetHeaderStatus("Snap7Server 已停止", Brushes.Khaki);
                LogInfo("Snap7Server 已停止。");
            }
            catch (Exception error) { ReportError(error); }
        }

        private async void Offline_Click(object sender, RoutedEventArgs args)
        {
            await ChangeConnectionAsync(false);
        }

        private async void Restart_Click(object sender, EventArgs args)
        {
            await ChangeConnectionAsync(true);
        }

        private async Task ChangeConnectionAsync(bool restart)
        {
            if (_server == null || !_gate.Wait(0)) return;
            IsEnabled = false;
            _restart.Stop();
            try
            {
                if (restart)
                {
                    await _server.RestartAsync();
                    _restarts++;
                }
                else if (_server.IsOffline) await _server.RestoreConnectionAsync();
                else await _server.SimulateDisconnectAsync();
                if (!_server.IsOffline && _period > 0) _restart.Start();
            }
            catch (Exception error) { ReportError(error); }
            finally
            {
                IsEnabled = true;
                _gate.Release();
                UpdateSnap7ServerStatus();
            }
        }

        private void Apply_Click(object sender, RoutedEventArgs args)
        {
            try
            {
                if (!int.TryParse(PeriodBox.Text, out int seconds) || seconds is < 0 or 1 or > 86400)
                    throw new FormatException("重启间隔请输入 2～86400 秒，0 表示关闭。");
                S7Faults.Apply();
                _period = seconds;
                _restart.Stop();
                if (_period > 0)
                {
                    _restart.Interval = TimeSpan.FromSeconds(seconds);
                    if (!_server.IsOffline) _restart.Start();
                }
                UpdateSnap7ServerStatus();
            }
            catch (Exception error) { ReportError(error); }
        }

        private async void Clear_Click(object sender, RoutedEventArgs args)
        {
            _restart.Stop();
            _period = _restarts = 0;
            PeriodBox.Text = "0";
            S7Faults.Clear();
            if (_server.IsOffline) await ChangeConnectionAsync(false);
            UpdateSnap7ServerStatus();
        }

        private void ReportError(Exception error)
        {
            _ctx?.HandleError("Snap7Server 操作失败。", error, true);
            if (_ctx == null) FaultStatus.Text = error.Message;
        }

        private void UpdateSnap7ServerStatus()
        {
            bool running = _server?.IsRunning == true;
            bool offline = running && _server.IsOffline;
            FaultGroup.IsEnabled = running;
            OfflineButton.Content = offline ? "恢复连接" : "模拟断线";
            Snap7ServerStatusTextBlock.Text = running ? "运行中" : "未启动";
            if (offline) Snap7ServerStatusTextBlock.Text = "模拟断线中";
            Snap7ServerStatusTextBlock.Foreground = running && !offline ? Brushes.ForestGreen : Brushes.SlateGray;
            if (!running)
            {
                _restart.Stop();
                _refresh.Stop();
                FaultStatus.Text = "启动服务后可用";
                return;
            }
            var period = _period > 0 ? $"周期 {_period} 秒 · " : "";
            FaultStatus.Text = $"{period}已重启 {_restarts} 次    {S7Faults.GetSummary()}    {_server.LastError}";
        }

        private static string FindSnap7ServerExecutable()
        {
            const string fileName = "InduLinkDemo.Snap7Server.exe";
            var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var candidates = new[]
            {
                Path.Combine(baseDirectory, "snap7server", fileName),
                Path.Combine(baseDirectory, fileName),
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "InduLinkDemo.Snap7Server", "bin", "Debug", "net8.0", fileName)),
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "InduLinkDemo.Snap7Server", "bin", "Release", "net8.0", fileName)),
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "InduLinkDemo.Snap7Server", "bin", "x86", "Debug", "net8.0", fileName)),
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "InduLinkDemo.Snap7Server", "bin", "x86", "Release", "net8.0", fileName)),
            };
            var executable = candidates.FirstOrDefault(File.Exists);
            if (executable == null)
            {
                throw new FileNotFoundException(
                    "找不到 InduLinkDemo.Snap7Server.exe。请先生成 InduLinkDemo.Snap7Server 项目。",
                    fileName);
            }
            return executable;
        }

        private static string[] ParseSnap7ServerPointSpecs(string text)
        {
            var lines = (text ?? string.Empty)
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Trim())
                .Where(line => line.Length > 0 && !line.StartsWith("#", StringComparison.Ordinal))
                .ToArray();

            foreach (var line in lines)
            {
                if (line.IndexOf('=') <= 0 || line.LastIndexOf('=') == line.Length - 1)
                    throw new FormatException(
                        "额外点位格式错误：每行应为 REAL DB1.DBD12=20.0、INT DB1.DBW2=1500 或 BOOL DB1.DBX0.1=false。错误行：" + line);
            }

            return lines;
        }

        private void SetHeaderStatus(string text, Brush brush)
        {
            if (_ctx != null)
                _ctx.SetHeaderStatus(text, brush);
        }

        private void LogInfo(string text)
        {
            if (_ctx != null)
                _ctx.DemoLogger.Info(text);
        }
    }
}
