using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Diagnostics;
using InduLink.Exceptions;

namespace InduLink.Runtime
{
    /// <summary>工业客户端公共基类，统一处理操作串行化、超时、健康状态和轮询订阅。</summary>
    public abstract partial class InduLinkClientBase : IInduLinkClient, IProtocolCapabilityProvider, IInduLinkDiagnosticsProvider, IAsyncDisposable
    {
        private readonly OperationExecutor _operations;
        private readonly IPollingScheduler _pollingScheduler;
        private readonly IInduLinkLogger _logger;
        private readonly ClientDiagnostics _diagnostics = new();
        private int _disposed;
        private readonly TimeSpan _defaultOperationTimeout;
        protected InduLinkClientBase(string deviceId, ProtocolKind kind, IPollingScheduler pollingScheduler, IInduLinkLogger logger, int operationTimeoutMilliseconds = 5000)
        {
            if (string.IsNullOrWhiteSpace(deviceId)) throw new ArgumentException("Device ID cannot be null or empty.", nameof(deviceId));
            DeviceId = deviceId;
            Kind = kind;
            _pollingScheduler = pollingScheduler ?? throw new ArgumentNullException(nameof(pollingScheduler));
            _logger = logger ?? NullInduLinkLogger.Instance;
            _operations = new OperationExecutor(_logger, DeviceId, Kind);
            if (operationTimeoutMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(operationTimeoutMilliseconds));
            _defaultOperationTimeout = TimeSpan.FromMilliseconds(operationTimeoutMilliseconds);
        }

        public string DeviceId { get; private set; }
        public ProtocolKind Kind { get; private set; }
        public abstract bool IsConnected { get; }

        /// <summary>
        /// Gets protocol capabilities for this client. Protocol clients can override this when their runtime options
        /// change limits or supported features; the default is the built-in capability matrix for <see cref="Kind" />.
        /// </summary>
        public virtual ProtocolCapabilities Capabilities
        {
            get { return ProtocolCapabilities.ForProtocol(Kind); }
        }

        protected IInduLinkLogger Logger { get { return _logger; } }

        // 即使断开和重连都发生在两次采样之间，也不能跨连接判断边沿。
        private long _connection_generation;
        internal long ConnectionGeneration => Interlocked.Read(ref _connection_generation);

        public async Task ConnectAsync(CancellationToken cancellationToken)
        {
            var stopwatch = Stopwatch.StartNew();
            await _operations.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                ThrowIfDisposed();
                _diagnostics.SetStatus(ConnectionStatus.Connecting);
                _logger.Info(string.Format("CONNECT begin | Device={0} | Protocol={1}", DeviceId, Kind));
                await ConnectCoreAsync(cancellationToken).ConfigureAwait(false);
                Interlocked.Increment(ref _connection_generation);
                RecordSuccess(stopwatch.ElapsedMilliseconds);
                _logger.Info(string.Format("CONNECT completed | Device={0} | Protocol={1} | Elapsed={2}ms", DeviceId, Kind, stopwatch.ElapsedMilliseconds));
            }
            catch (Exception ex)
            {
                RecordFailure(ex, true, stopwatch.ElapsedMilliseconds);
                throw;
            }
            finally
            {
                _operations.Release();
            }
        }

        public async Task DisconnectAsync(CancellationToken cancellationToken)
        {
            await _operations.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                ThrowIfDisposed();
                await DisconnectCoreAsync(cancellationToken).ConfigureAwait(false);
                _diagnostics.SetStatus(ConnectionStatus.Disconnected);
            }
            finally
            {
                _operations.Release();
            }
        }

        public async Task<string> SubscribeAsync(SubscriptionRequest request, EventHandler<SubscriptionEvent> handler, CancellationToken cancellationToken)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            ValidateDeviceId(request.DeviceId);
            var native = this as INativeSubscriptionClient;
            if (native != null)
                return await native.SubscribeNativeAsync(request, handler, cancellationToken).ConfigureAwait(false);

            return await _pollingScheduler.SubscribeAsync(this, request, handler, cancellationToken).ConfigureAwait(false);
        }

        public async Task UnsubscribeAsync(string subscriptionId, CancellationToken cancellationToken)
        {
            var native = this as INativeSubscriptionClient;
            if (native != null && await native.TryUnsubscribeNativeAsync(subscriptionId, cancellationToken).ConfigureAwait(false))
                return;

            await _pollingScheduler.UnsubscribeAsync(subscriptionId, cancellationToken).ConfigureAwait(false);
        }

        protected Task ExecuteExclusiveAsync(
            Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(operation);
            return ExecuteExclusiveAsync<object>(async token =>
            {
                await operation(token).ConfigureAwait(false);
                return null;
            }, cancellationToken);
        }

        private const string PROTOCOL_OPERATION = "protocol operation";

        protected Task<TResult> ExecuteExclusiveAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(operation);
            return ExecuteReadAsync(operation, _defaultOperationTimeout,
                PROTOCOL_OPERATION, cancellationToken);
        }

        protected Task<TResult> ExecuteProtocolReadAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation, CancellationToken token,
            bool has_external_buffer)
        {
            ArgumentNullException.ThrowIfNull(operation);
            // 专用读取返回结构体或数组，无法用 Bad 样本表示失败，保留异常契约。
            return ExecuteReadAsync(operation, _defaultOperationTimeout,
                PROTOCOL_OPERATION, token, has_external_buffer: has_external_buffer);
        }

        protected Task ExecuteExclusiveWriteAsync(
            Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(operation);
            return ExecuteWriteAsync(operation, _defaultOperationTimeout, "protocol write",
                cancellationToken);
        }

        public HealthSnapshot GetHealth() => _diagnostics.GetHealth();

        protected abstract Task ConnectCoreAsync(CancellationToken cancellationToken);
        protected abstract Task DisconnectCoreAsync(CancellationToken cancellationToken);
        protected abstract Task<DataValue> ReadCoreAsync(ReadRequest request, CancellationToken cancellationToken);
        protected abstract Task WriteCoreAsync(WriteRequest request, CancellationToken cancellationToken);
        protected virtual void OnOperationTimeout() { }

        private void HandleOperationTimeoutSafely()
        {
            try { OnOperationTimeout(); }
            catch (Exception ex) { _logger.Error(string.Format("Timeout cleanup failed | Device={0} | Protocol={1}", DeviceId, Kind), ex); }
        }

        protected virtual async Task<BatchReadResult> ReadManyCoreAsync(IReadOnlyCollection<ReadRequest> requests, CancellationToken cancellationToken)
        {
            var values = new List<DataValue>(requests.Count);
            foreach (var request in requests)
            {
                using (var requestCts = CreateOperationCancellation(request.Timeout, cancellationToken))
                {
                    try
                    {
                        // 驱动可能忽略取消，过期结果不能作为有效采样继续返回。
                        requestCts.Token.ThrowIfCancellationRequested();
                        var sample = await ReadCoreAsync(request, requestCts.Token)
                            .ConfigureAwait(false);
                        requestCts.Token.ThrowIfCancellationRequested();
                        values.Add(sample);
                    }
                    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && request.Timeout.HasValue)
                    {
                        values.Add(BadValue(request, "Industrial read operation timed out."));
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        values.Add(BadValue(request, ex.Message));
                    }
                }
            }
            return new BatchReadResult(values);
        }

        protected virtual async Task WriteManyCoreAsync(IReadOnlyCollection<WriteRequest> requests, CancellationToken cancellationToken)
        {
            foreach (var request in requests)
            {
                using (var requestCts = CreateOperationCancellation(request.Timeout, cancellationToken))
                {
                    // 已提交的写入无法撤回，但超时后不能继续下发批次中的后续指令。
                    requestCts.Token.ThrowIfCancellationRequested();
                    await WriteCoreAsync(request, requestCts.Token).ConfigureAwait(false);
                    requestCts.Token.ThrowIfCancellationRequested();
                }
            }
        }
    }
}
