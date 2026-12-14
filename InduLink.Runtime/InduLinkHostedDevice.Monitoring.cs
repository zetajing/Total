using System;
using System.Collections.Generic;
using System.Threading;
using InduLink.Abstractions;
using InduLink.Diagnostics;

namespace InduLink.Runtime;

public sealed record DeviceMonitoringSnapshot(
    bool IsStarted, bool IsConnected, bool HasSubscription,
    long ReconnectAttempts, long ReceivedBatches, DateTimeOffset? LastReceivedUtc,
    int ActiveStreams, long DroppedBatches, string LastError,
    HealthSnapshot Health, InduLinkDiagnosticSnapshot Communication);

public sealed partial class InduLinkHostedDevice
{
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
            count, dropped, LastError, Health, client.GetDiagnosticSnapshot());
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
