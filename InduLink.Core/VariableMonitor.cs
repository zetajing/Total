#nullable enable
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;

namespace InduLink.Runtime;

/// <summary>相邻两次有效采样的变化，第一次有效采样仅建立基准。</summary>
public sealed class MonitorChange<T> : EventArgs where T : struct
{
    internal MonitorChange(T previous, T current)
    {
        OldValue = previous;
        NewValue = current;
    }

    /// <summary>上一有效值。</summary>
    public T OldValue { get; }
    /// <summary>本次有效值。</summary>
    public T NewValue { get; }
}

/// <summary>单变量监控。只拥有订阅，不负责关闭设备。回调在后台执行。</summary>
public sealed class VariableMonitor<T> : IAsyncDisposable where T : struct
{
    private readonly IInduLinkClient _client;
    private readonly object _sync = new();
    private readonly TimeSpan? _max_age;
    private string _id = "";
    private Task? _stop;
    private volatile bool _stopped;
    private long _generation;
    private long Generation => (_client as InduLinkClientBase)?.ConnectionGeneration ?? 0;
    private DataValue? _sample;

    internal VariableMonitor(IInduLinkClient client, int interval_ms)
    {
        _client = client;
        // 原生通知可能只在变化时发送，安静不等于掉线。
        if (client is not INativeSubscriptionClient)
            _max_age = TimeSpan.FromMilliseconds(3L * interval_ms);
    }

    /// <summary>每次收到采样都会通知，包括质量异常的采样。</summary>
    public event EventHandler<SubscriptionEvent>? SampleReceived;
    /// <summary>相邻有效采样不同时通知。</summary>
    public event EventHandler<MonitorChange<T>>? ValueChanged;
    /// <summary>仅布尔变量由假变真时通知。</summary>
    public event EventHandler? RisingEdge;
    /// <summary>仅布尔变量由真变假时通知。</summary>
    public event EventHandler? FallingEdge;
    /// <summary>最后一次原始样本，可能为空、过期或质量异常。</summary>
    public DataValue? LastSample { get { lock (_sync) return _sample; } }
    /// <summary>上次采样时间，未收到数据时为空。</summary>
    public DateTimeOffset? LastUpdatedUtc => LastSample?.Timestamp.ToUniversalTime();
    /// <summary>轮询超过三个周期未更新，或尚无数据。原生订阅按质量和连接判断。</summary>
    public bool IsExpired { get { lock (_sync) return Expired(); } }
    /// <summary>当前能否取到有效值。</summary>
    public bool IsValid => Value.HasValue;
    /// <summary>断线、过期、停止、类型或质量异常时返回空。</summary>
    public T? Value
    {
        get
        {
            lock (_sync) return Valid() ? (T)_sample!.Value : null;
        }
    }

    private bool Expired() => _sample == null ||
        (_max_age.HasValue && DateTimeOffset.UtcNow - _sample.Timestamp > _max_age.Value);

    private bool Valid() => !_stopped && _client.IsConnected && !Expired() &&
        _sample!.Quality == QualityStatus.Good && _sample.Value is T &&
        Generation == _generation;

    internal async Task StartAsync(string address, DataType type, int interval_ms, CancellationToken token)
    {
        var point = new ReadRequest(_client.DeviceId, address, type);
        var request = new SubscriptionRequest(Guid.NewGuid().ToString("N"), _client.DeviceId,
            new[] { point }, TimeSpan.FromMilliseconds(interval_ms), false);
        _id = await _client.SubscribeAsync(request, Receive, token).ConfigureAwait(false);
    }

    private void Receive(object? sender, SubscriptionEvent args)
    {
        MonitorChange<T>? change = null;
        lock (_sync)
        {
            if (_stopped) return;
            var previous = Valid() ? (T?)_sample!.Value : null;
            _sample = args.Values.Count == 1 ? args.Values[0] : null;
            _generation = Generation;
            if (previous.HasValue && Valid() && !previous.Value.Equals(_sample!.Value))
                change = new MonitorChange<T>(previous.Value, (T)_sample.Value);
        }

        Notify(SampleReceived, args);
        if (change == null || _stopped) return;
        Notify(ValueChanged, change);
        if (change.NewValue is bool level && !_stopped)
        {
            var handlers = level ? RisingEdge : FallingEdge;
            if (handlers == null) return;
            foreach (EventHandler handler in handlers.GetInvocationList())
            {
                if (_stopped) break;
                try { handler(this, EventArgs.Empty); }
                catch (Exception error) { Trace.TraceError(error.ToString()); }
            }
        }
    }

    // 一个界面订阅者抛出异常时，其他订阅者仍能收到变化。
    private void Notify<TArgs>(EventHandler<TArgs>? handlers, TArgs args) where TArgs : EventArgs
    {
        if (handlers == null) return;
        foreach (EventHandler<TArgs> handler in handlers.GetInvocationList())
        {
            if (_stopped) break;
            try { handler(this, args); }
            catch (Exception error) { Trace.TraceError(error.ToString()); }
        }
    }

    /// <summary>停止本订阅。并发调用等待同一次取消操作。</summary>
    public Task StopAsync()
    {
        lock (_sync)
        {
            _stopped = true;
            return _stop ??= _client.UnsubscribeAsync(_id, CancellationToken.None);
        }
    }

    /// <summary>取消订阅，设备由调用方管理。</summary>
    public ValueTask DisposeAsync() => new(StopAsync());
}

/// <summary>复用设备的原生订阅或共享周期采集器。</summary>
public static class VariableMonitorExtensions
{
    /// <summary>监控 Bool 地址。interval_ms 为正整数毫秒，token 仅控制启动。</summary>
    public static Task<VariableMonitor<bool>> MonitorBoolAsync(this IInduLinkClient client,
        string address, int interval_ms, CancellationToken token = default) =>
        StartAsync<bool>(client, address, DataType.Bool, interval_ms, token);

    /// <summary>监控 Float 地址。interval_ms 为正整数毫秒，token 仅控制启动。</summary>
    public static Task<VariableMonitor<float>> MonitorFloatAsync(this IInduLinkClient client,
        string address, int interval_ms, CancellationToken token = default) =>
        StartAsync<float>(client, address, DataType.Float, interval_ms, token);

    /// <summary>监控 Double 地址。interval_ms 为正整数毫秒，token 仅控制启动。</summary>
    public static Task<VariableMonitor<double>> MonitorDoubleAsync(this IInduLinkClient client,
        string address, int interval_ms, CancellationToken token = default) =>
        StartAsync<double>(client, address, DataType.Double, interval_ms, token);

    /// <summary>监控 Int32 地址。interval_ms 为正整数毫秒，token 仅控制启动。</summary>
    public static Task<VariableMonitor<int>> MonitorInt32Async(this IInduLinkClient client,
        string address, int interval_ms, CancellationToken token = default) =>
        StartAsync<int>(client, address, DataType.Int32, interval_ms, token);

    /// <summary>监控 Int16 地址。interval_ms 为正整数毫秒，token 仅控制启动。</summary>
    public static Task<VariableMonitor<short>> MonitorInt16Async(this IInduLinkClient client,
        string address, int interval_ms, CancellationToken token = default) =>
        StartAsync<short>(client, address, DataType.Int16, interval_ms, token);

    /// <summary>监控 UInt16 地址。interval_ms 为正整数毫秒，token 仅控制启动。</summary>
    public static Task<VariableMonitor<ushort>> MonitorUInt16Async(this IInduLinkClient client,
        string address, int interval_ms, CancellationToken token = default) =>
        StartAsync<ushort>(client, address, DataType.UInt16, interval_ms, token);

    private static async Task<VariableMonitor<T>> StartAsync<T>(IInduLinkClient client, string address,
        DataType type, int interval_ms, CancellationToken token) where T : struct
    {
        ArgumentNullException.ThrowIfNull(client);
        if (interval_ms <= 0) throw new ArgumentOutOfRangeException(nameof(interval_ms));
        var monitor = new VariableMonitor<T>(client, interval_ms);
        await monitor.StartAsync(address, type, interval_ms, token).ConfigureAwait(false);
        return monitor;
    }
}
