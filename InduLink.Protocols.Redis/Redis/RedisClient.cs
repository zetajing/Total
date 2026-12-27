using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Diagnostics;
using InduLink.Exceptions;
using InduLink.Runtime;
using InduLink.Runtime.Polling;
using InduLink.Protocols.Common;
using StackExchange.Redis;

namespace InduLink.Protocols.Redis
{
    public sealed class RedisClientOptions
    {
        public string DeviceId { get; set; }
        public string Host { get; set; }
        public int Port { get; set; } = 6379;
        public string Username { get; set; }
        public string Password { get; set; }
        public int Database { get; set; }
        public bool Ssl { get; set; }
        public int ConnectTimeoutMilliseconds { get; set; } = 5000;
        public int OperationTimeoutMilliseconds { get; set; } = 5000;
    }

    /// <summary>Redis 键值客户端。工业地址直接映射为 Redis key。</summary>
    public sealed class RedisClient : InduLinkClientBase, IKeyValueClient
    {
        private readonly RedisClientOptions _options;
        private readonly IRedisConnectionProvider _connectionProvider;
        private ConnectionMultiplexer _connection;
        private IDatabase _database;

        public RedisClient(RedisClientOptions options, IInduLinkLogger logger = null,
            IPollingScheduler pollingScheduler = null, IRedisConnectionProvider connectionProvider = null)
            : base(GetDeviceId(options), ProtocolKind.Redis, pollingScheduler ?? new PollingScheduler(logger),
                logger ?? NullInduLinkLogger.Instance, options.OperationTimeoutMilliseconds)
        {
            _options = options;
            _connectionProvider = connectionProvider ?? RedisConnectionProvider.Shared;
            if (string.IsNullOrWhiteSpace(options.Host)) throw new ArgumentException("Redis host is required.", nameof(options));
            if (options.Port <= 0 || options.Port > 65535) throw new ArgumentOutOfRangeException(nameof(options.Port));
            if (options.Database < 0) throw new ArgumentOutOfRangeException(nameof(options.Database));
            if (options.ConnectTimeoutMilliseconds <= 0 || options.OperationTimeoutMilliseconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(options), "Timeouts must be positive.");
        }

        private static string GetDeviceId(RedisClientOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrWhiteSpace(options.DeviceId)) throw new ArgumentException("Device ID is required.", nameof(options));
            return options.DeviceId;
        }

        public override bool IsConnected { get { return _connection != null && _connection.IsConnected; } }

        public Task<KeyValueValue> GetAsync(string key, CancellationToken cancellationToken)
        {
            ValidateKey(key);
            return ExecuteExclusiveAsync(async token =>
            {
                EnsureConnected();
                var value = await _database.StringGetAsync(key).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                return ToKeyValueValue(key, value);
            }, cancellationToken);
        }

        public Task<IReadOnlyList<KeyValueValue>> GetManyAsync(
            IReadOnlyCollection<string> keys,
            CancellationToken cancellationToken)
        {
            if (keys == null) throw new ArgumentNullException(nameof(keys));
            var requestedKeys = keys.ToArray();
            foreach (var key in requestedKeys) ValidateKey(key);

            return ExecuteExclusiveAsync(async token =>
            {
                EnsureConnected();
                var values = await _database.StringGetAsync(requestedKeys.Select(key => (RedisKey)key).ToArray()).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                var result = new List<KeyValueValue>(requestedKeys.Length);
                for (var i = 0; i < requestedKeys.Length; i++) result.Add(ToKeyValueValue(requestedKeys[i], values[i]));
                return (IReadOnlyList<KeyValueValue>)result;
            }, cancellationToken);
        }

        public Task SetAsync(string key, byte[] value, CancellationToken cancellationToken)
        {
            ValidateKey(key);
            if (value == null) throw new ArgumentNullException(nameof(value));
            return ExecuteExclusiveWriteAsync(async token =>
            {
                EnsureConnected();
                token.ThrowIfCancellationRequested();
                if (!await _database.StringSetAsync(key, value).ConfigureAwait(false))
                    throw new InduLinkProtocolException("Redis SET returned false.");
                token.ThrowIfCancellationRequested();
            }, cancellationToken);
        }

        public Task SetManyAsync(IReadOnlyCollection<KeyValueWrite> entries, CancellationToken cancellationToken)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            var requestedEntries = entries.ToArray();
            foreach (var entry in requestedEntries)
            {
                if (entry == null) throw new ArgumentException("Key/value entries cannot contain null entries.", nameof(entries));
                ValidateKey(entry.Key);
            }

            return ExecuteExclusiveWriteAsync(async token =>
            {
                EnsureConnected();
                var pairs = requestedEntries
                    .Select(entry => new KeyValuePair<RedisKey, RedisValue>(entry.Key, entry.Value))
                    .ToArray();
                token.ThrowIfCancellationRequested();
                if (!await _database.StringSetAsync(pairs).ConfigureAwait(false))
                    throw new InduLinkProtocolException("Redis batch SET returned false.");
                token.ThrowIfCancellationRequested();
            }, cancellationToken);
        }

        internal ConfigurationOptions BuildConfiguration()
        {
            var configuration = new ConfigurationOptions
            {
                // 允许连接自动恢复，但断线期间的操作不能在恢复后补发。
                AbortOnConnectFail = false,
                BacklogPolicy = BacklogPolicy.FailFast,
                ConnectTimeout = _options.ConnectTimeoutMilliseconds,
                SyncTimeout = _options.OperationTimeoutMilliseconds,
                AsyncTimeout = _options.OperationTimeoutMilliseconds,
                User = _options.Username,
                Password = _options.Password,
                Ssl = _options.Ssl
            };
            configuration.EndPoints.Add(_options.Host, _options.Port);
            return configuration;
        }

        protected override async Task ConnectCoreAsync(CancellationToken cancellationToken)
        {
            DetachConnection();
            var configuration = BuildConfiguration();
            try
            {
                var connection = await _connectionProvider.GetOrCreateAsync(
                    BuildConnectionKey(_options),
                    () => ConnectionMultiplexer.ConnectAsync(configuration),
                    cancellationToken).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                _database = connection.GetDatabase(_options.Database);
                _connection = connection;
            }
            catch (OperationCanceledException) { DetachConnection(); throw; }
            catch (Exception ex) { DetachConnection(); throw new InduLinkConnectionException("Failed to connect Redis.", ex); }
        }

        protected override Task DisconnectCoreAsync(CancellationToken cancellationToken)
        { cancellationToken.ThrowIfCancellationRequested(); DetachConnection(); return Task.CompletedTask; }

        protected override async Task<DataValue> ReadCoreAsync(ReadRequest request, CancellationToken cancellationToken)
        {
            EnsureConnected();
            var value = await _database.StringGetAsync(request.Address).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (value.IsNull) return new DataValue(request.Address, request.DataType, null, null,
                QualityStatus.Bad, DateTimeOffset.UtcNow, "Redis key does not exist.");
            var bytes = (byte[])value;
            return new DataValue(request.Address, request.DataType, TextValueCodec.Decode(request.DataType, bytes), bytes,
                QualityStatus.Good, DateTimeOffset.UtcNow, null);
        }

        protected override async Task<BatchReadResult> ReadManyCoreAsync(IReadOnlyCollection<ReadRequest> requests, CancellationToken cancellationToken)
        {
            EnsureConnected();
            var list = requests.ToList();
            var values = await _database.StringGetAsync(list.Select(x => (RedisKey)x.Address).ToArray()).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            var result = new List<DataValue>(list.Count);
            for (var i = 0; i < list.Count; i++)
            {
                var request = list[i]; var value = values[i];
                if (value.IsNull) result.Add(new DataValue(request.Address, request.DataType, null, null, QualityStatus.Bad, DateTimeOffset.UtcNow, "Redis key does not exist."));
                else { var bytes = (byte[])value; result.Add(new DataValue(request.Address, request.DataType, TextValueCodec.Decode(request.DataType, bytes), bytes, QualityStatus.Good, DateTimeOffset.UtcNow, null)); }
            }
            return new BatchReadResult(result);
        }

        protected override async Task WriteCoreAsync(WriteRequest request, CancellationToken cancellationToken)
        {
            EnsureConnected();
            var value = TextValueCodec.Encode(request.DataType, request.Value);
            cancellationToken.ThrowIfCancellationRequested();
            if (!await _database.StringSetAsync(request.Address, value).ConfigureAwait(false))
                throw new InduLinkProtocolException("Redis SET returned false.");
            cancellationToken.ThrowIfCancellationRequested();
        }

        protected override async Task WriteManyCoreAsync(IReadOnlyCollection<WriteRequest> requests, CancellationToken cancellationToken)
        {
            EnsureConnected();
            var entries = requests.Select(request => new KeyValuePair<RedisKey, RedisValue>(
                request.Address, TextValueCodec.Encode(request.DataType, request.Value))).ToArray();
            // 编码整个批次可能耗尽预算，Redis 的 SET 接口不接收取消令牌。
            cancellationToken.ThrowIfCancellationRequested();
            if (!await _database.StringSetAsync(entries).ConfigureAwait(false))
                throw new InduLinkProtocolException("Redis batch SET returned false.");
            cancellationToken.ThrowIfCancellationRequested();
        }

        private void EnsureConnected() { if (!IsConnected || _database == null) throw new InduLinkConnectionException("Redis client is not connected."); }

        private static KeyValueValue ToKeyValueValue(string key, RedisValue value)
        {
            return value.IsNull
                ? new KeyValueValue(key, null, false, DateTimeOffset.UtcNow)
                : new KeyValueValue(key, (byte[])value, true, DateTimeOffset.UtcNow);
        }

        private static void ValidateKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Redis key is required.", nameof(key));
        }
        protected override void OnOperationTimeout()
        {
            Logger.Warn("Redis operation timed out; keeping the shared ConnectionMultiplexer for its reconnect loop.");
        }

        protected override void DisposeCore() { DetachConnection(); }

        private void DetachConnection()
        {
            _database = null;
            Interlocked.Exchange(ref _connection, null);
            // The provider owns the shared multiplexer. A client disconnect must not
            // tear down connections used by other RedisClient instances.
        }

        private static string BuildConnectionKey(RedisClientOptions options)
        {
            using (var sha = SHA256.Create())
            {
                var passwordBytes = Encoding.UTF8.GetBytes(options.Password ?? string.Empty);
                var passwordHash = Convert.ToBase64String(sha.ComputeHash(passwordBytes));
                return string.Format(
                    "{0}:{1}|{2}|ssl={3}|connect={4}|operation={5}|password={6}",
                    options.Host,
                    options.Port,
                    options.Username ?? string.Empty,
                    options.Ssl,
                    options.ConnectTimeoutMilliseconds,
                    options.OperationTimeoutMilliseconds,
                    passwordHash);
            }
        }
    }
}
