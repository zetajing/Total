using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Diagnostics;
using InduLink.Exceptions;

namespace InduLink.Runtime
{
    /// <summary>工业客户端公共基类，统一处理操作串行化、超时、健康状态和轮询订阅。</summary>
    public abstract partial class InduLinkClientBase
    {
        private static readonly TimeSpan DefaultDisposeWaitTimeout = TimeSpan.FromSeconds(10);

        protected void RecordSuccess(long elapsedMilliseconds = 0)
        {
            _diagnostics.RecordSuccess(elapsedMilliseconds, IsConnected);
        }

        protected void RecordFailure(Exception ex)
        {
            RecordFailure(ex, IsConnectionFailure(ex));
        }

        private void RecordReadResult(DataValue value, long elapsedMilliseconds)
        {
            if (value != null && value.Quality == QualityStatus.Good)
            {
                RecordSuccess(elapsedMilliseconds);
            }
            else
            {
                var message = value == null
                    ? "Read returned no value."
                    : value.ErrorMessage ?? "Read returned bad quality.";
                RecordFailure(new InduLinkCommunicationException(message), false, elapsedMilliseconds);
            }
        }

        private void RecordBatchResult(BatchReadResult result, long elapsedMilliseconds)
        {
            if (result == null || result.Values == null || result.Values.Count == 0)
            {
                RecordFailure(new InduLinkCommunicationException("Batch read returned no values."), false, elapsedMilliseconds);
                return;
            }

            var goodCount = result.Values.Count(x => x.Quality == QualityStatus.Good);
            if (goodCount > 0)
            {
                bool is_partial = goodCount < result.Values.Count;
                _diagnostics.RecordSuccess(elapsedMilliseconds, IsConnected, is_partial);
                return;
            }

            var error = new InduLinkCommunicationException(
                "Batch read returned only bad quality values.");
            RecordFailure(error, false, elapsedMilliseconds);
        }

        private void RecordFailure(Exception error, bool is_connection_failure, long elapsed_ms = 0)
        {
            _diagnostics.RecordFailure(error, is_connection_failure, elapsed_ms);
            _logger.Error($"Operation failed | Device={DeviceId} | Protocol={Kind}", error);
        }

        public InduLinkDiagnosticSnapshot GetDiagnosticSnapshot()
        {
            return _diagnostics.GetSnapshot(DeviceId, Kind, Volatile.Read(ref _waiting_operations));
        }

        protected void RecordSerialPortOpenFailure() => _diagnostics.RecordSerialPortOpenFailure();

        protected void RecordResponseTimeout() => _diagnostics.RecordResponseTimeout();

        protected void RecordFrameError() => _diagnostics.RecordFrameError();

        private static bool IsConnectionFailure(Exception ex)
        {
            if (ex == null) return false;
            return ex is InduLinkConnectionException ||
                   ex is InduLinkWriteUncertainException ||
                   ex is InduLinkTimeoutException ||
                   ex is System.IO.IOException ||
                   ex is System.Net.Sockets.SocketException ||
                   IsConnectionFailure(ex.InnerException);
        }

        private static bool IsWriteOutcomeUncertain(Exception ex)
        {
            if (ex == null) return false;
            if (ex is InduLinkWriteUncertainException) return false;
            if (ex is InduLinkTimeoutException || ex is TimeoutException ||
                ex is InduLinkConnectionException || ex is System.IO.IOException ||
                ex is System.Net.Sockets.SocketException)
                return true;
            return IsWriteOutcomeUncertain(ex.InnerException);
        }

        private void ValidateDeviceId(string requestDeviceId)
        {
            if (!string.Equals(DeviceId, requestDeviceId, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException(string.Format("Request device '{0}' does not match client device '{1}'.", requestDeviceId, DeviceId));
        }

        private void ValidateRequests(IEnumerable<string> deviceIds)
        {
            foreach (var deviceId in deviceIds) ValidateDeviceId(deviceId);
        }

        private static CancellationTokenSource CreateOperationCancellation(TimeSpan? timeout, CancellationToken cancellationToken)
        {
            var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            if (timeout.HasValue) source.CancelAfter(timeout.Value);
            return source;
        }

        // Task.WaitAsync 的快路径不分配 TaskCompletionSource/WhenAny，而本方法在每个未同步完成的
        // 读写操作上都会被调用。取消时它抛 TaskCanceledException（OperationCanceledException 子类），
        // 调用方的 catch 分支和取消判定语义保持不变。
        private static async Task<T> AwaitWithCancellation<T>(Task<T> task, CancellationToken cancellationToken)
        {
            if (task == null) throw new ArgumentNullException(nameof(task));
            if (task.IsCompleted) return await task.ConfigureAwait(false);
            return await task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }

        private static async Task AwaitWithCancellation(Task task, CancellationToken cancellationToken)
        {
            if (task == null) throw new ArgumentNullException(nameof(task));
            if (task.IsCompleted)
            {
                await task.ConfigureAwait(false);
                return;
            }

            await task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }

        private bool RetainOperationLockUntilCoreCompletes(Task coreTask, string operationName)
        {
            if (coreTask == null)
                return false;

            coreTask.ContinueWith(
                completed =>
                {
                    try
                    {
                        if (completed.IsFaulted)
                        {
                            var aggregate = completed.Exception;
                            var flattened = aggregate == null ? null : aggregate.Flatten();
                            Exception error = flattened;
                            if (flattened != null && flattened.InnerExceptions.Count == 1)
                                error = flattened.InnerExceptions[0];

                            _logger.Error(
                                string.Format(
                                    "Late {0} core task failed after its caller stopped waiting | Device={1} | Protocol={2}",
                                    operationName,
                                    DeviceId,
                                    Kind),
                                error);
                        }
                    }
                    finally
                    {
                        // Ownership of the semaphore was transferred by the timed-out or
                        // cancelled caller. Do not admit a new transport operation until the
                        // non-cooperative core task has actually stopped touching the connection.
                        _operationLock.Release();
                    }
                },
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
            return true;
        }

        private static DataValue BadValue(ReadRequest request, string message)
        {
            return new DataValue(request.Address, request.DataType, null, null, QualityStatus.Bad, DateTimeOffset.UtcNow, message);
        }

        private static BatchReadResult CreateBadBatch(IEnumerable<ReadRequest> requests, string message)
        {
            return new BatchReadResult(requests.Select(x => BadValue(x, message)).ToList());
        }

        protected void ThrowIfDisposed()
        {
            if (Volatile.Read(ref _disposed) != 0) throw new ObjectDisposedException(GetType().FullName);
        }

        /// <summary>
        /// 获取释放时等待轮询器和当前操作的最长时间。非协作协议实现超时后，真正的协议资源释放会延后到当前操作结束。
        /// </summary>
        protected virtual TimeSpan DisposeWaitTimeout
        {
            get { return DefaultDisposeWaitTimeout; }
        }

        public void Dispose()
        {
            DisposeAsync().AsTask().GetAwaiter().GetResult();
        }

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

            var disposeTimeout = DisposeWaitTimeout;
            if (disposeTimeout <= TimeSpan.Zero)
                disposeTimeout = DefaultDisposeWaitTimeout;

            if (_pollingScheduler is IAsyncDisposable asyncPollingScheduler)
            {
                try
                {
                    await asyncPollingScheduler.DisposeAsync().AsTask().WaitAsync(disposeTimeout).ConfigureAwait(false);
                }
                catch (TimeoutException ex)
                {
                    _logger.Error(
                        string.Format("Polling scheduler disposal exceeded the configured budget | Device={0} | Protocol={1}", DeviceId, Kind),
                        ex);
                }
                catch (Exception ex)
                {
                    _logger.Error(
                        string.Format("Polling scheduler disposal failed | Device={0} | Protocol={1}", DeviceId, Kind),
                        ex);
                }
            }
            else
            {
                _pollingScheduler.Dispose();
            }

            if (!await _operationLock.WaitAsync(disposeTimeout).ConfigureAwait(false))
            {
                _logger.Error(
                    string.Format("Client disposal deferred because an operation did not release the connection lock | Device={0} | Protocol={1}", DeviceId, Kind),
                    new TimeoutException("The client operation lock was not released before disposal timed out."));
                _ = FinishDisposeAfterOperationAsync();
                return;
            }

            try
            {
                DisposeCore();
                _diagnostics.SetStatus(ConnectionStatus.Disconnected);
            }
            finally
            {
                _operationLock.Release();
            }
        }

        private async Task FinishDisposeAfterOperationAsync()
        {
            try
            {
                await _operationLock.WaitAsync().ConfigureAwait(false);
                try
                {
                    DisposeCore();
                    _diagnostics.SetStatus(ConnectionStatus.Disconnected);
                }
                finally
                {
                    _operationLock.Release();
                }
            }
            catch (Exception ex)
            {
                _logger.Error(
                    string.Format("Deferred client disposal failed | Device={0} | Protocol={1}", DeviceId, Kind),
                    ex);
            }
        }

        protected virtual void DisposeCore() { }
    }
}
