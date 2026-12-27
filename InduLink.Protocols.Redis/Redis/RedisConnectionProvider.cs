using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using StackExchange.Redis;

namespace InduLink.Protocols.Redis
{
    /// <summary>
    /// Provides a shared StackExchange.Redis connection for an endpoint/configuration key.
    /// ConnectionMultiplexer is thread-safe and is intentionally owned by this provider,
    /// not by an individual RedisClient instance.
    /// </summary>
    public interface IRedisConnectionProvider : IDisposable
    {
        Task<ConnectionMultiplexer> GetOrCreateAsync(
            string key,
            Func<Task<ConnectionMultiplexer>> connectAsync,
            CancellationToken cancellationToken);
    }

    /// <summary>
    /// Reuses one ConnectionMultiplexer per Redis endpoint and connection configuration.
    /// Failed connection tasks are removed so a later connect can retry cleanly.
    /// </summary>
    public sealed class RedisConnectionProvider : IRedisConnectionProvider
    {
        private readonly object _sync = new();
        private readonly Dictionary<string, TaskCompletionSource<ConnectionMultiplexer>>
            _connections = new(StringComparer.Ordinal);
        private bool _is_disposed;

        /// <summary>
        /// Process-wide provider for applications that do not need an explicit lifetime owner.
        /// </summary>
        public static RedisConnectionProvider Shared { get; } = new RedisConnectionProvider();

        public async Task<ConnectionMultiplexer> GetOrCreateAsync(
            string key,
            Func<Task<ConnectionMultiplexer>> connectAsync,
            CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            ArgumentNullException.ThrowIfNull(connectAsync);
            cancellationToken.ThrowIfCancellationRequested();

            TaskCompletionSource<ConnectionMultiplexer> entry;
            bool is_owner;
            lock (_sync)
            {
                ObjectDisposedException.ThrowIf(_is_disposed, this);
                is_owner = !_connections.TryGetValue(key, out entry);
                if (is_owner)
                {
                    entry = new(TaskCreationOptions.RunContinuationsAsynchronously);
                    _connections.Add(key, entry);
                }
            }

            // 共享连接由提供者持有，单个调用方只能取消自己的等待。
            if (is_owner) _ = OpenConnectionAsync(key, connectAsync, entry);
            var connection = await entry.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            lock (_sync)
            {
                ObjectDisposedException.ThrowIf(_is_disposed, this);
                return connection;
            }
        }

        private async Task OpenConnectionAsync(
            string key, Func<Task<ConnectionMultiplexer>> factory,
            TaskCompletionSource<ConnectionMultiplexer> entry)
        {
            ConnectionMultiplexer connection;
            try
            {
                connection = await factory().ConfigureAwait(false);
            }
            catch (Exception error)
            {
                lock (_sync) _connections.Remove(key);
                if (error is OperationCanceledException cancelled)
                    entry.TrySetCanceled(cancelled.CancellationToken);
                else
                    ReportFailure(entry, error);
                return;
            }

            // 释放方可能已结束所有等待，此时迟到的连接仍由创建者回收。
            if (!entry.TrySetResult(connection)) CloseConnection(connection);
        }

        private static void ReportFailure(
            TaskCompletionSource<ConnectionMultiplexer> entry, Exception error)
        {
            // 等待者可能全部取消，仍需观察底层故障，其他等待者可正常收到原异常。
            if (entry.TrySetException(error)) _ = entry.Task.Exception;
        }

        public void Dispose()
        {
            List<ConnectionMultiplexer> ready = new();
            lock (_sync)
            {
                if (_is_disposed) return;
                _is_disposed = true;
                foreach (var entry in _connections.Values)
                {
                    ReportFailure(entry, new ObjectDisposedException(nameof(RedisConnectionProvider)));
                    if (entry.Task.IsCompletedSuccessfully) ready.Add(entry.Task.Result);
                }
                _connections.Clear();
            }

            foreach (var connection in ready) CloseConnection(connection);
        }

        private static void CloseConnection(ConnectionMultiplexer connection)
        {
            try { connection?.Dispose(); }
            catch (Exception error) { Trace.TraceError("Redis 释放连接失败，{0}", error); }
        }
    }
}
