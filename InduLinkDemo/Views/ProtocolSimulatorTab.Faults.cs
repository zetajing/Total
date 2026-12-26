using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using InduLink.Simulation;

namespace InduLinkDemo.Views
{
    public partial class ProtocolSimulatorTab
    {
        // 切到客户端页后仍需按周期重启，不能依赖只在本页可见时运行的刷新定时器。
        private readonly DispatcherTimer _restartTimer = new DispatcherTimer();
        private int _restartSeconds;
        private int _restartCount;
        private bool _hasRequestRules;

        private async void DisconnectButton_Click(object sender, RoutedEventArgs args)
        {
            if (_simulator == null || _busy) return;
            await ChangeConnectionAsync(false);
        }

        private async void RestartButton_Click(object sender, EventArgs args)
        {
            if (_busy || _simulator?.IsRunning != true || _simulator.IsOffline) return;
            await ChangeConnectionAsync(true);
        }

        private async Task ChangeConnectionAsync(bool restart)
        {
            if (_closing || !_operationGate.Wait(0)) return;
            try
            {
                _restartTimer.Stop();
                SetBusy(true);
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(15));
                if (restart)
                {
                    StatusText.Text = "正在重启模拟服务…";
                    await _simulator.RestartAsync(timeout.Token);
                    _restartCount++;
                }
                else if (_simulator.IsOffline)
                {
                    StatusText.Text = "正在恢复监听…";
                    await _simulator.RestoreConnectionAsync(timeout.Token);
                }
                else
                {
                    StatusText.Text = "正在断开客户端…";
                    await _simulator.SimulateDisconnectAsync(timeout.Token);
                }
                if (!_closing && !_simulator.IsOffline && _restartSeconds > 0) _restartTimer.Start();
                _lastUiError = null;
            }
            catch (Exception error)
            {
                if (!_closing) ReportError(error);
            }
            finally
            {
                SetBusy(false);
                _operationGate.Release();
                if (!_closing) RefreshValues();
            }
        }

        private void ApplyFaultsButton_Click(object sender, RoutedEventArgs args)
        {
            try
            {
                int seconds = ReadSetting(RestartSecondsBox, "重启间隔", 86400);
                if (seconds == 1) throw new FormatException("重启间隔请输入 2～86400 秒，0 表示关闭。");
                var settings = new List<string>();
                if (_simulator is ModbusTcpSimulator modbus)
                {
                    int delay = ReadSetting(DelayBox, "延迟", 60000);
                    int jitter = ReadSetting(JitterBox, "随机增加", 60000);
                    int timeout = ReadSetting(TimeoutBox, "超时概率", 100);
                    int error = ReadSetting(ErrorBox, "异常概率", 100);
                    var address = BadAddressBox.Text.Trim();
                    if (timeout + error > 100) throw new FormatException("超时与异常概率合计不能超过 100%。");
                    modbus.Faults.Configure(delay, jitter, timeout, error, address);
                    if (delay + jitter > 0) settings.Add($"延迟 {delay}～{delay + jitter} ms");
                    if (timeout > 0) settings.Add($"超时 {timeout}%");
                    if (error > 0) settings.Add($"设备故障 {error}%");
                    if (address.Length > 0) settings.Add($"读故障 {address}");
                }

                if (_opcUa) OpcFaults.Apply();
                _hasRequestRules = settings.Count > 0;
                _restartTimer.Stop();
                _restartSeconds = seconds;
                if (seconds > 0)
                {
                    settings.Add($"每 {seconds} 秒重启");
                    _restartTimer.Interval = TimeSpan.FromSeconds(seconds);
                    if (!_simulator.IsOffline) _restartTimer.Start();
                }
                ActiveSettingsText.Text = _opcUa ? "" : string.Join(" · ", settings);
                _lastUiError = null;
                RefreshValues();
            }
            catch (Exception error) { ReportError(error); }
        }

        private static int ReadSetting(TextBox box, string name, int maximum)
        {
            if (!int.TryParse(box.Text, out int value) || value < 0 || value > maximum)
                throw new FormatException($"{name}请输入 0～{maximum} 之间的整数。");
            return value;
        }

        private async void ClearFaultsButton_Click(object sender, RoutedEventArgs args)
        {
            ResetFaultSettings();
            if (_simulator.IsOffline) await ChangeConnectionAsync(false);
            else RefreshValues();
        }

        private void ResetFaultSettings()
        {
            _restartTimer.Stop();
            _restartSeconds = 0;
            _restartCount = 0;
            _hasRequestRules = false;
            RestartSecondsBox.Text = DelayBox.Text = JitterBox.Text = TimeoutBox.Text = ErrorBox.Text = "0";
            BadAddressBox.Clear();
            if (_simulator is ModbusTcpSimulator modbus) modbus.Faults.Clear();
            if (_opcUa) OpcFaults.Clear();
            ActiveSettingsText.Text = "未启用持续故障";
            _lastUiError = null;
        }

        private void ReadTimeoutButton_Click(object sender, RoutedEventArgs args)
        {
            SetReadFault(ModbusReadFault.Timeout);
        }

        private void ReadDisconnectButton_Click(object sender, RoutedEventArgs args)
        {
            SetReadFault(ModbusReadFault.Disconnect);
        }

        private void ShortReadButton_Click(object sender, RoutedEventArgs args)
        {
            SetReadFault(ModbusReadFault.ShortResponse);
        }

        private void CorruptReadButton_Click(object sender, RoutedEventArgs args)
        {
            SetReadFault(ModbusReadFault.CorruptValue);
        }

        private void SetReadFault(ModbusReadFault fault)
        {
            if (_simulator is not ModbusTcpSimulator modbus) return;
            modbus.Faults.SetNextReadFault(fault);
            RefreshFaultStatus();
        }

        private void DropReplyButton_Click(object sender, RoutedEventArgs args)
        {
            if (_simulator is not ModbusTcpSimulator modbus) return;
            modbus.Faults.DropNextWriteReply();
            RefreshFaultStatus();
        }

        private void RefreshFaultStatus()
        {
            var summary = new List<string>();
            if (_opcUa && OpcFaults.GetSummary().Length > 0) summary.Add(OpcFaults.GetSummary());
            if (_simulator.IsOffline) summary.Add("已断线");
            if (_restartSeconds > 0) summary.Add(_simulator.IsOffline ? "周期重启暂停" : $"每 {_restartSeconds} 秒重启");
            if (_hasRequestRules) summary.Add("持续故障已启用");
            var faults = (_simulator as ModbusTcpSimulator)?.Faults;
            if (faults != null)
            {
                switch (faults.PendingRead)
                {
                    case ModbusReadFault.Timeout: summary.Add("下次读取超时"); break;
                    case ModbusReadFault.Disconnect: summary.Add("下次读取断线"); break;
                    case ModbusReadFault.ShortResponse: summary.Add("下次读取长度不足"); break;
                    case ModbusReadFault.CorruptValue: summary.Add("下次读取数据异常"); break;
                }
                if (faults.IsWriteReplyPending) summary.Add("下次写入丢确认");
            }
            FaultStatusText.Foreground = summary.Count == 0 ? Brushes.SlateGray : Brushes.SaddleBrown;
            if (summary.Count == 0) summary.Add("无待触发故障");
            if (_restartCount > 0) summary.Add($"已重启 {_restartCount} 次");
            if (faults?.Count > 0) summary.Add($"已注入 {faults.Count} 次，最近一次为{faults.LastFault}");
            FaultStatusText.Text = string.Join(" · ", summary);
        }
    }
}
