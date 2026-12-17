using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace InduLink.Protocols.Mqtt;

public sealed partial class MqttClient
{
    /// <summary>本机记录的订阅过滤器快照，包含自动读取时建立的订阅，不代表服务端当前状态。</summary>
    public IReadOnlyList<string> SubscribedTopics => _subscriptions.Keys.OrderBy(topic => topic, StringComparer.Ordinal).ToArray();

    /// <summary>向指定主题发布 UTF-8 文本。沿用客户端 QoS 与保留设置，失败时不做业务重发。</summary>
    public Task PublishTextAsync(string topic, string text, CancellationToken token = default) =>
        SetAsync(topic, Encoding.UTF8.GetBytes(text), token);
}
