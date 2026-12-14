using System;
using System.Collections.Generic;
using InduLink.Abstractions;

namespace InduLink.Runtime;

internal sealed class DeviceSampleCache
{
    private readonly Dictionary<string, DataValue> _samples;
    private readonly Dictionary<string, InduLinkTag> _tags =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly object _sync = new();

    public DeviceSampleCache(ProtocolKind protocol, IEnumerable<InduLinkTag> tags)
    {
        _samples = new Dictionary<string, DataValue>(ProtocolAddressComparer.ForProtocol(protocol));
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
            foreach (var sample in values)
            {
                // 原生订阅可能仅推送一个变化点，不能用下标匹配整张点表。
                var value = sample.Value is Array array ? array.Clone() : sample.Value;
                _samples[sample.Address] = new DataValue(
                    sample.Address, sample.DataType, value, null, sample.Quality,
                    sample.Timestamp, sample.ErrorMessage);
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
            if (sample.DataType != tag.DataType || sample.Quality != QualityStatus.Good)
                return false;

            var age = DateTimeOffset.UtcNow - sample.Timestamp;
            if (age < TimeSpan.Zero || age > max_age || sample.Value is not TValue typed)
                return false;

            // 调用方修改数组不能污染下一次读取。
            value = typed is Array array ? (TValue)array.Clone() : typed;
            return true;
        }
    }
}
