using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Diagnostics;

namespace InduLink.Protocols.Mqtt;

/// <summary>按客户端和请求编号合并并发写入。只淘汰已过期的结果，不提前淘汰执行中的命令。</summary>
internal sealed class MqttWriteCache
{
    private sealed class Entry(string signature)
    {
        public string Signature { get; } = signature;
        public TaskCompletionSource<object> Result { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private readonly Dictionary<(string Client, string Id), Entry> _entries = new();
    private readonly Queue<((string Client, string Id) Key, long Completed)> _completed = new();
    private readonly int _capacity;
    private readonly TimeSpan _duration;
    private readonly IInduLinkLogger _logger;

    public MqttWriteCache(int capacity, TimeSpan duration, IInduLinkLogger logger)
    {
        _capacity = capacity;
        _duration = duration;
        _logger = logger;
    }

    public async Task<object> ExecuteAsync(string client, string id, string signature,
        Func<Task<object>> write, CancellationToken token)
    {
        var key = (client, id);
        Entry entry;
        bool owner;
        lock (_entries)
        {
            while (_completed.TryPeek(out var oldest) && Stopwatch.GetElapsedTime(oldest.Completed) >= _duration)
                _entries.Remove(_completed.Dequeue().Key);

            owner = !_entries.TryGetValue(key, out entry);
            if (owner)
            {
                if (_entries.Count >= _capacity)
                    return MqttTagGatewayBridge.CommandError(id, "command_cache_full", "No free command cache slots.");
                _entries.Add(key, entry = new Entry(signature));
            }
            else if (entry.Signature != signature)
                return MqttTagGatewayBridge.CommandError(id, "correlation_conflict", "Correlation ID already used for different items.");
        }

        if (!owner) return await entry.Result.Task.WaitAsync(token).ConfigureAwait(false);

        // 不持锁执行设备 I/O。即使底层在写出后抛错，也不能让相同请求再次触发设备。
        object result;
        try
        {
            result = await write().ConfigureAwait(false);
        }
        catch (Exception error)
        {
            result = MqttTagGatewayBridge.CommandError(id, "write_uncertain", "The write outcome could not be confirmed.");
            _logger.Error("MQTT write outcome could not be confirmed.", error);
        }
        lock (_entries)
        {
            entry.Result.SetResult(result);
            _completed.Enqueue((key, Stopwatch.GetTimestamp()));
        }
        token.ThrowIfCancellationRequested();
        return result;
    }
}
