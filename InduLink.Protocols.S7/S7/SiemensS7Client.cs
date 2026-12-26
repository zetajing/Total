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
        private const int DEFAULT_TIMEOUT_MS = 5000;

        public string DeviceId { get; set; }
        public string Host { get; set; }
        /// <summary>S7 TCP 端口，默认 102。本机模拟器端口冲突时可指定其他端口。</summary>
        public int Port { get; set; } = 102;
        public short Rack { get; set; }
        public short Slot { get; set; } = 1;
        public CpuType CpuType { get; set; } = CpuType.S71200;
        /// <summary>读取失败后是否允许自动重连并重试一次读取。</summary>
        public bool AutoReconnect { get; set; } = true;
        /// <summary>
        /// 写入失败后是否允许重连并重放写入。默认关闭，因为网络中断时设备可能已经执行了原写入。
        /// </summary>
        public bool AutoReconnectWrites { get; set; } = false;
        public int ConnectTimeoutMilliseconds { get; set; } = DEFAULT_TIMEOUT_MS;
        public int OperationTimeoutMilliseconds { get; set; } = DEFAULT_TIMEOUT_MS;
    }

    /// <summary>
    /// 每个客户端管理一台 PLC 的连接。读取可重试一次，写入默认不重放。
    /// </summary>
    public sealed partial class SiemensS7Client : InduLinkClientBase,
        IBatchOperationPlanner, IRegisterClient, IEventSubscriptionClient
    {
        private readonly SiemensS7ClientOptions _options;
        private readonly S7AddressParser _parser;
        private Plc _plc;

        /// <summary>配置的 CPU 型号，便于连接前核对，不代表已识别到真实设备。</summary>
        public CpuType ConfiguredCpuType => _options.CpuType;

        /// <summary>按 Rack 0、Slot 1 创建 S7-1200 客户端，连接由调用方发起。</summary>
        public static SiemensS7Client Create1200(string host, string device_id = null)
        {
            return Create(host, cpuType: CpuType.S71200, deviceId: device_id);
        }

        /// <summary>按 Rack 0、Slot 1 创建 S7-1500 客户端，连接由调用方发起。</summary>
        public static SiemensS7Client Create1500(string host, string device_id = null)
        {
            return Create(host, cpuType: CpuType.S71500, deviceId: device_id);
        }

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
            var options = new SiemensS7ClientOptions
            {
                DeviceId = ResolveDeviceId(deviceId, $"s7:{target}"),
                Host = target,
                Rack = rack,
                Slot = slot,
                CpuType = cpuType
            };
            return new SiemensS7Client(options, logger);
        }

        public SiemensS7Client(
            SiemensS7ClientOptions options,
            IInduLinkLogger logger = null,
            IPollingScheduler pollingScheduler = null,
            S7AddressParser parser = null)
            : base(ValidateAndGetDeviceId(options), ProtocolKind.SiemensS7,
                pollingScheduler ?? new PollingScheduler(logger),
                logger ?? NullInduLinkLogger.Instance,
                options.OperationTimeoutMilliseconds)
        {
            _options = options;
            _parser = parser ?? new S7AddressParser();
        }

        // 先检查连接参数，避免无效配置也创建轮询调度器。
        private static string ValidateAndGetDeviceId(SiemensS7ClientOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            if (string.IsNullOrWhiteSpace(options.DeviceId))
                throw new ArgumentException("Device ID is required.", nameof(options));
            if (string.IsNullOrWhiteSpace(options.Host))
                throw new ArgumentException("S7 host is required.", nameof(options));
            if (options.Port is < 1 or > 65535)
                throw new ArgumentOutOfRangeException(nameof(options.Port), "S7 端口应在 1～65535 之间。");
            if (options.Rack < 0)
                throw new ArgumentOutOfRangeException(nameof(options), "Rack cannot be negative.");
            if (options.Slot < 0)
                throw new ArgumentOutOfRangeException(nameof(options), "Slot cannot be negative.");
            if (options.ConnectTimeoutMilliseconds <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(options), "Connect timeout must be positive.");
            if (options.OperationTimeoutMilliseconds <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(options), "Operation timeout must be positive.");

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
