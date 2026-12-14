using System;
using InduLink.Abstractions;
using InduLink.Diagnostics;
using InduLink.Runtime;
using InduLink.Runtime.Polling;
using S7.Net;

namespace InduLink.Protocols.S7
{
    public sealed class SiemensS7ClientOptions
    {
        public string DeviceId { get; set; }
        public string Host { get; set; }
        public short Rack { get; set; }
        public short Slot { get; set; } = 1;
        public CpuType CpuType { get; set; } = CpuType.S71200;
        /// <summary>读取失败后是否允许自动重连并重试一次读取。</summary>
        public bool AutoReconnect { get; set; } = true;
        /// <summary>
        /// 写入失败后是否允许重连并重放写入。默认关闭，因为网络中断时设备可能已经执行了原写入。
        /// </summary>
        public bool AutoReconnectWrites { get; set; } = false;
        public int ConnectTimeoutMilliseconds { get; set; } = 5000;
        public int OperationTimeoutMilliseconds { get; set; } = 5000;
    }

    /// <summary>
    /// Siemens S7 client built on S7.NetPlus. The wrapper owns connection lifecycle,
    /// serializes access through InduLinkClientBase, and retries reads one time after a stale session.
    /// Writes are never replayed by default.
    /// </summary>
    public sealed partial class SiemensS7Client : InduLinkClientBase, IBatchOperationPlanner, IRegisterClient, IEventSubscriptionClient
    {
        private readonly SiemensS7ClientOptions _options;
        private readonly S7AddressParser _parser;
        private Plc _plc;

        /// <summary>使用常用参数快速创建 Siemens S7 客户端；高级配置仍可使用 Options 构造函数。</summary>
        public static SiemensS7Client Create(
            string host,
            short rack = 0,
            short slot = 1,
            CpuType cpuType = CpuType.S71200,
            string deviceId = null,
            IInduLinkLogger logger = null)
        {
            var target = host?.Trim();
            return new SiemensS7Client(
                new SiemensS7ClientOptions
                {
                    DeviceId = ResolveDeviceId(deviceId, $"s7:{target}"),
                    Host = target,
                    Rack = rack,
                    Slot = slot,
                    CpuType = cpuType,
                },
                logger);
        }

        public SiemensS7Client(
            SiemensS7ClientOptions options,
            IInduLinkLogger logger = null,
            IPollingScheduler pollingScheduler = null,
            S7AddressParser parser = null)
            : base(GetDeviceId(options), ProtocolKind.SiemensS7,
                pollingScheduler ?? new PollingScheduler(logger),
                logger ?? NullInduLinkLogger.Instance,
                options.OperationTimeoutMilliseconds)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrWhiteSpace(_options.Host))
                throw new ArgumentException("S7 host is required.", nameof(options));
            if (_options.Rack < 0) throw new ArgumentOutOfRangeException(nameof(options), "Rack cannot be negative.");
            if (_options.Slot < 0) throw new ArgumentOutOfRangeException(nameof(options), "Slot cannot be negative.");
            if (_options.ConnectTimeoutMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(options), "Connect timeout must be positive.");
            if (_options.OperationTimeoutMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(options), "Operation timeout must be positive.");
            _parser = parser ?? new S7AddressParser();
        }

        private static string GetDeviceId(SiemensS7ClientOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrWhiteSpace(options.DeviceId))
                throw new ArgumentException("Device ID is required.", nameof(options));
            return options.DeviceId;
        }

        private static string ResolveDeviceId(string deviceId, string fallback)
        {
            return string.IsNullOrWhiteSpace(deviceId) ? fallback : deviceId.Trim();
        }

        public override bool IsConnected
        {
            get
            {
                try { return _plc != null && _plc.IsConnected; }
                catch { return false; }
            }
        }
    }
}
