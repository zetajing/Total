using System;
using System.Collections.Generic;
using System.Threading;
using InduLink.Abstractions;
using InduLink.Diagnostics;

namespace InduLink.Runtime;

public enum DeviceRunState
{
    Stopped,
    Connecting,
    Online,
    Degraded,
    Reconnecting,
    Offline,
    Faulted
}

public sealed record DeviceMonitoringSnapshot(
    bool IsStarted, bool IsConnected, bool HasSubscription,
    long ReconnectAttempts, long ReceivedBatches, DateTimeOffset? LastReceivedUtc,
    int ActiveStreams, long DroppedBatches, string LastError,
    HealthSnapshot Health, InduLinkDiagnosticSnapshot Communication)
{
    internal DeviceRunState? Transition { get; init; }

    /// <summary>用于展示宿主运行状态。单点是否可用仍由 TryGetFresh 判断。</summary>
    public DeviceRunState State
    {
        get
        {
            if (!IsStarted) return DeviceRunState.Stopped;
            if (Transition.HasValue) return Transition.Value;
            if (Health?.Status == ConnectionStatus.Faulted) return DeviceRunState.Faulted;
            if (Health?.Status == ConnectionStatus.Connecting) return DeviceRunState.Connecting;
            if (!IsConnected) return DeviceRunState.Offline;
            if (!HasSubscription || !string.IsNullOrEmpty(LastError))
                return DeviceRunState.Degraded;
            return DeviceRunState.Online;
        }
    }
}

public sealed partial class InduLinkHostedDevice
{
    // 连接成功和订阅完成之间，驱动可能已经显示在线。
    private volatile bool _is_connecting;
    private volatile bool _is_reconnecting;
    private readonly object _stream_sync = new();
    private readonly List<DeviceValueStream> _streams = new();
    private long _reconnect_attempts;
    private long _received_batches;
    private long _last_received_ticks;
    private long _closed_stream_drops;

    /// <summary>流跨设备重连保留，调用方释放流或宿主时结束，允许排空已接收样本。</summary>
    public DeviceValueStream OpenValueStream(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        lock (_stream_sync)
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
            var stream = new DeviceValueStream(capacity, RemoveStream);
            _streams.Add(stream);
            return stream;
        }
    }

    public DeviceMonitoringSnapshot GetMonitoringSnapshot()
    {
        int count;
        long dropped;
        lock (_stream_sync)
        {
            count = _streams.Count;
            dropped = _closed_stream_drops;
            foreach (var stream in _streams)
                dropped += stream.DroppedBatches;
        }

        var ticks = Interlocked.Read(ref _last_received_ticks);
        var client = Device.Client;
        return new DeviceMonitoringSnapshot(
            IsStarted, client.IsConnected, !string.IsNullOrEmpty(Volatile.Read(ref _subscriptionId)),
            Interlocked.Read(ref _reconnect_attempts), Interlocked.Read(ref _received_batches),
            ticks == 0 ? null : new DateTimeOffset(ticks, TimeSpan.Zero),
            count, dropped, LastError, Health, client.GetDiagnosticSnapshot())
        {
            Transition = _is_reconnecting ? DeviceRunState.Reconnecting
                : _is_connecting ? DeviceRunState.Connecting : null
        };
    }

    private void PublishToStreams(InduLinkDeviceValuesEventArgs batch)
    {
        // 接收时间采用本机时钟，避免 PLC 时钟偏差掩盖长时间没有新数据的情况。
        Interlocked.Exchange(ref _last_received_ticks, DateTimeOffset.UtcNow.UtcTicks);
        Interlocked.Increment(ref _received_batches);
        lock (_stream_sync)
        {
            foreach (var stream in _streams)
                stream.Publish(batch);
        }
    }

    private void RemoveStream(DeviceValueStream stream)
    {
        lock (_stream_sync)
        {
            if (_streams.Remove(stream))
                _closed_stream_drops += stream.DroppedBatches;
        }
    }

    private void CloseStreams()
    {
        DeviceValueStream[] streams;
        lock (_stream_sync)
            streams = _streams.ToArray();
        foreach (var stream in streams)
            stream.Dispose();
    }
}
