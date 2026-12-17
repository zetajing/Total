using InduLink.Web.WebSockets;

namespace DeviceSample;

public partial class MainForm
{
    private InduLinkWebSocketServer? _socket;

    private void Configure()
    {
        Text = "InduLink · WebSocket Server";
        hint.Text = "本机 HTTP 前缀 / 路径　下方输入文本并选择目标，广播发给所有连接";
        endpoint.Text = "http://127.0.0.1:8090/";
        address.Text = "/ws/";
        target.DropDown += (_, _) =>
        {
            target.Items.Clear();
            if (_socket == null) return;
            foreach (var session in _socket.Sessions) target.Items.Add(session.Id);
        };
        _send = SendOneAsync;
        _alternate = token => _socket!.BroadcastTextAsync(payload.Text, token);
    }

    private Task SendOneAsync(CancellationToken token)
    {
        if (target.SelectedItem is not string id) throw new InvalidOperationException("请先选择连接");
        return _socket!.SendTextAsync(id, payload.Text, token);
    }

    private async Task OpenAsync(CancellationToken token)
    {
        var report = CreateReporter();
        _socket = new InduLinkWebSocketServer(new InduLinkWebSocketServerOptions
        {
            ListenPrefix = endpoint.Text,
            WebSocketPath = address.Text,
            RequireApiKey = false,
            AllowedOrigins = { "http://127.0.0.1" }
        });
        if (!new Uri(endpoint.Text).IsLoopback) throw new ArgumentException("无密钥示例只允许回环地址");
        _socket.SessionConnected += (_, args) => report("上线 " + args.Session.Id);
        _socket.SessionClosed += (_, args) => report("下线 " + args.SessionId);
        _socket.MessageReceived += (_, args) =>
            report(args.SessionId + " 收到 " + (args.Text ?? Convert.ToHexString(args.Payload)));
        await _socket.StartAsync(token);
    }

    private async Task ReleaseAsync()
    {
        using var socket = _socket;
        _socket = null;
        if (socket != null) await socket.StopAsync(CancellationToken.None);
    }
}
