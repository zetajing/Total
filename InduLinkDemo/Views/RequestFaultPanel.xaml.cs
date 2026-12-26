using System;
using System.Windows;
using System.Windows.Controls;
using InduLink.Simulation;

namespace InduLinkDemo.Views
{
    public partial class RequestFaultPanel : UserControl
    {
        private SimulationRequestFaults _faults;
        private Snap7Simulator _snap7;
        private OpcUaSimulator _opc;
        private string _settings;
        internal event EventHandler StateChanged;

        public RequestFaultPanel()
        {
            InitializeComponent();
        }

        internal void Attach(Snap7Simulator simulator)
        {
            _snap7 = simulator;
            _faults = simulator.Faults;
            InitializePanel(false);
        }

        internal void Attach(OpcUaSimulator simulator)
        {
            _opc = simulator;
            _faults = simulator.Faults;
            InitializePanel(true);
        }

        private void InitializePanel(bool isOpcUa)
        {
            TargetLabel.Text = isOpcUa ? "故障点位" : "DB1 故障字节";
            WriteButton.Content = isOpcUa ? "下一次写入后报超时" : "下一次写入丢确认";
            HintText.Text = isOpcUa
                ? "仅模拟点位读写。断开会关闭当前会话，超时返回 BadTimeout。订阅采样不受读故障影响。"
                : "仅模拟变量读写。丢确认时 DB1 已更新，请重连读回，避免重复下发。";
            Clear();
        }

        internal void Clear()
        {
            DelayBox.Text = JitterBox.Text = TimeoutBox.Text = ErrorBox.Text = "0";
            _settings = "";
            TargetBox.Clear();
            _snap7?.SetBadReadByte(null);
            _opc?.SetBadReadNode(null);
            _faults?.Clear();
        }

        internal void Apply()
        {
            if (!int.TryParse(DelayBox.Text, out int delay) || !int.TryParse(JitterBox.Text, out int jitter) ||
                !int.TryParse(TimeoutBox.Text, out int timeout) || !int.TryParse(ErrorBox.Text, out int error))
                throw new FormatException("延迟和概率请输入整数。");
            var target = TargetBox.Text.Trim();
            if (delay is < 0 or > 60000 || jitter is < 0 or > 60000 || timeout is < 0 or > 100 ||
                error < 0 || error > 100 - timeout)
                throw new FormatException("延迟和随机上限均为 0～60000 ms，概率非负且合计不超过 100%。");
            if (_snap7 != null)
            {
                if (target.Length == 0) _snap7.SetBadReadByte(null);
                else if (ushort.TryParse(target, out ushort offset)) _snap7.SetBadReadByte(offset);
                else throw new FormatException("DB1 故障字节请输入 0～65535 的偏移或留空。");
            }
            _opc?.SetBadReadNode(target);
            _faults.Configure(delay, jitter, timeout, error);
            _settings = delay + jitter + timeout + error == 0
                ? "" : $"延迟 {delay}～{delay + jitter} ms，超时 {timeout}%，异常 {error}%";
            if (target.Length > 0) _settings += $"  故障位置 {target}";
        }

        internal string GetSummary()
        {
            if (_faults == null) return "";
            var pending = _faults.PendingRead switch
            {
                SimulationReadFault.Timeout => "下次读超时",
                SimulationReadFault.Disconnect => "下次读断线",
                SimulationReadFault.ShortResponse => "下次读结果不完整",
                SimulationReadFault.CorruptValue => "下次读数据异常",
                SimulationReadFault.DeviceError => "下次读设备故障",
                _ => ""
            };
            var result = _settings + "  " + pending;
            if (_faults.IsWriteReplyPending) result += "  等待写入";
            if (_faults.Count > 0) result += $"  已注入 {_faults.Count} 次，最近一次为{_faults.LastFault}";
            return result.Trim();
        }

        private void SetRead(SimulationReadFault fault)
        {
            _faults.SetNextReadFault(fault);
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        private void Timeout_Click(object sender, RoutedEventArgs args) => SetRead(SimulationReadFault.Timeout);
        private void Disconnect_Click(object sender, RoutedEventArgs args) => SetRead(SimulationReadFault.Disconnect);
        private void Short_Click(object sender, RoutedEventArgs args) => SetRead(SimulationReadFault.ShortResponse);
        private void Corrupt_Click(object sender, RoutedEventArgs args) => SetRead(SimulationReadFault.CorruptValue);
        private void Error_Click(object sender, RoutedEventArgs args) => SetRead(SimulationReadFault.DeviceError);

        private void Write_Click(object sender, RoutedEventArgs args)
        {
            _faults.DropNextWriteReply();
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
