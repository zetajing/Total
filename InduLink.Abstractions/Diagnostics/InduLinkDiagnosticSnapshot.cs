using System;
using InduLink.Abstractions;

namespace InduLink.Diagnostics
{
    /// <summary>工业通讯失败的稳定分类，便于 UI、日志和监控按原因聚合。</summary>
    public enum InduLinkFailureCategory
    {
        None = 0,
        Connection = 1,
        Timeout = 2,
        Address = 3,
        Protocol = 4,
        DataConversion = 5,
        Unknown = 6,
    }

    /// <summary>只保留最近一次失败的分类和时序，避免长期持有驱动异常及报文。</summary>
    public sealed record OperationFailureSnapshot(
        DateTimeOffset OccurredUtc,
        InduLinkFailureCategory Category,
        long ElapsedMilliseconds,
        bool IsTimeout,
        bool IsQueueTimeout);

    /// <summary>客户端从创建至当前时刻累计形成的只读诊断快照。</summary>
    public sealed class InduLinkDiagnosticSnapshot
    {
        public InduLinkDiagnosticSnapshot(string deviceId, ProtocolKind protocol, long totalOperations, long successfulOperations,
            long failedOperations, long timeoutCount, int consecutiveFailures, long lastOperationElapsedMilliseconds,
            InduLinkFailureCategory lastFailureCategory, string lastError, DateTimeOffset? lastOperationUtc,
            long serialPortOpenFailureCount = 0, long responseTimeoutCount = 0, long frameErrorCount = 0)
        {
            DeviceId = deviceId;
            Protocol = protocol;
            TotalOperations = totalOperations;
            SuccessfulOperations = successfulOperations;
            FailedOperations = failedOperations;
            TimeoutCount = timeoutCount;
            ConsecutiveFailures = consecutiveFailures;
            LastOperationElapsedMilliseconds = lastOperationElapsedMilliseconds;
            LastFailureCategory = lastFailureCategory;
            LastError = lastError;
            LastOperationUtc = lastOperationUtc;
            SerialPortOpenFailureCount = serialPortOpenFailureCount;
            ResponseTimeoutCount = responseTimeoutCount;
            FrameErrorCount = frameErrorCount;
        }

        public string DeviceId { get; private set; }
        public ProtocolKind Protocol { get; private set; }
        public long TotalOperations { get; private set; }
        public long SuccessfulOperations { get; private set; }
        public long FailedOperations { get; private set; }
        public long TimeoutCount { get; private set; }
        public int ConsecutiveFailures { get; private set; }
        public long LastOperationElapsedMilliseconds { get; private set; }
        public InduLinkFailureCategory LastFailureCategory { get; private set; }
        /// <summary>恢复成功后仍可查询。未记录过失败时为 null。</summary>
        public OperationFailureSnapshot MostRecentFailure { get; init; }

        public string LastError { get; private set; }
        public DateTimeOffset? LastOperationUtc { get; private set; }
        public long SerialPortOpenFailureCount { get; private set; }
        public long ResponseTimeoutCount { get; private set; }
        public long FrameErrorCount { get; private set; }

        /// <summary>公共读写入口当前等待设备锁的请求数，不含正在通信的请求。</summary>
        public int WaitingOperations { get; init; }

        /// <summary>已计入 TimeoutCount 的排队超时，不会触发断线恢复。</summary>
        public long QueueTimeoutCount { get; init; }

        public static InduLinkDiagnosticSnapshot Empty(string deviceId = null, ProtocolKind protocol = 0)
        {
            return new InduLinkDiagnosticSnapshot(deviceId, protocol, 0, 0, 0, 0, 0, 0, InduLinkFailureCategory.None, null, null);
        }
    }

    /// <summary>由支持结构化诊断的客户端选择性实现，不改变 IInduLinkClient 的通用调用方式。</summary>
    public interface IInduLinkDiagnosticsProvider
    {
        InduLinkDiagnosticSnapshot GetDiagnosticSnapshot();
    }

    public static class InduLinkDiagnosticsSnapshotExtensions
    {
        /// <summary>获取诊断快照；自定义客户端未实现诊断接口时返回空快照。</summary>
        public static InduLinkDiagnosticSnapshot GetDiagnosticSnapshot(this IInduLinkClient client)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            var provider = client as IInduLinkDiagnosticsProvider;
            return provider == null ? InduLinkDiagnosticSnapshot.Empty(client.DeviceId, client.Kind) : provider.GetDiagnosticSnapshot();
        }
    }
}
