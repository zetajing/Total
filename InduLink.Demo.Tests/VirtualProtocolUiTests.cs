using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using InduLink.Protocols.Modbus;
using InduLink.Protocols.OpcUa;
using InduLink.Runtime;
using InduLinkDemo.Views;
using InduLinkDemo.Services;
using System.Reflection;
using NUnit.Framework;

namespace InduLink.Tests
{
    [TestFixture, NonParallelizable]
    public sealed class VirtualProtocolUiTests
    {
        [Test, Apartment(ApartmentState.STA)]
        public void VirtualPagesStartEditValuesStopAndCloseWithRealClients()
        {
            EnsureTheme();
            RunDispatcher(async () =>
            {
                foreach (var opcUa in new[] { false, true })
                {
                    var control = new ProtocolSimulatorTab();
                    control.ConfigureProtocol(opcUa);
                    var port = FreePort();
                    var pki = Path.Combine(Path.GetTempPath(), "indulink-ui-pki-" + Guid.NewGuid().ToString("N"));
                    ((TextBox)control.FindName("PortTextBox")).Text = port.ToString();
                    ((TextBox)control.FindName("EndpointTextBox")).Text = "opc.tcp://localhost:" + port + "/UiTest";
                    ((TextBox)control.FindName("CertificateDirectoryTextBox")).Text = pki;
                    var configuration = control.ExportConfiguration();
                    Assert.That(configuration, Does.Not.Contain("CurrentValue"));
                    control.ImportConfiguration(configuration);
                    Assert.Throws<FormatException>(() => control.ImportConfiguration(configuration.Replace(opcUa ? "opcua" : "modbus-tcp", opcUa ? "modbus-tcp" : "opcua")));
                    try
                    {
                        await control.StartAsync();
                        Assert.That(((Button)control.FindName("StartButton")).IsEnabled, Is.False);
                        Assert.That(((Button)control.FindName("StopButton")).IsEnabled, Is.True);
                        Assert.That(((DataGrid)control.FindName("PointsGrid")).IsReadOnly, Is.True);
                        WriteValueTextBox(control).Text = "false";
                        ((Button)control.FindName("ApplyValueButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        if (opcUa)
                        {
                            ((Expander)control.FindName("FaultExpander")).IsExpanded = true;
                            var panel = (RequestFaultPanel)control.FindName("OpcFaults");
                            ((Button)panel.FindName("TimeoutButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            Assert.That(panel.GetSummary(), Does.Contain("超时"));
                            ClickButton(control, "ClearFaultsButton");
                            Assert.IsEmpty(panel.GetSummary());
                            using var client = new OpcUaClient(new OpcUaClientOptions { DeviceId = "ui", EndpointUrl = "opc.tcp://localhost:" + port + "/UiTest", UseSecurity = false });
                            await client.ConnectAsync();
                            Assert.That(await client.ReadBoolAsync("ns=2;s=Demo/Running"), Is.False);
                            await client.DisconnectAsync();
                        }
                        else
                        {
                            using var client = ModbusTcpClient.Create("127.0.0.1", port: port, deviceProfile: ModbusDeviceProfiles.Generic);
                            await client.ConnectAsync();
                            Assert.That(await client.ReadBoolAsync("C0"), Is.False);
                            await client.DisconnectAsync();
                        }
                        await RenderPreviewAsync(control, opcUa ? "opcua-simulator" : "modbus-simulator");
                        await control.StopAsync();
                        Assert.That(((Button)control.FindName("StartButton")).IsEnabled, Is.True);
                        Assert.That(((DataGrid)control.FindName("PointsGrid")).IsReadOnly, Is.False);
                        await control.StartAsync();
                    }
                    finally
                    {
                        await control.ResetAsync();
                        if (Directory.Exists(pki)) Directory.Delete(pki, true);
                    }
                    Assert.That(((Button)control.FindName("StartButton")).IsEnabled, Is.False);
                    using var listener = new TcpListener(IPAddress.Loopback, port);
                    Assert.DoesNotThrow(() => listener.Start());
                }
                // Instantiate the unified navigation, including the retained S7 page.
                var navigation = new VirtualPlcTab();
                await navigation.ResetAsync();
            });
        }

        [Test, Apartment(ApartmentState.STA)]
        public void Snap7PageSupportsOfflineAndRestore()
        {
            var executable = Environment.GetEnvironmentVariable("INDULINK_TEST_SNAP7_SERVER");
            if (string.IsNullOrEmpty(executable)) Assert.Ignore("需要本机 Snap7Server。");
            EnsureTheme();
            RunDispatcher(async () =>
            {
                var control = new Snap7ServerTab();
                var port = FreePort();
                ((TextBox)control.FindName("Snap7ServerAddressTextBox")).Text = "127.0.0.1";
                ((TextBox)control.FindName("Snap7ServerPortTextBox")).Text = port.ToString();
                var button = (Button)control.FindName("OfflineButton");
                try
                {
                    await control.StartServerAsync(executable);
                    var panel = (RequestFaultPanel)control.FindName("S7Faults");
                    ((TextBox)panel.FindName("TargetBox")).Text = "3";
                    panel.Apply();
                    Assert.That(panel.GetSummary(), Does.Contain("3"));
                    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    await WaitForUiAsync(() => button.IsEnabled && (string)button.Content == "恢复连接");
                    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    await WaitForUiAsync(() => button.IsEnabled && (string)button.Content == "模拟断线");
                    await RenderPreviewAsync(control, "s7-faults", 960);
                }
                finally { await control.ResetSnap7ServerAsync(); }
                using var listener = new TcpListener(IPAddress.Loopback, port);
                listener.Start();
            });
        }

        [Test, Apartment(ApartmentState.STA)]
        public void SimulatorFaultControlsApplyClearAndRestartWithoutExportingRuntimeState()
        {
            EnsureTheme();
            RunDispatcher(async () =>
            {
                var control = new ProtocolSimulatorTab();
                ((TextBox)control.FindName("PortTextBox")).Text = "0";
                var panel = (Expander)control.FindName("FaultExpander");
                var summary = (TextBlock)control.FindName("FaultStatusText");
                var disconnect = (Button)control.FindName("DisconnectButton");
                var configuration = control.ExportConfiguration();
                try
                {
                    await control.StartAsync();
                    panel.IsExpanded = true;
                    ((TextBox)control.FindName("DelayBox")).Text = "30";
                    ((TextBox)control.FindName("JitterBox")).Text = "20";
                    ((TextBox)control.FindName("BadAddressBox")).Text = "HR2";
                    ClickButton(control, "ApplyFaultsButton");
                    ClickButton(control, "ReadTimeoutButton");
                    ClickButton(control, "DropReplyButton");
                    Assert.That(summary.Text, Does.Contain("持续故障").And.Contain("超时").And.Contain("确认"));
                    Assert.AreEqual(configuration, control.ExportConfiguration());
                    await RenderPreviewAsync(control, "modbus-faults");
                    ClickButton(control, "ClearFaultsButton");
                    Assert.AreEqual("无待触发故障", summary.Text);

                    ClickButton(control, "DisconnectButton");
                    await WaitForUiAsync(() => disconnect.IsEnabled && (string)disconnect.Content == "恢复连接");
                    Assert.IsFalse(((Button)control.FindName("OpenClientButton")).IsEnabled);
                    ClickButton(control, "DisconnectButton");
                    await WaitForUiAsync(() => disconnect.IsEnabled && (string)disconnect.Content == "模拟断线");
                    ((TextBox)control.FindName("RestartSecondsBox")).Text = "2";
                    ClickButton(control, "ApplyFaultsButton");
                    await WaitForUiAsync(() => summary.Text.Contains("已重启"));
                    await control.StopAsync();
                    Assert.IsFalse(disconnect.IsEnabled);
                    await control.StartAsync();
                    Assert.AreEqual("无待触发故障", summary.Text);
                }
                finally { await control.ResetAsync(); }
            });
        }

        private static void ClickButton(ProtocolSimulatorTab control, string name)
        {
            var button = (Button)control.FindName(name);
            Assert.IsTrue(button.IsEnabled, name);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }

        private static async Task WaitForUiAsync(Func<bool> ready)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            while (!ready()) await Task.Delay(20, timeout.Token);
        }

        [Test, Apartment(ApartmentState.STA)]
        public void InvalidPointEditBlocksStartupAndCanBeCorrected()
        {
            EnsureTheme();
            RunDispatcher(async () =>
            {
                var control = new ProtocolSimulatorTab();
                ((TextBox)control.FindName("PortTextBox")).Text = FreePort().ToString();
                // 实际生成表格编辑控件；窗口放在屏幕外，避免干扰使用者。
                var window = new Window
                {
                    Content = control, Width = 1100, Height = 650, Left = -10000, Top = -10000,
                    ShowInTaskbar = false, ShowActivated = false,
                };
                try
                {
                    window.Show();
                    await control.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
                    var grid = (DataGrid)control.FindName("PointsGrid");
                    var row = grid.Items[2];
                    var stepColumn = (DataGridTextColumn)grid.Columns[4];
                    grid.ScrollIntoView(row, stepColumn);
                    grid.CurrentCell = new DataGridCellInfo(row, stepColumn);
                    Assert.That(grid.BeginEdit(), Is.True);
                    var editor = (TextBox)stepColumn.GetCellContent(row);
                    editor.Text = "abc";
                    editor.GetBindingExpression(TextBox.TextProperty).UpdateSource();
                    Assert.That(Validation.GetHasError(editor), Is.True);

                    Assert.ThrowsAsync<FormatException>(() => control.StartAsync());
                    Assert.That(grid.IsReadOnly, Is.False);
                    Assert.That(editor.Text, Is.EqualTo("abc"));
                    Assert.That(Validation.GetHasError(editor), Is.True);
                    Assert.That(((Button)control.FindName("StopButton")).IsEnabled, Is.False);

                    // 修正同一个编辑框后应能正常启动，确认校验失败没有破坏生命周期。
                    editor.Text = "2";
                    editor.GetBindingExpression(TextBox.TextProperty).UpdateSource();
                    await control.StartAsync();
                    Assert.That(((SimulatorPointRow)row).Step, Is.EqualTo(2));
                    Assert.That(((Button)control.FindName("StopButton")).IsEnabled, Is.True);
                }
                finally
                {
                    try { await control.ResetAsync(); }
                    finally { window.Close(); }
                }
            });
        }

        [Test, Apartment(ApartmentState.STA)]
        public void CheckRuntimeDisplayCoalescesUpdatesByDeviceAndAddress()
        {
            EnsureTheme();
            const string DEVICE = "sim";
            const string ADDRESS = "D0";
            const string LATEST = "latest";
            const BindingFlags PRIVATE_METHOD = BindingFlags.Instance | BindingFlags.NonPublic;
            var control = new DeviceRuntimeTab();
            var type = typeof(DeviceRuntimeTab);
            var receive = type.GetMethod("Runtime_ValuesReceived", PRIVATE_METHOD);
            var apply = type.GetMethod("ApplyPendingValues", PRIVATE_METHOD);
            var grid = (DataGrid)control.FindName("ValueGrid");
            var rows = new[]
            {
                new RuntimeValueInfo { DeviceName = DEVICE, Address = ADDRESS, Value = "old" },
                new RuntimeValueInfo { DeviceName = DEVICE, Address = ADDRESS, Value = LATEST },
                new RuntimeValueInfo { DeviceName = DEVICE, Address = "D1" },
                new RuntimeValueInfo { DeviceName = "other", Address = ADDRESS }
            };
            // 不依赖定时器调度，模拟一次刷新前多次采样。
            foreach (var row in rows)
            {
                var args = new RuntimeValuesEventArgs(row.DeviceName, new[] { row }, null, null);
                receive.Invoke(control, new object[] { null, args });
            }
            Assert.AreEqual(0, grid.Items.Count);
            apply.Invoke(control, null);
            Assert.AreEqual(3, grid.Items.Count);
            var first = (RuntimeValueInfo)grid.Items[0];
            Assert.AreEqual(LATEST, first.Value);
            Assert.IsNotNull(control.FindName("DiagnosticsText"));
        }

        private static void EnsureTheme()
        {
            var application = Application.Current ?? new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            application.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/InduLinkDemo;component/Styles/ModernTheme.xaml"),
            });
        }

        private static TextBox WriteValueTextBox(ProtocolSimulatorTab control) => (TextBox)control.FindName("WriteValueTextBox");

        private static void RunDispatcher(Func<Task> action)
        {
            Exception failure = null;
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(new Action(async () =>
            {
                try { await action(); }
                catch (Exception ex) { failure = ex; }
                finally { frame.Continue = false; }
            }));
            Dispatcher.PushFrame(frame);
            if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
        }

        private static int FreePort()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }

        private static async Task RenderPreviewAsync(FrameworkElement control, string name, int height = 600)
        {
            // Optional local visual artifact, enabled only when explicitly configured by the test runner.
            var directory = Environment.GetEnvironmentVariable("INDULINK_TEST_UI_PREVIEW");
            if (string.IsNullOrEmpty(directory)) return;
            Directory.CreateDirectory(directory);
            control.Measure(new Size(1060, height));
            control.Arrange(new Rect(0, 0, 1060, height));
            control.UpdateLayout();
            await control.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
            control.UpdateLayout();
            var bitmap = new RenderTargetBitmap(1060, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(control);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var file = File.Create(Path.Combine(directory, name + ".png"));
            encoder.Save(file);
        }
    }
}
