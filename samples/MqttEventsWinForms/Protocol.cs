using System.Text;
using InduLink.Protocols.Mqtt;

namespace DeviceSample;

public partial class MainForm
{
    private MqttClient? _client;

    private void Configure()
    {
        Text = "InduLink · MQTT 订阅和发布";
        hint.Text = "本机测试 Broker 主机 / 端口 / 下方输入 UTF-8 消息与主题（可编辑），启动后自动订阅";
        endpoint.Text = "127.0.0.1";
        address.Text = "1883";
        target.DropDownStyle = ComboBoxStyle.DropDown;
        target.Text = "demo/barcode";
        send.Text = "发布";
        alternate.Text = "订阅/取消";
        _send = token => _client!.PublishTextAsync(target.Text, payload.Text, token);
        _alternate = ToggleTopicAsync;
    }

    private async Task OpenAsync(CancellationToken token)
    {
        var report = CreateReporter();
        _client = new MqttClient(new MqttClientOptions
        {
            DeviceId = "sample-mqtt",
            Host = endpoint.Text,
            Port = int.Parse(address.Text),
            ClientId = "sample-" + Guid.NewGuid().ToString("N"),
            AutoReconnect = true
        });
        _client.ConnectionChanged += (_, args) => report($"已连接 {args.IsConnected}  {args.Reason}");
        _client.MessageReceived += (_, args) => report(
            $"{args.ReceivedUtc:HH:mm:ss.fff} UTC  {args.Topic}  QoS {args.QualityOfService}  Retain {args.Retain}  " +
            Encoding.UTF8.GetString(args.Payload));
        await _client.ConnectAsync(token);
        await ToggleTopicAsync(token);
    }

    private async Task ToggleTopicAsync(CancellationToken token)
    {
        string topic = target.Text;
        var client = _client!;
        if (client.SubscribedTopics.Contains(topic))
            await client.UnsubscribeTopicAsync(topic, token);
        else
            await client.SubscribeTopicAsync(topic, token);
        target.Items.Clear();
        foreach (var filter in client.SubscribedTopics) target.Items.Add(filter);
        target.Text = topic;
        Log("订阅列表 " + string.Join(", ", client.SubscribedTopics));
    }

    private async Task ReleaseAsync()
    {
        await using var client = _client;
        _client = null;
    }
}
