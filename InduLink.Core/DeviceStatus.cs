using System;
using InduLink.Abstractions;

namespace InduLink.Diagnostics;

/// <summary>读取设备当前连接、健康信息和累计计数，不发起网络通信。</summary>
public static class DeviceStatusExtensions
{
    /// <summary>捕获本机状态。健康状态和计数来自连续读取，不是同一事务。</summary>
    public static DeviceStatus GetDeviceStatus(this IInduLinkClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        return new DeviceStatus(client);
    }
}

/// <summary>设备状态只读快照。连接成功不代表缓存数据有效。</summary>
public sealed class DeviceStatus
{
    internal DeviceStatus(IInduLinkClient client)
    {
        DeviceId = client.DeviceId;
        IsConnected = client.IsConnected;
        Health = client.GetHealth();
        Counters = client.GetDiagnosticSnapshot();
        CapturedUtc = DateTimeOffset.UtcNow;
    }

    /// <summary>设备标识。</summary>
    public string DeviceId { get; }
    /// <summary>采样时的本地连接状态。</summary>
    public bool IsConnected { get; }
    /// <summary>最近成功时间和连续失败等健康指标。</summary>
    public HealthSnapshot Health { get; }
    /// <summary>累计操作数、超时、排队及最近故障。</summary>
    public InduLinkDiagnosticSnapshot Counters { get; }
    /// <summary>本机采集时间，不是设备上次应答时间。</summary>
    public DateTimeOffset CapturedUtc { get; }
}
