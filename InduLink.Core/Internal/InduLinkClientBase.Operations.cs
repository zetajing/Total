using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Exceptions;

namespace InduLink.Runtime
{
    /// <summary>统一执行单点和批量读写，并维护超时、锁和诊断状态。</summary>
    public abstract partial class InduLinkClientBase
    {
        private const string QUEUE_TIMEOUT = "Operation expired in queue before dispatch.";
        private const string UNKNOWN_WRITE =
            "Industrial write outcome is unknown; the write was not replayed.";

        public async Task<DataValue> ReadAsync(
            ReadRequest request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            ValidateDeviceId(request.DeviceId);
            var budget = request.Timeout ?? _defaultOperationTimeout;
            return await ExecuteReadAsync(
                token => ReadCoreAsync(request, token), budget, "read", cancellationToken,
                RecordReadResult, message => BadValue(request, message)).ConfigureAwait(false);
        }

        public async Task<BatchReadResult> ReadManyAsync(
            IReadOnlyCollection<ReadRequest> requests, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(requests);
            if (requests.Count == 0) return new BatchReadResult(Array.Empty<DataValue>());
            // 一次遍历完成设备校验和预算计算，整批共享最长超时。
            var budget = _defaultOperationTimeout;
            foreach (var request in requests)
            {
                ValidateDeviceId(request.DeviceId);
                if (request.Timeout > budget) budget = request.Timeout.Value;
            }

            return await ExecuteReadAsync(
                token => ReadManyCoreAsync(requests, token), budget, "batch read",
                cancellationToken,
                RecordBatchResult, message => CreateBadBatch(requests, message))
                .ConfigureAwait(false);
        }

        // has_external_buffer 表示驱动直接写入调用方对象，必须等驱动退出才能交还对象。
        private async Task<TResult> ExecuteReadAsync<TResult>(
            Func<CancellationToken, Task<TResult>> read, TimeSpan budget, string name,
            CancellationToken token, Action<TResult, long> record = null,
            Func<string, TResult> bad = null, bool has_external_buffer = false)
        {
            var elapsed = Stopwatch.StartNew();
            var timeout = await AcquireOperationAsync(elapsed, budget, token).ConfigureAwait(false);
            if (timeout == TimeSpan.Zero)
                return ReturnBadOrThrow(bad, new InduLinkQueueTimeoutException(QUEUE_TIMEOUT));
            Task<TResult> pending = null;
            bool can_release = true;
            try
            {
                ThrowIfDisposed();
                using var source = CreateOperationCancellation(timeout, token);
                pending = read(source.Token);
                var completion = has_external_buffer ? pending : pending.WaitAsync(source.Token);
                var result = await completion.ConfigureAwait(false);
                source.Token.ThrowIfCancellationRequested();
                if (record == null) RecordSuccess(elapsed.ElapsedMilliseconds);
                else record(result, elapsed.ElapsedMilliseconds);
                return result;
            }
            catch (OperationCanceledException)
            {
                can_release = false;
                if (token.IsCancellationRequested) throw;
                return ReturnBadOrThrow(bad, HandleReadTimeout(name, elapsed.ElapsedMilliseconds));
            }
            catch (Exception error) when (error is not ObjectDisposedException || pending != null)
            {
                RecordFailure(error, IsConnectionFailure(error), elapsed.ElapsedMilliseconds);
                if (bad == null) throw;
                return bad(error.Message);
            }
            finally
            {
                _operations.ReleaseAfterDriverTask(can_release ? null : pending, name);
            }
        }

        // 普通点位用坏质量表示超时，专用协议读取没有质量字段，只能抛出异常。
        private static TResult ReturnBadOrThrow<TResult>(
            Func<string, TResult> bad, InduLinkTimeoutException error)
        {
            if (bad == null) throw error;
            return bad(error.Message);
        }

        private InduLinkTimeoutException HandleReadTimeout(string name, long elapsed_ms)
        {
            HandleOperationTimeoutSafely();
            var error = new InduLinkTimeoutException($"Industrial {name} operation timed out.");
            RecordFailure(error, true, elapsed_ms);
            return error;
        }

        private async ValueTask<TimeSpan> AcquireOperationAsync(
            Stopwatch elapsed, TimeSpan budget, CancellationToken token)
        {
            var remaining = await _operations.AcquireAsync(elapsed, budget, token)
                .ConfigureAwait(false);
            if (remaining == TimeSpan.Zero)
            {
                // 排队过期不应关闭另一个请求仍在使用的连接。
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
            await ExecuteWriteAsync(
                token => WriteCoreAsync(request, token), budget, "write", cancellationToken)
                .ConfigureAwait(false);
        }

        public async Task WriteManyAsync(
            IReadOnlyCollection<WriteRequest> requests, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(requests);
            if (requests.Count == 0) return;
            var budget = _defaultOperationTimeout;
            foreach (var request in requests)
            {
                ValidateDeviceId(request.DeviceId);
                if (request.Timeout > budget) budget = request.Timeout.Value;
            }

            await ExecuteWriteAsync(
                token => WriteManyCoreAsync(requests, token), budget, "batch write",
                cancellationToken)
                .ConfigureAwait(false);
        }

        private async Task ExecuteWriteAsync(
            Func<CancellationToken, Task> write, TimeSpan budget, string name,
            CancellationToken token)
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
                pending = write(source.Token);
                await pending.WaitAsync(source.Token).ConfigureAwait(false);
                source.Token.ThrowIfCancellationRequested();
                RecordSuccess(elapsed.ElapsedMilliseconds);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                can_release = false;
                throw HandleWriteTimeout(name, elapsed.ElapsedMilliseconds);
            }
            catch (Exception error)
            {
                if (error is OperationCanceledException && token.IsCancellationRequested)
                    can_release = false;
                var reported = GetReportedWriteException(pending, error, UNKNOWN_WRITE);
                RecordFailure(reported, IsConnectionFailure(reported), elapsed.ElapsedMilliseconds);
                if (ReferenceEquals(error, reported)) throw;
                throw reported;
            }
            finally
            {
                _operations.ReleaseAfterDriverTask(can_release ? null : pending, name);
            }
        }

        private InduLinkWriteUncertainException HandleWriteTimeout(string name, long elapsed_ms)
        {
            HandleOperationTimeoutSafely();
            var cause = new InduLinkTimeoutException($"Industrial {name} operation timed out.");
            var error = new InduLinkWriteUncertainException(UNKNOWN_WRITE, cause);
            RecordFailure(error, true, elapsed_ms);
            return error;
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
