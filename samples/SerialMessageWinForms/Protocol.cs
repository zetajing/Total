using InduLink.Protocols.Socket;
using InduLink.Transport;

namespace DeviceSample;

public partial class MainForm
{
    private SerialMessageClient? _serial;

    private void Configure()
    {
        Text = "InduLink · 串口收发";
        hint.Text = "串口 / 波特率（8N1，读故障自动重开） / 负载 / 分帧模式";
        endpoint.Text = "COM3";
        address.Text = "9600";
        target.Items.AddRange(new object[] { "CRLF", "原始", "空闲 100 ms", "固定 8 字节" });
        target.SelectedIndex = 0;
        send.Text = "发送文本";
        alternate.Text = "发送 HEX";
        _send = token => _serial!.SendTextAsync(payload.Text, token);
        _alternate = token => _serial!.SendHexAsync(payload.Text, token);
    }

    private async Task OpenAsync(CancellationToken token)
    {
        target.Enabled = false;
        var report = CreateReporter();
        _serial = new SerialMessageClient(endpoint.Text, int.Parse(address.Text))
        {
            AutoReconnect = true,
            Framer = target.SelectedIndex switch
            {
                0 => new DelimiterMessageFramer(new byte[] { 13, 10 }, 65536),
                3 => new FixedLengthMessageFramer(8),
                _ => null
            },
            IdleFrameMilliseconds = target.SelectedIndex == 2 ? 100 : 0
        };
        _serial.MessageReceived += (_, message) => report($"{message.Text}  HEX {message.Hex}");
        _serial.Error += (_, error) => report(error.Message);
        _serial.ConnectionChanged += (_, online) => report(online ? "串口已打开" : "串口已断开");
        await _serial.OpenAsync(token);
    }

    private async Task ReleaseAsync()
    {
        target.Enabled = true;
        if (_serial == null) return;
        await _serial.DisposeAsync();
        Log($"接收 {_serial.BytesReceived} B，发送 {_serial.BytesSent} B");
        _serial = null;
    }
}
