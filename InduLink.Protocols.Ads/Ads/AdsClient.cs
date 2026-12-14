using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using InduLink.Abstractions;
using InduLink.Diagnostics;
using InduLink.Exceptions;
using InduLink.Runtime;
using InduLink.Runtime.Polling;
using TwinCAT;
using TwinCAT.Ads;
using BeckhoffAdsClient = TwinCAT.Ads.AdsClient;

namespace InduLink.Protocols.Ads
{
    /// <summary>
    /// TwinCAT ADS 客户端。变量地址使用 PLC 符号名，例如 MAIN.xStart、MAIN.nCount 或 MAIN.ComplexStruct1。
    /// 标量和字符串使用 SDK 的通用 IInduLinkClient API；结构体、数组和其它任意 CLR 类型使用 ReadAnyAsync/WriteAnyAsync。
    /// </summary>
    public sealed partial class AdsClient : InduLinkClientBase, INativeSubscriptionClient, IRegisterClient, IEventSubscriptionClient
    {
        private const string NativeSubscriptionPrefix = "ads:";
        private const string AnySubscriptionPrefix = "ads:any:";

        private readonly AdsClientOptions _options;
        private readonly AdsAddressParser _parser;
        private readonly object _clientSync = new object();
        private readonly object _handleSync = new object();
        private readonly object _notificationSync = new object();
        private readonly SemaphoreSlim _nativeGate = new SemaphoreSlim(1, 1);
        private readonly Dictionary<string, uint> _variableHandles =
            new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, NativeSubscriptionRegistration> _nativeSubscriptions =
            new Dictionary<string, NativeSubscriptionRegistration>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<uint, NotificationBinding> _notificationBindings =
            new Dictionary<uint, NotificationBinding>();
        private readonly EventHandler<AdsNotificationExEventArgs> _notificationHandler;
        private readonly EventHandler<ConnectionStateChangedEventArgs> _connectionStateHandler;
        private BeckhoffAdsClient _adsClient;
        private AdsDeviceStateSnapshot _deviceState;
        private int _transportLost;

        /// <summary>使用常用参数快速创建 TwinCAT ADS 客户端；高级配置仍可使用 Options 构造函数。</summary>
        public static AdsClient Create(
            string amsNetId = null,
            int port = 851,
            string deviceId = null,
            IInduLinkLogger logger = null)
        {
            var normalizedAmsNetId = string.IsNullOrWhiteSpace(amsNetId) ? null : amsNetId.Trim();
            var target = normalizedAmsNetId ?? "local";
            return new AdsClient(
                new AdsClientOptions
                {
                    DeviceId = ResolveDeviceId(deviceId, $"ads:{target}:{port}"),
                    AmsNetId = normalizedAmsNetId,
                    Port = port,
                },
                logger);
        }

        public AdsClient(
            AdsClientOptions options,
            IInduLinkLogger logger = null,
            IPollingScheduler pollingScheduler = null,
            AdsAddressParser parser = null)
            : base(
                GetDeviceId(options),
                ProtocolKind.TwinCatAds,
                pollingScheduler ?? new PollingScheduler(logger),
                logger ?? NullInduLinkLogger.Instance,
                GetOperationTimeout(options))
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (options.Port < 1 || options.Port > 65535) throw new ArgumentOutOfRangeException(nameof(options.Port));
            if (options.ConnectTimeoutMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(options.ConnectTimeoutMilliseconds));
            if (options.OperationTimeoutMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(options.OperationTimeoutMilliseconds));
            if (options.MaxBatchItems <= 0) throw new ArgumentOutOfRangeException(nameof(options.MaxBatchItems));
            if (options.MaxBatchPayloadBytes < 4096) throw new ArgumentOutOfRangeException(nameof(options.MaxBatchPayloadBytes));
            if (!string.IsNullOrWhiteSpace(options.AmsNetId))
            {
                var amsError = AdsProtocolProvider.ValidateAmsNetId(options.AmsNetId);
                if (!string.IsNullOrWhiteSpace(amsError)) throw new ArgumentException(amsError, nameof(options.AmsNetId));
            }

            _options = options;
            _parser = parser ?? new AdsAddressParser();
            _notificationHandler = OnAdsNotification;
            _connectionStateHandler = OnConnectionStateChanged;
        }

        /// <summary>返回 ADS 协议的能力描述。</summary>
        public override ProtocolCapabilities Capabilities
        {
            get { return ProtocolCapabilities.ForProtocol(Kind); }
        }

        public override bool IsConnected
        {
            get
            {
                lock (_clientSync)
                {
                    return _adsClient != null && _adsClient.IsConnected && Volatile.Read(ref _transportLost) == 0;
                }
            }
        }

        /// <summary>读取最近一次成功连接时获取的 ADS 设备状态。</summary>
        public AdsDeviceStateSnapshot LastDeviceState
        {
            get { lock (_clientSync) { return _deviceState; } }
        }

        private static string FormatAdsError(AdsErrorCode code)
        {
            return "ADS error " + code + " (0x" + ((int)code).ToString("X8", CultureInfo.InvariantCulture) + ").";
        }

        private static void EnsureSucceeded(ResultAds result, string operation)
        {
            if (result == null) throw new InduLinkProtocolException(operation + " returned no result.");
            if (!result.Succeeded) throw new InduLinkProtocolException(operation + " failed: " + FormatAdsError(result.ErrorCode));
        }

        private static string GetDeviceId(AdsClientOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrWhiteSpace(options.DeviceId)) throw new ArgumentException("Device ID is required.", nameof(options));
            return options.DeviceId;
        }

        private static string ResolveDeviceId(string deviceId, string fallback)
        {
            return string.IsNullOrWhiteSpace(deviceId) ? fallback : deviceId.Trim();
        }

        private static int GetOperationTimeout(AdsClientOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            return options.OperationTimeoutMilliseconds;
        }
    }
}
