using System;
using System.Collections.Generic;
using System.Linq;
using BeckhoffClient = TwinCAT.Ads.AdsClient;

namespace InduLink.Protocols.Ads;

internal sealed class AdsHandleCache
{
    private readonly object _sync = new();
    private readonly Dictionary<string, uint> _handles = new(StringComparer.OrdinalIgnoreCase);
    private BeckhoffClient _owner;

    public void Attach(BeckhoffClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        lock (_sync)
        {
            if (_owner != null)
                throw new InvalidOperationException("ADS 旧连接尚未释放句柄。");
            _owner = client;
        }
    }

    public bool TryGet(BeckhoffClient client, string address, out uint handle)
    {
        lock (_sync)
        {
            handle = default;
            return _owner != null && ReferenceEquals(_owner, client)
                && _handles.TryGetValue(address, out handle);
        }
    }

    public bool TryAdd(BeckhoffClient client, string address, uint handle)
    {
        lock (_sync)
        {
            // 驱动创建句柄期间可能已断线，迟到的结果不能进入下一条连接。
            return _owner != null && ReferenceEquals(_owner, client)
                && _handles.TryAdd(address, handle);
        }
    }

    public KeyValuePair<string, uint>[] Detach(BeckhoffClient client)
    {
        lock (_sync)
        {
            // 新连接探测失败时也会执行清理，只有原连接可以取走自己的句柄。
            if (!ReferenceEquals(_owner, client))
                return Array.Empty<KeyValuePair<string, uint>>();

            _owner = null;
            var handles = _handles.ToArray();
            _handles.Clear();
            return handles;
        }
    }
}
