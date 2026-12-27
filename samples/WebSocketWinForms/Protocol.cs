using InduLink.Web.WebSockets;

namespace ProtocolSample;

public partial class MainForm
{
    private void ConfigureProtocol()
    {
        title_label.Text = "WebSocket";
        host_label.Text = "ws / wss URL";
        number_label.Visible = false;
        number_box.Visible = false;
        address_label.Visible = false;
        address_box.Visible = false;
        hint_label.Text = "等待服务端主动推送的第一条消息。收到后关闭连接，不发送业务消息。";
    }

    private async Task RunProtocolAsync(string host, string address, CancellationToken token)
    {
        var options = new InduLinkWebSocketClientOptions
        {
            Uri = new Uri(host),
            AutoReconnect = false
        };
        using var client = new InduLinkWebSocketClient(options);
        // 接收事件可能来自后台线程，让界面线程等待结果后再更新控件。
        var message = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        client.MessageReceived += (_, args) =>
            message.TrySetResult(args.Text ?? BitConverter.ToString(args.Payload));
        client.Closed += (_, _) =>
            message.TrySetException(new IOException("收到消息前连接已关闭。"));

        await client.ConnectAsync(token);
        status_label.Text = "已连接，等待第一条消息…";
        var text = await message.Task.WaitAsync(token);
        ShowResult(text);
        await client.CloseAsync(token);
    }
}
