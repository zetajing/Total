using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Exceptions;

namespace InduLink.Protocols.Mqtt;

public sealed partial class MqttClient
{
    private sealed record TopicSample(byte[] Payload, DateTimeOffset ReceivedUtc);

    private readonly object _cache_sync = new();
    private readonly Dictionary<string, TopicSample> _samples = new(StringComparer.Ordinal);
    private readonly Queue<string> _cache_order = new();
    private readonly Dictionary<string, TaskCompletionSource<TopicSample>> _waiters =
        new(StringComparer.Ordinal);

    private async Task<TopicSample> GetSampleAsync(string key, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        TaskCompletionSource<TopicSample> waiter;
        lock (_cache_sync)
        {
            // 检查与登记必须同时完成，否则可能错过恰好到达的一条非保留消息。
            if (_samples.TryGetValue(key, out var sample)) return sample;
            waiter = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiters.Add(key, waiter);
        }

        try
        {
            await SubscribeInternalAsync(key, ToQos(), token).ConfigureAwait(false);
            _subscriptions[key] = ToQos();
            var sample = await waiter.Task.WaitAsync(token).ConfigureAwait(false);
            return sample ?? throw new InduLinkConnectionException("MQTT 等待消息时连接已断开。");
        }
        finally
        {
            lock (_cache_sync) _waiters.Remove(key);
        }
    }

    private void StoreSample(string topic, TopicSample sample)
    {
        lock (_cache_sync)
        {
            if (!_samples.ContainsKey(topic)) _cache_order.Enqueue(topic);
            _samples[topic] = sample;
            while (_samples.Count > _options.MaxCachedTopics)
                _samples.Remove(_cache_order.Dequeue());

            if (_waiters.TryGetValue(topic, out var waiter)) waiter.TrySetResult(sample);
        }
    }

    private void ResetSamples()
    {
        lock (_cache_sync)
        {
            // 只保留订阅配置。新连接必须等到实际收到新消息才能报告有效数据。
            _samples.Clear();
            _cache_order.Clear();
            foreach (var waiter in _waiters.Values) waiter.TrySetResult(null);
            _waiters.Clear();
        }
    }
}
