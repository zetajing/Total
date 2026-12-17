using InduLink.Protocols.Socket;

namespace TcpSample;

public partial class MainForm
{
    private void ConfigureWindow()
    {
        Text = "InduLink · TCP Client";
        title.Text = "TCP 客户端";
        host_label.Text = "服务端 IP 或主机名";
        start.Text = "连接";
        stop.Text = "断开";
        peer_label.Visible = false;
        peers.Visible = false;
    }

    private TcpMessageEndpoint CreateEndpoint(TcpMessageOptions options)
    {
        return new TcpMessageClient(host.Text.Trim(), (int)port.Value, options);
    }

    private static Task StartAsync(TcpMessageEndpoint endpoint, CancellationToken token)
    {
        return ((TcpMessageClient)endpoint).ConnectAsync(token);
    }

    private static bool CanSend(TcpMessageEndpoint? endpoint)
    {
        return endpoint is TcpMessageClient { IsConnected: true };
    }

    private static Task SendAsync(TcpMessageEndpoint endpoint, byte[] data, CancellationToken token)
    {
        return ((TcpMessageClient)endpoint).SendAsync(data, token);
    }

    private void UpdateStatus(TcpMessageEndpoint? endpoint)
    {
        var client = endpoint as TcpMessageClient;
        var session = client?.Session;
        if (session == null)
        {
            status.Text = client?.IsReconnecting == true ? "正在重连" : "未连接";
            counters.Text = "";
            return;
        }

        status.Text = $"已连接  {session.RemoteEndPoint}";
        counters.Text = $"接收 {session.BytesReceived:N0} B     发送 {session.BytesSent:N0} B";
    }
}
