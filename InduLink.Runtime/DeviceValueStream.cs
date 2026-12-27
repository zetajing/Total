using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;
using InduLink.Abstractions;

namespace InduLink.Runtime;

/// <summary>每个消费者独立缓存最近的采样批次。仅用于允许跳帧的监控场景。</summary>
public sealed class DeviceValueStream : IDisposable
{
    private readonly Channel<InduLinkDeviceValuesEventArgs> _channel;
    private Action<DeviceValueStream> _detach;
    private long _dropped;

    internal DeviceValueStream(int capacity, Action<DeviceValueStream> detach)
    {
        _detach = detach;
        var options = new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            // 即使读端已经在等待，业务代码也不能内联到设备采集线程。
            AllowSynchronousContinuations = false
        };
        _channel = Channel.CreateBounded<InduLinkDeviceValuesEventArgs>(
            options, _ => Interlocked.Increment(ref _dropped));
    }

    public long DroppedBatches => Interlocked.Read(ref _dropped);
    public int PendingBatches => _channel.Reader.Count;

    public IAsyncEnumerable<InduLinkDeviceValuesEventArgs> ReadAllAsync(
        CancellationToken token = default) => _channel.Reader.ReadAllAsync(token);

    internal void Publish(InduLinkDeviceValuesEventArgs batch)
    {
        // 一个消费者或同步回调可能复用或修改缓冲区，每个流需要自己的快照。
        var samples = new DataValue[batch.Values.Count];
        for (int i = 0; i < samples.Length; i++)
        {
            var item = batch.Values[i];
            var value = item.Value is Array array ? array.Clone() : item.Value;
            var raw = (byte[])item.RawData?.Clone();
            samples[i] = new DataValue(item.Address, item.DataType, value, raw,
                item.Quality, item.Timestamp, item.ErrorMessage);
        }
        var snapshot = new InduLinkDeviceValuesEventArgs(
            batch.DeviceName, batch.Tags, samples, batch.Timestamp);
        _channel.Writer.TryWrite(snapshot);
    }

    public void Dispose()
    {
        var detach = Interlocked.Exchange(ref _detach, null);
        if (detach == null) return;
        _channel.Writer.TryComplete();
        detach(this);
    }
}
