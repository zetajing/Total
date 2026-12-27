using InduLink.Protocols.Socket;
using InduLink.Runtime;
using InduLink.Transport;

namespace ProtocolSample;

public partial class MainForm
{
    private void ConfigureProtocol()
    {
        title_label.Text = "TCP Socket";
        host_label.Text = "服务器地址";
        number_label.Text = "端口";
        number_box.Value = 9000;
        address_label.Text = "帧长（字节）";
        address_box.Text = "8";
        hint_label.Text = "定长接收示例。服务器主动发送数据，按十六进制显示，不主动发送命令。";
    }

    private async Task RunProtocolAsync(string host, string address, CancellationToken token)
    {
        int port = (int)number_box.Value;
        const int MAX_FRAME = 4096;
        if (!int.TryParse(address, out int length) || length < 1 || length > MAX_FRAME)
            throw new ArgumentException("帧长范围为 1 到 4096 字节。");

        var options = new SocketBridgeClientOptions
        {
            DeviceId = "tcp-sample",
            Transport = new TcpTransportOptions { Host = host, Port = port }
        };
        await using var client = new SocketBridgeClient(options, new FixedFrameReader());
        await client.ConnectAsync(token);
        status_label.Text = "已连接，等待服务器发送一帧…";
        var bytes = await client.ReadByteArrayAsync("frame", (ushort)length, token);
        ShowResult(BitConverter.ToString(bytes));
    }
}
