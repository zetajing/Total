using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Exceptions;

namespace InduLink.Runtime
{
    /// <summary>统一执行单点和批量读写，并维护超时、锁和诊断状态。</summary>
    public abstract partial class InduLinkClientBase
    {
        private int _waiting_operations;
        private long _queue_timeout_count;
        private const string QUEUE_TIMEOUT = "Operation expired in queue before dispatch.";
        private const string UNKNOWN_WRITE =
            "Industrial write outcome is unknown; the write was not replayed.";

        public async Task<DataValue> ReadAsync(
            ReadRequest request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            ValidateDeviceId(request.DeviceId);
            var budget = request.Timeout ?? _defaultOperationTimeout;
            return await ExecuteReadAsync<ReadRequest, DataValue>(
                request, budget, "read", cancellationToken,
                ReadCoreAsync, RecordReadResult, BadValue).ConfigureAwait(false);
        }

        public async Task<BatchReadResult> ReadManyAsync(
            IReadOnlyCollection<ReadRequest> requests, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(requests);
            if (requests.Count == 0) return new BatchReadResult(Array.Empty<DataValue>());
            ValidateRequests(requests.Select(item => item.DeviceId));
            var budget = OperationExecutor.GetBatchTimeout(
                requests.Select(item => item.Timeout), _defaultOperationTimeout);
            return await ExecuteReadAsync<IReadOnlyCollection<ReadRequest>, BatchReadResult>(
                requests, budget, "batch read", cancellationToken,
                ReadManyCoreAsync, RecordBatchResult, CreateBadBatch).ConfigureAwait(false);
        }

        private async Task<TResult> ExecuteReadAsync<TRequest, TResult>(
            TRequest request, TimeSpan budget, string name, CancellationToken token,
            Func<TRequest, CancellationToken, Task<TResult>> read,
            Action<TResult, long> record, Func<TRequest, string, TResult> bad)
        {
            var elapsed = Stopwatch.StartNew();
            var timeout = await AcquireOperationAsync(elapsed, budget, token).ConfigureAwait(false);
            if (timeout == TimeSpan.Zero) return bad(request, QUEUE_TIMEOUT);
            Task<TResult> pending = null;
            bool can_release = true;
            try
            {
                ThrowIfDisposed();
                using var source = CreateOperationCancellation(timeout, token);
                pending = read(request, source.Token);
                var result = await AwaitWithCancellation(pending, source.Token).ConfigureAwait(false);
                record(result, elapsed.ElapsedMilliseconds);
                return result;
            }
            catch (OperationCanceledException)
            {
                bool is_cancelled = token.IsCancellationRequested;
                if (!is_cancelled) HandleOperationTimeoutSafely();
                can_release = !RetainOperationLockUntilCoreCompletes(pending, name);
                if (is_cancelled) throw;
                var error = new InduLinkTimeoutException($"Industrial {name} operation timed out.");
                RecordFailure(error, true, elapsed.ElapsedMilliseconds);
                return bad(request, error.Message);
            }
            catch (Exception error) when (error is not ObjectDisposedException || pending != null)
            {
                RecordFailure(error, IsConnectionFailure(error), elapsed.ElapsedMilliseconds);
                return bad(request, error.Message);
            }
            finally
            {
                if (can_release) _operationLock.Release();
            }
        }

        private async ValueTask<TimeSpan> AcquireOperationAsync(
            Stopwatch elapsed, TimeSpan budget, CancellationToken token)
        {
            TimeSpan remaining;
            Interlocked.Increment(ref _waiting_operations);
            try
            {
                remaining = await OperationExecutor.AcquireAsync(
                    _operationLock, elapsed, budget, token).ConfigureAwait(false);
            }
            finally
            {
                Interlocked.Decrement(ref _waiting_operations);
            }
            if (remaining == TimeSpan.Zero)
            {
                // 排队过期不应关闭另一个请求仍在使用的连接。
                Interlocked.Increment(ref _queue_timeout_count);
                var error = new InduLinkQueueTimeoutException(QUEUE_TIMEOUT);
                RecordFailure(error, false, elapsed.ElapsedMilliseconds);
            }
            return remaining;
        }

        public async Task WriteAsync(WriteRequest request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            ValidateDeviceId(request.DeviceId);
            var budget = request.Timeout ?? _defaultOperationTimeout;
            await ExecuteWriteAsync(request, budget, "write", cancellationToken, WriteCoreAsync)
                .ConfigureAwait(false);
        }

        public async Task WriteManyAsync(
            IReadOnlyCollection<WriteRequest> requests, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(requests);
            if (requests.Count == 0) return;
            ValidateRequests(requests.Select(item => item.DeviceId));
            var budget = OperationExecutor.GetBatchTimeout(
                requests.Select(item => item.Timeout), _defaultOperationTimeout);
            await ExecuteWriteAsync(
                requests, budget, "batch write", cancellationToken, WriteManyCoreAsync)
                .ConfigureAwait(false);
        }

        private async Task ExecuteWriteAsync<TRequest>(
            TRequest request, TimeSpan budget, string name, CancellationToken token,
            Func<TRequest, CancellationToken, Task> write)
        {
            var elapsed = Stopwatch.StartNew();
            var timeout = await AcquireOperationAsync(elapsed, budget, token).ConfigureAwait(false);
            if (timeout == TimeSpan.Zero) throw new InduLinkQueueTimeoutException(QUEUE_TIMEOUT);
            Task pending = null;
            bool can_release = true;
            try
            {
                ThrowIfDisposed();
                using var source = CreateOperationCancellation(timeout, token);
                pending = write(request, source.Token);
                await AwaitWithCancellation(pending, source.Token).ConfigureAwait(false);
                RecordSuccess(elapsed.ElapsedMilliseconds);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                HandleOperationTimeoutSafely();
                can_release = !RetainOperationLockUntilCoreCompletes(pending, name);
                var cause = new InduLinkTimeoutException($"Industrial {name} operation timed out.");
                var error = new InduLinkWriteUncertainException(UNKNOWN_WRITE, cause);
                RecordFailure(error, true, elapsed.ElapsedMilliseconds);
                throw error;
            }
            catch (Exception error)
            {
                can_release = ShouldReleaseWriteLock(pending, error, token, name);
                var reported = GetReportedWriteException(pending, error, UNKNOWN_WRITE);
                RecordFailure(reported, IsConnectionFailure(reported), elapsed.ElapsedMilliseconds);
                if (ReferenceEquals(error, reported)) throw;
                throw reported;
            }
            finally
            {
                if (can_release) _operationLock.Release();
            }
        }

        private bool ShouldReleaseWriteLock(
            Task coreTask,
            Exception exception,
            CancellationToken cancellationToken,
            string operationName)
        {
            var cancelled = exception as OperationCanceledException;
            var retainLock = cancelled != null &&
                cancellationToken.IsCancellationRequested &&
                RetainOperationLockUntilCoreCompletes(coreTask, operationName);
            return !retainLock;
        }

        private static Exception GetReportedWriteException(Task coreTask, Exception exception, string uncertainMessage)
        {
            var cancelled = exception as OperationCanceledException;
            var outcomeIsUncertain = (cancelled != null && coreTask != null) ||
                (cancelled == null && IsWriteOutcomeUncertain(exception));

            return outcomeIsUncertain
                ? new InduLinkWriteUncertainException(uncertainMessage, exception)
                : exception;
        }
    }
}
