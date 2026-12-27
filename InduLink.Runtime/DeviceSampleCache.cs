using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Exceptions;

namespace InduLink.Runtime;

internal sealed class DeviceSampleCache
{
    private readonly record struct Sample(
        DataType Type, object Value, DateTimeOffset Timestamp, TimeSpan InitialAge, long Received);

    private sealed class Refresh
    {
        public bool HasNotification { get; set; }
        public TaskCompletionSource<bool> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private readonly Dictionary<string, Refresh> _pending;
    private readonly CancellationToken _lifetime;
    private readonly TimeProvider _clock;
    private readonly Dictionary<string, Sample> _samples;
    private readonly Dictionary<string, InduLinkTag> _tags =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly object _sync = new();

    public DeviceSampleCache(
        ProtocolKind protocol, IEnumerable<InduLinkTag> tags, TimeProvider clock = null,
        CancellationToken lifetime = default)
    {
        _clock = clock ?? TimeProvider.System;
        _lifetime = lifetime;
        _pending = new Dictionary<string, Refresh>(ProtocolAddressComparer.ForProtocol(protocol));
        _samples = new Dictionary<string, Sample>(ProtocolAddressComparer.ForProtocol(protocol));
        foreach (var tag in tags)
        {
            if (!string.IsNullOrWhiteSpace(tag.Name))
                _tags[tag.Name] = tag;
        }
    }

    public void Update(IReadOnlyList<DataValue> values)
    {
        lock (_sync)
        {
            var received = _clock.GetTimestamp();
            var now = _clock.GetUtcNow();
            foreach (var sample in values)
            {
                // 原生订阅可能仅推送一个变化点，不能用下标匹配整张点表。
                if (_pending.TryGetValue(sample.Address, out var refresh))
                    refresh.HasNotification = true;
                var age = now - sample.Timestamp;
                if (age < TimeSpan.Zero || sample.Quality != QualityStatus.Good)
                {
                    // 未来时间不能等系统时钟追上后突然变成有效值，也不能回退到旧值。
                    _samples.Remove(sample.Address);
                    continue;
                }

                var value = sample.Value is Array array ? array.Clone() : sample.Value;
                _samples[sample.Address] = new Sample(
                    sample.DataType, value, sample.Timestamp, age, received);
            }
        }
    }

    public async Task<TValue> ReadOrRefreshAsync<TValue>(
        InduLinkConfiguredClient device, InduLinkTag tag, TimeSpan max_age, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Refresh refresh;
        bool is_owner;
        lock (_sync)
        {
            if (TryGetFresh(tag.Name, max_age, out TValue cached)) return cached;
            is_owner = !_pending.TryGetValue(tag.Address, out refresh);
            if (is_owner)
            {
                refresh = new Refresh();
                _pending.Add(tag.Address, refresh);
            }
        }

        // 调用方只取消自己的等待，底层读取归本次宿主运行周期所有。
        if (is_owner) _ = RefreshAsync(device, tag, refresh);
        await refresh.Completion.Task.WaitAsync(token).ConfigureAwait(false);
        if (TryGetFresh(tag.Name, max_age, out TValue value)) return value;
        throw new InduLinkProtocolException($"点位 {tag.Name} 刷新后质量、时效或类型不符合要求。");
    }

    private async Task RefreshAsync(
        InduLinkConfiguredClient device, InduLinkTag tag, Refresh refresh)
    {
        try
        {
            var result = await device.ReadAsync(tag.Name, _lifetime).ConfigureAwait(false);
            lock (_sync)
            {
                // 订阅在等待期间已更新时，以通知为准，坏质量也不能被迟到结果覆盖。
                if (!refresh.HasNotification) Update(new[] { result });
                _pending.Remove(tag.Address);
            }
            refresh.Completion.TrySetResult(true);
        }
        catch (OperationCanceledException error)
        {
            lock (_sync) _pending.Remove(tag.Address);
            refresh.Completion.TrySetCanceled(error.CancellationToken);
        }
        catch (Exception error)
        {
            lock (_sync) _pending.Remove(tag.Address);
            refresh.Completion.TrySetException(error);
            _ = refresh.Completion.Task.Exception;
        }
    }

    public bool TryGetFresh<TValue>(string name, TimeSpan max_age, out TValue value)
    {
        value = default;
        if (!_tags.TryGetValue(name, out var tag)) return false;
        lock (_sync)
        {
            if (!_samples.TryGetValue(tag.Address, out var sample)) return false;
            if (sample.Type != tag.DataType || sample.Value is not TValue typed)
                return false;

            // 系统校时回拨不能延长样本寿命。初始传输耗时也要计入有效期。
            var age = _clock.GetUtcNow() - sample.Timestamp;
            if (age < TimeSpan.Zero || age > max_age || sample.InitialAge > max_age)
                return false;
            if (_clock.GetElapsedTime(sample.Received) > max_age - sample.InitialAge)
                return false;

            // 调用方修改数组不能污染下一次读取。
            value = typed is Array array ? (TValue)array.Clone() : typed;
            return true;
        }
    }
}
