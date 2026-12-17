using InduLink.Web.WebSockets;

namespace DeviceSample;

public partial class MainForm
{
    private InduLinkWebSocketClient? _socket;

    private void Configure()
    {
        Text = "InduLink · WebSocket Client";
        hint.Text = "WebSocket 地址　连接后持续接收，意外断开自动重连";
        endpoint.Text = "ws://127.0.0.1:8090/ws/";
        target.Visible = address.Visible = false;
        _send = token => _socket!.SendTextAsync(payload.Text, token);
    }

    private async Task OpenAsync(CancellationToken token)
    {
        var report = CreateReporter();
        _socket = new InduLinkWebSocketClient(new InduLinkWebSocketClientOptions
        {
            Uri = new Uri(endpoint.Text),
            Origin = "http://127.0.0.1",
            AutoReconnect = true
        });
        _socket.Connected += (_, _) => report("已连接");
        _socket.Closed += (_, args) => report("连接关闭 " + args.Description);
        _socket.MessageReceived += (_, args) =>
            report(args.SessionId + " 收到 " + (args.Text ?? Convert.ToHexString(args.Payload)));
        await _socket.ConnectAsync(token);
    }

    private async Task ReleaseAsync()
    {
        using var socket = _socket;
        _socket = null;
        if (socket != null) await socket.CloseAsync(CancellationToken.None);
    }
}
