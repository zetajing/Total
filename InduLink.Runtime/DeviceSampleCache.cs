using System;
using System.Collections.Generic;
using InduLink.Abstractions;

namespace InduLink.Runtime;

internal sealed class DeviceSampleCache
{
    private readonly record struct Sample(
        DataType Type, object Value, DateTimeOffset Timestamp, TimeSpan InitialAge, long Received);

    private readonly TimeProvider _clock;
    private readonly Dictionary<string, Sample> _samples;
    private readonly Dictionary<string, InduLinkTag> _tags =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly object _sync = new();

    public DeviceSampleCache(
        ProtocolKind protocol, IEnumerable<InduLinkTag> tags, TimeProvider clock = null)
    {
        _clock = clock ?? TimeProvider.System;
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
