using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Diagnostics;
using InduLink.Exceptions;
using InduLink.Runtime;
using InduLink.Runtime.Polling;
using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;
using UaSubscription = Opc.Ua.Client.Subscription;

namespace InduLink.Protocols.OpcUa
{
    public sealed class OpcUaClientOptions
    {
        public string DeviceId { get; set; }
        public string EndpointUrl { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public bool UseSecurity { get; set; }
        public bool AutoAcceptUntrustedCertificates { get; set; }
        /// <summary>可选独立 PKI 根目录，包含 own/trusted/issuers/rejected；默认使用应用的本地 PKI。</summary>
        public string CertificateStoreDirectory { get; set; }
        public int ConnectTimeoutMilliseconds { get; set; } = 10000;
        public int OperationTimeoutMilliseconds { get; set; } = 5000;
        public int SessionTimeoutMilliseconds { get; set; } = 60000;
    }

    /// <summary>
    /// OPC UA client based on the OPC Foundation reference stack. Addresses are standard NodeId strings,
    /// for example ns=2;s=Machine/Temperature or ns=2;i=1001.
    /// </summary>
    public sealed partial class OpcUaClient : InduLinkClientBase, INativeSubscriptionClient, IRegisterClient, IEventSubscriptionClient
    {
        private const string NativeSubscriptionPrefix = "opcua:";
        private readonly OpcUaClientOptions _options;
        private readonly ConcurrentDictionary<string, NativeSubscriptionRegistration> _nativeSubscriptions =
            new ConcurrentDictionary<string, NativeSubscriptionRegistration>(StringComparer.OrdinalIgnoreCase);
        private readonly SemaphoreSlim _nativeSubscriptionGate = new SemaphoreSlim(1, 1);
        private readonly object _session_sync = new();
        private ISession _session;
        private volatile bool _is_restoring;

        public OpcUaClient(OpcUaClientOptions options, IInduLinkLogger logger = null,
            IPollingScheduler pollingScheduler = null)
            : base(GetDeviceId(options), ProtocolKind.OpcUa,
                pollingScheduler ?? new PollingScheduler(logger), logger ?? NullInduLinkLogger.Instance,
                options.OperationTimeoutMilliseconds)
        {
            _options = options;
            Uri endpoint;
            if (string.IsNullOrWhiteSpace(options.EndpointUrl) ||
                !Uri.TryCreate(options.EndpointUrl, UriKind.Absolute, out endpoint) ||
                !string.Equals(endpoint.Scheme, "opc.tcp", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("A valid opc.tcp endpoint URL is required.", nameof(options));
            if (options.ConnectTimeoutMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(options.ConnectTimeoutMilliseconds));
            if (options.OperationTimeoutMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(options.OperationTimeoutMilliseconds));
            if (options.SessionTimeoutMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(options.SessionTimeoutMilliseconds));
        }

        private static string GetDeviceId(OpcUaClientOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrWhiteSpace(options.DeviceId)) throw new ArgumentException("Device ID is required.", nameof(options));
            return options.DeviceId;
        }

        public override bool IsConnected
        {
            get
            {
                var session = Volatile.Read(ref _session);
                return session != null && !_is_restoring && session.Connected;
            }
        }

        protected override async Task ConnectCoreAsync(CancellationToken cancellationToken)
        {
            await _nativeSubscriptionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await CloseSessionAsync(cancellationToken).ConfigureAwait(false);
                var configuration = await CreateConfigurationAsync(cancellationToken).ConfigureAwait(false);
                var selected = await CoreClientUtils.SelectEndpointAsync(
                    configuration,
                    _options.EndpointUrl,
                    _options.UseSecurity,
                    _options.ConnectTimeoutMilliseconds,
                    null,
                    cancellationToken).ConfigureAwait(false);
                var endpoint = new ConfiguredEndpoint(null, selected, EndpointConfiguration.Create(configuration));
                IUserIdentity identity = string.IsNullOrWhiteSpace(_options.Username)
                    ? (IUserIdentity)new UserIdentity(new AnonymousIdentityToken())
                    : new UserIdentity(_options.Username, Encoding.UTF8.GetBytes(_options.Password ?? string.Empty));
                var session = await new DefaultSessionFactory(null).CreateAsync(configuration, endpoint, false, false,
                    "InduLink-" + DeviceId, (uint)_options.SessionTimeoutMilliseconds,
                    identity, null, cancellationToken).ConfigureAwait(false);
                session.KeepAlive += OnSessionKeepAlive;
                lock (_session_sync)
                {
                    _is_restoring = true;
                    Volatile.Write(ref _session, session);
                }
                await RestoreNativeSubscriptionsAsync(session, cancellationToken).ConfigureAwait(false);
                EnsureCurrentSession(session);
                _is_restoring = false;
            }
            catch (OperationCanceledException)
            {
                await CloseSessionAsync(CancellationToken.None).ConfigureAwait(false);
                throw;
            }
            catch (Exception ex)
            {
                await CloseSessionAsync(CancellationToken.None).ConfigureAwait(false);
                throw new InduLinkConnectionException("Failed to connect OPC UA endpoint.", ex);
            }
            finally
            {
                _nativeSubscriptionGate.Release();
            }
        }

        protected override async Task DisconnectCoreAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await _nativeSubscriptionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await CloseSessionAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // The session has already been detached and disposed. Treat the committed
                // disconnect as complete so the base class can publish Disconnected state.
            }
            finally
            {
                _nativeSubscriptionGate.Release();
            }
        }

        private async Task<ApplicationConfiguration> CreateConfigurationAsync(CancellationToken cancellationToken)
        {
            var pki = _options.CertificateStoreDirectory ?? "%LocalApplicationData%/InduLink/pki";
            var config = new ApplicationConfiguration
            {
                ApplicationName = "InduLink",
                ApplicationUri = "urn:" + Utils.GetHostName() + ":InduLink",
                ApplicationType = ApplicationType.Client,
                SecurityConfiguration = new SecurityConfiguration
                {
                    ApplicationCertificate = new CertificateIdentifier { StoreType = "Directory", StorePath = Path.Combine(pki, "own"), SubjectName = "CN=InduLink" },
                    TrustedPeerCertificates = new CertificateTrustList { StoreType = "Directory", StorePath = Path.Combine(pki, "trusted") },
                    TrustedIssuerCertificates = new CertificateTrustList { StoreType = "Directory", StorePath = Path.Combine(pki, "issuers") },
                    RejectedCertificateStore = new CertificateTrustList { StoreType = "Directory", StorePath = Path.Combine(pki, "rejected") },
                    AutoAcceptUntrustedCertificates = _options.AutoAcceptUntrustedCertificates
                },
                TransportQuotas = new TransportQuotas { OperationTimeout = _options.OperationTimeoutMilliseconds },
                ClientConfiguration = new ClientConfiguration { DefaultSessionTimeout = _options.SessionTimeoutMilliseconds }
            };
            await config.ValidateAsync(ApplicationType.Client, cancellationToken).ConfigureAwait(false);
            if (_options.UseSecurity)
            {
                var application = new ApplicationInstance((ITelemetryContext)null) { ApplicationConfiguration = config };
                if (!await application.CheckApplicationInstanceCertificatesAsync(true, null, cancellationToken).ConfigureAwait(false))
                    throw new InduLinkConnectionException("OPC UA application certificate is unavailable.");
            }
            return config;
        }

        private ISession GetConnectedSession()
        {
            var session = Volatile.Read(ref _session);
            if (session == null || !session.Connected)
                throw new InduLinkConnectionException("OPC UA client is not connected.");
            return session;
        }

        protected override void OnOperationTimeout() { AbortSession(); }

        protected override void DisposeCore()
        {
            AbortSession();
            foreach (var pair in _nativeSubscriptions)
            {
                NativeSubscriptionRegistration removed;
                if (_nativeSubscriptions.TryRemove(pair.Key, out removed))
                    DisposeSubscription(removed.DetachSubscription());
            }
        }

        private void EnsureCurrentSession(ISession session)
        {
            if (!ReferenceEquals(session, Volatile.Read(ref _session)) || !session.Connected)
                throw new InduLinkConnectionException("OPC UA session lost during subscription setup.");
        }

        private void OnSessionKeepAlive(ISession sender, KeepAliveEventArgs args)
        {
            if (sender == null || args?.Status == null || !StatusCode.IsBad(args.Status.StatusCode))
                return;

            if (AbortSession(sender))
                Logger.Warn("OPC UA KeepAlive failed. " + args.Status);
        }

        private async Task CloseSessionAsync(CancellationToken cancellationToken)
        {
            var session = TakeSession(null);
            if (session == null) return;
            session.KeepAlive -= OnSessionKeepAlive;
            try
            {
                await session.CloseAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception error)
            {
                Logger.Error("OPC UA close failed.", error);
            }
            finally
            {
                try { session.Dispose(); }
                catch (Exception ex) { Logger.Error("OPC UA session disposal failed.", ex); }
            }
        }

        private bool AbortSession(ISession expected = null)
        {
            var session = TakeSession(expected);
            if (session == null) return false;
            session.KeepAlive -= OnSessionKeepAlive;
            try { session.Dispose(); }
            catch (Exception error) { Logger.Error("OPC UA session disposal failed.", error); }
            return true;
        }

        private ISession TakeSession(ISession expected)
        {
            ISession session;
            var detached = new List<UaSubscription>();
            // 旧心跳可能晚于重连，必须一起核对会话并摘下它的订阅。
            lock (_session_sync)
            {
                session = _session;
                if (session == null || (expected != null && !ReferenceEquals(expected, session)))
                    return null;

                Volatile.Write(ref _session, null);
                foreach (var registration in _nativeSubscriptions.Values)
                    detached.Add(registration.DetachSubscription());
            }

            // 驱动释放资源时可能回调，不能持有会话锁。
            foreach (var subscription in detached)
                DisposeSubscription(subscription);
            return session;
        }

        private void DisposeSubscription(UaSubscription subscription)
        {
            if (subscription == null) return;
            try { subscription.Dispose(); }
            catch (Exception error) { Logger.Error("OPC UA subscription disposal failed.", error); }
        }

    }
}
