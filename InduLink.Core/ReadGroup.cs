using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;

namespace InduLink.Runtime;

public static partial class InduLinkClientQuickExtensions
{
    /// <summary>为当前设备建立可重复读取的点位组，不改变连接状态。</summary>
    public static ReadGroup CreateReadGroup(this IInduLinkClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        return new ReadGroup(client);
    }
}

public sealed class ReadGroup
{
    private readonly IInduLinkClient _client;
    private readonly List<InduLinkTag> _tags = new();
    private readonly HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _sync = new();

    internal ReadGroup(IInduLinkClient client)
    {
        _client = client;
    }

    /// <summary>可直接加入已有的命名点位，包括日期、时间和宽字符串。</summary>
    public void Add(InduLinkTag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentException.ThrowIfNullOrWhiteSpace(tag.Name, nameof(tag));
        lock (_sync)
        {
            if (!_names.Add(tag.Name))
                throw new ArgumentException($"点位名称重复：{tag.Name}", nameof(tag));
            _tags.Add(tag);
        }
    }

    public void AddBool(string name, string address)
        => Add(Tag.Bool(address, name));

    public void AddInt16(string name, string address)
        => Add(Tag.Int16(address, name));

    public void AddUInt16(string name, string address)
        => Add(Tag.UInt16(address, name));

    public void AddInt32(string name, string address)
        => Add(Tag.Int32(address, name));

    public void AddUInt32(string name, string address)
        => Add(Tag.UInt32(address, name));

    public void AddInt64(string name, string address)
        => Add(Tag.Int64(address, name));

    public void AddUInt64(string name, string address)
        => Add(Tag.UInt64(address, name));

    public void AddFloat(string name, string address)
        => Add(Tag.Float(address, name));

    public void AddDouble(string name, string address)
        => Add(Tag.Double(address, name));

    public void AddByte(string name, string address)
        => Add(Tag.Byte(address, name));

    public void AddString(string name, string address, ushort length)
        => Add(Tag.String(address, length, name));

    public void AddBytes(string name, string address, ushort length)
        => Add(Tag.Bytes(address, length, name));

    /// <summary>容量只填写 PLC 声明的字符数，两个头字节由 S7 协议处理。</summary>
    public void AddS7String(string name, string address, ushort capacity)
        => Add(Tag.S7String(address, capacity, name));

    public Task<InduLinkTagReadResult> ReadAsync(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        InduLinkTag[] tags;
        lock (_sync)
        {
            if (_tags.Count == 0)
                throw new InvalidOperationException("请先添加至少一个点位。");

            // 读取期间新增的点位从下一批生效，通信等待期间不持锁。
            tags = _tags.ToArray();
        }
        return _client.ReadManyAsync(tags, token);
    }
}

public sealed partial class InduLinkTagReadResult
{
    // 沿用按名称读取的质量检查，坏值不能静默变成 0 或 false。
    public bool GetBool(string name) => GetByName<bool>(name);

    public bool TryGetBool(string name, out bool value)
        => TryGetByName(name, out value);

    public short GetInt16(string name) => GetByName<short>(name);

    public bool TryGetInt16(string name, out short value)
        => TryGetByName(name, out value);

    public ushort GetUInt16(string name) => GetByName<ushort>(name);

    public bool TryGetUInt16(string name, out ushort value)
        => TryGetByName(name, out value);

    public int GetInt32(string name) => GetByName<int>(name);

    public bool TryGetInt32(string name, out int value)
        => TryGetByName(name, out value);

    public uint GetUInt32(string name) => GetByName<uint>(name);

    public bool TryGetUInt32(string name, out uint value)
        => TryGetByName(name, out value);

    public long GetInt64(string name) => GetByName<long>(name);

    public bool TryGetInt64(string name, out long value)
        => TryGetByName(name, out value);

    public ulong GetUInt64(string name) => GetByName<ulong>(name);

    public bool TryGetUInt64(string name, out ulong value)
        => TryGetByName(name, out value);

    public float GetFloat(string name) => GetByName<float>(name);

    public bool TryGetFloat(string name, out float value)
        => TryGetByName(name, out value);

    public double GetDouble(string name) => GetByName<double>(name);

    public bool TryGetDouble(string name, out double value)
        => TryGetByName(name, out value);

    public byte GetByte(string name) => GetByName<byte>(name);

    public bool TryGetByte(string name, out byte value)
        => TryGetByName(name, out value);

    public string GetString(string name) => GetByName<string>(name);

    public bool TryGetString(string name, out string value)
        => TryGetByName(name, out value);

    public byte[] GetBytes(string name) => GetByName<byte[]>(name);

    public bool TryGetBytes(string name, out byte[] value)
        => TryGetByName(name, out value);
}
