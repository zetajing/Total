using System.Net;
using InduLink.Protocols.Socket;

namespace TcpSample;

public partial class MainForm
{
    private sealed record Peer(Guid Id, string Name)
    {
        public override string ToString() => Name;
    }

    private void ConfigureWindow()
    {
        Text = "InduLink · TCP Server";
        title.Text = "TCP 服务端";
        host_label.Text = "监听 IP";
        start.Text = "启动监听";
        reconnect.Visible = false;
    }

    private TcpMessageEndpoint CreateEndpoint(TcpMessageOptions options)
    {
        if (!IPAddress.TryParse(host.Text.Trim(), out var address))
            throw new ArgumentException("请输入本机网卡的 IP 地址。");
        return new TcpMessageServer(address, (int)port.Value, options);
    }

    private static Task StartAsync(TcpMessageEndpoint endpoint, CancellationToken token)
    {
        return ((TcpMessageServer)endpoint).StartAsync(token);
    }

    private bool CanSend(TcpMessageEndpoint? endpoint)
    {
        return endpoint is TcpMessageServer { ClientCount: > 0 } && peers.SelectedItem is Peer;
    }

    private Task SendAsync(TcpMessageEndpoint endpoint, byte[] data, CancellationToken token)
    {
        var server = (TcpMessageServer)endpoint;
        var target = peers.SelectedItem as Peer ?? throw new InvalidOperationException("请先选择客户端。");
        if (target.Id == Guid.Empty)
            return server.BroadcastAsync(data, token);
        return server.SendAsync(target.Id, data, token);
    }

    private void UpdateStatus(TcpMessageEndpoint? endpoint)
    {
        var server = endpoint as TcpMessageServer;
        var sessions = server?.Sessions ?? Array.Empty<TcpMessageSession>();
        status.Text = server?.LocalEndPoint == null
            ? "已停止"
            : $"监听 {server.LocalEndPoint}    ·    {sessions.Count} 个连接";

        // 用会话 ID 保留选择。旧连接离开后禁止自动切换到其他设备或广播。
        var selected = peers.SelectedItem as Peer;
        var previous = peers.Items.OfType<Peer>().Select(peer => peer.Id).ToHashSet();
        previous.Remove(Guid.Empty);
        if (!previous.SetEquals(sessions.Select(session => session.Id)))
        {
            peers.Items.Clear();
            foreach (var session in sessions)
                peers.Items.Add(new Peer(session.Id, session.RemoteEndPoint.ToString()));
            if (sessions.Count > 0)
                peers.Items.Add(new Peer(Guid.Empty, "广播到全部在线客户端"));
            peers.SelectedItem = peers.Items.OfType<Peer>().FirstOrDefault(peer => peer.Id == selected?.Id);
        }

        var current = sessions.FirstOrDefault(session => session.Id == selected?.Id);
        counters.Text = current == null
            ? "选择客户端查看本次连接的收发统计"
            : $"接收 {current.BytesReceived:N0} B     发送 {current.BytesSent:N0} B";
    }
}
