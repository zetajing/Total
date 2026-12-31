using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Threading.Channels;
using InduLink.Abstractions;
using InduLink.Diagnostics;
using InduLink.Runtime;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace InduLink.Protocols.Mqtt
{
    /// <summary>MQTT Tag 网关主题、批量和心跳配置。</summary>
    public sealed class MqttTagGatewayOptions
    {
        public string RootTopic { get; set; } = "industrial/v1";
        public int QualityOfService { get; set; } = 1;
        public bool RetainTelemetry { get; set; } = true;
        public int MaxCommandItems { get; set; } = 200;
        public int MaxCommandPayloadBytes { get; set; } = 64 * 1024;
        /// <summary>每类任务单独计算的容量上限，包括执行中和等待中的任务。</summary>
        public int MaxPendingWorkItems { get; set; } = 256;
        /// <summary>命令和点位推送各自的并发上限。状态推送另有独立名额。</summary>
        public int MaxConcurrentCommands { get; set; } = 4;
        /// <summary>启用后写请求必须带 correlationId。同一桥接实例内缓存已完成的写入结果。</summary>
        public bool EnableCommandDeduplication { get; set; }
        public TimeSpan CommandCacheDuration { get; set; } = TimeSpan.FromMinutes(5);
        public int MaxCachedCommands { get; set; } = 10000;
        public TimeSpan HeartbeatInterval { get; set; } = TimeSpan.FromSeconds(15);
        public TimeSpan ShutdownTimeout { get; set; } = TimeSpan.FromSeconds(3);
    }

    public interface IMqttTagGatewayBridge : IDisposable
    {
        bool IsRunning { get; }
        Task StartAsync(CancellationToken cancellationToken);
        Task StopAsync(CancellationToken cancellationToken);
    }

    /// <summary>在 MQTT Broker 与统一工业 Tag 网关之间提供快照、变化推送和读写命令。</summary>
    public sealed class MqttTagGatewayBridge : IMqttTagGatewayBridge
    {
        private readonly IMqttBrokerService _broker;
        private readonly IInduLinkTagGateway _gateway;
        private readonly MqttTagGatewayOptions _options;
        private readonly IInduLinkLogger _logger;
        private readonly SemaphoreSlim _lifecycleGate = new SemaphoreSlim(1, 1);
        private long _nextValueSequence;
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _valuePublishGates =
            new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);
        private readonly JsonSerializerSettings _jsonSettings;
        private readonly MqttWriteCache _writeCache;
        private WorkRun _run;
        private Task _heartbeatTask;
        private int _running;
        private int _disposed;

        public MqttTagGatewayBridge(
            IMqttBrokerService broker,
            IInduLinkTagGateway gateway,
            MqttTagGatewayOptions options = null,
            IInduLinkLogger logger = null)
        {
            _broker = broker ?? throw new ArgumentNullException(nameof(broker));
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
            _options = CloneOptions(options ?? new MqttTagGatewayOptions());
            _logger = logger ?? NullInduLinkLogger.Instance;
            ValidateOptions(_options);
            if (_options.EnableCommandDeduplication)
                _writeCache = new MqttWriteCache(_options.MaxCachedCommands, _options.CommandCacheDuration, _logger);
            _jsonSettings = new JsonSerializerSettings
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver(),
                NullValueHandling = NullValueHandling.Include,
                DateTimeZoneHandling = DateTimeZoneHandling.Utc,
            };
            _jsonSettings.Converters.Add(new StringEnumConverter(new CamelCaseNamingStrategy()));
        }

        public bool IsRunning { get { return Volatile.Read(ref _running) != 0; } }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            WorkRun run;
            ThrowIfDisposed();
            await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                ThrowIfDisposed();
                if (IsRunning) return;
                if (!_broker.IsRunning) throw new InvalidOperationException("The MQTT broker must be running before the Tag gateway bridge starts.");

                run = new WorkRun(_options, _logger);
                _run = run;
                _broker.MessageReceived += BrokerOnMessageReceived;
                _gateway.ValuesChanged += GatewayOnValuesChanged;
                _gateway.DeviceStateChanged += GatewayOnDeviceStateChanged;
                Volatile.Write(ref _running, 1);
                _heartbeatTask = HeartbeatLoopAsync(run.Token);
            }
            finally
            {
                _lifecycleGate.Release();
            }

            using (var startupCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, run.Token))
            {
                try
                {
                    // 状态来自宿主缓存，先发布，避免离线设备拖延其他设备的在线通知。
                    await PublishDeviceStatesAsync(startupCancellation.Token).ConfigureAwait(false);
                    await PublishSnapshotAsync(run, startupCancellation.Token).ConfigureAwait(false);
                }
                catch
                {
                    try { await StopRunAsync(run, CancellationToken.None).ConfigureAwait(false); }
                    catch (ObjectDisposedException) when (Volatile.Read(ref _disposed) != 0) { }
                    throw;
                }
            }
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return StopRunAsync(null, cancellationToken);
        }

        private async Task StopRunAsync(WorkRun expectedRun, CancellationToken cancellationToken)
        {
            WorkRun run;
            Task heartbeat;
            await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (!IsRunning) return;
                // 旧快照延迟退出时，不得停止已经重新启动的桥接任务。
                if (expectedRun != null && !ReferenceEquals(expectedRun, _run)) return;
                Volatile.Write(ref _running, 0);
                _broker.MessageReceived -= BrokerOnMessageReceived;
                _gateway.ValuesChanged -= GatewayOnValuesChanged;
                _gateway.DeviceStateChanged -= GatewayOnDeviceStateChanged;
                run = _run;
                heartbeat = _heartbeatTask;
                _run = null;
                _heartbeatTask = null;
                if (run != null) run.StopAccepting();
            }
            finally
            {
                _lifecycleGate.Release();
            }

            if (run != null) run.Cancel();

            var tasks = new List<Task>();
            if (heartbeat != null) tasks.Add(heartbeat);
            if (run != null) tasks.AddRange(run.Workers);
            var completion = IgnoreFailureAsync(Task.WhenAll(tasks));
            if (run != null)
            {
                _ = completion.ContinueWith(
                    completed => run.Dispose(),
                    CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
            }

            if (!await WaitWithinAsync(completion, _options.ShutdownTimeout, cancellationToken).ConfigureAwait(false))
                _logger.Warn(string.Format("MQTT Tag gateway shutdown timed out after {0} ms; detached work will finish in the background.",
                    (long)_options.ShutdownTimeout.TotalMilliseconds));
        }

        public static bool IsClientPublishAllowed(string rootTopic, string clientId, string topic)
        {
            if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(topic)) return false;
            var prefix = NormalizeRoot(rootTopic) + "/requests/" + EncodeSegment(clientId) + "/";
            return string.Equals(topic, prefix + "read", StringComparison.Ordinal) ||
                   string.Equals(topic, prefix + "write", StringComparison.Ordinal);
        }

        public static bool IsClientSubscriptionAllowed(string rootTopic, string clientId, string topicFilter)
        {
            if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(topicFilter)) return false;
            var root = NormalizeRoot(rootTopic);
            if (string.Equals(topicFilter, root + "/devices/#", StringComparison.Ordinal) ||
                string.Equals(topicFilter, root + "/gateway/heartbeat", StringComparison.Ordinal)) return true;
            var responsePrefix = root + "/responses/" + EncodeSegment(clientId) + "/";
            return string.Equals(topicFilter, responsePrefix + "#", StringComparison.Ordinal) ||
                   topicFilter.StartsWith(responsePrefix, StringComparison.Ordinal);
        }

        private async Task PublishSnapshotAsync(WorkRun run, CancellationToken cancellationToken)
        {
            // 各设备独立完成读取和发布，慢设备不阻挡其他设备的首批数据。
            int limit = _gateway.Options.MaxConcurrentReads;
            if (limit <= 0) throw new ArgumentOutOfRangeException(nameof(_gateway.Options.MaxConcurrentReads));
            var options = new ParallelOptions
            {
                MaxDegreeOfParallelism = limit,
                CancellationToken = cancellationToken
            };
            await Parallel.ForEachAsync(_gateway.Devices, options, async (device, token) =>
            {
                var tags = _gateway.GetTags(device.Name);
                for (var offset = 0; offset < tags.Count; offset += _options.MaxCommandItems)
                {
                    var batch = tags.Skip(offset).Take(_options.MaxCommandItems)
                        .Select(tag => new TagGatewayReadItem(device.Name, tag.Name)).ToList();
                    var values = await _gateway.ReadAsync(batch, token).ConfigureAwait(false);
                    foreach (var value in values)
                        await PublishIfCurrentAsync(run, value, 0, token).ConfigureAwait(false);
                }
            }).ConfigureAwait(false);
        }

        private readonly record struct ValueSignature(DataType? Type, QualityStatus Quality, string Error,
            object Scalar, string Serialized);

        private sealed class PublishedValue
        {
            public long Sequence;
            public ValueSignature Signature;
        }

        private ValueSignature GetSignature(TagGatewayValue value)
        {
            // 标量直接复用装箱值。复杂和可变类型保存序列化快照，不保留原数组引用。
            bool scalar = value.Value is null or bool or byte or sbyte or short or ushort or int or uint
                or long or ulong or float or double or decimal or string;
            return new ValueSignature(value.DataType, value.Quality, value.ErrorMessage,
                scalar ? value.Value : null, scalar ? null : JsonConvert.SerializeObject(value.Value, _jsonSettings));
        }

        private async Task PublishIfCurrentAsync(WorkRun run, TagGatewayValue value, long sequence, CancellationToken token)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.DeviceName) ||
                string.IsNullOrWhiteSpace(value.TagName)) return;

            var key = value.DeviceName + "\u001f" + value.TagName;
            var gate = _valuePublishGates.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                token.ThrowIfCancellationRequested();
                // 快照序号为 0。并发批次可能后到先发，旧值不能覆盖新值。
                var published = run.PublishedValues.TryGetValue(key, out var previous);
                if (published && (sequence == 0 || sequence < previous.Sequence)) return;

                var signature = GetSignature(value);
                if (!published || previous.Signature != signature)
                    await PublishValueAsync(value, sequence == 0, token).ConfigureAwait(false);

                // 同值也推进序号，发布失败则保留上次成功状态，允许下次重发。
                if (!published) run.PublishedValues[key] = previous = new PublishedValue();
                previous.Sequence = sequence;
                previous.Signature = signature;
            }
            finally
            {
                gate.Release();
            }
        }

        private async Task PublishDeviceStatesAsync(CancellationToken cancellationToken)
        {
            foreach (var device in _gateway.Devices)
            {
                await PublishJsonAsync(
                    DeviceStateTopic(device.Name),
                    new { type = "deviceState", device, timestampUtc = DateTimeOffset.UtcNow },
                    _options.QualityOfService,
                    true,
                    cancellationToken).ConfigureAwait(false);
            }
        }

        private void BrokerOnMessageReceived(object sender, MqttBrokerMessageReceivedEventArgs args)
        {
            if (!IsRunning || !TryParseRequestTopic(args.Topic, out var encodedClientId, out var operation)) return;
            if (string.IsNullOrWhiteSpace(args.ClientId) ||
                !string.Equals(encodedClientId, EncodeSegment(args.ClientId), StringComparison.Ordinal))
            {
                _logger.Warn(string.Format("MQTT Tag gateway command rejected because the topic client does not match the connected client | Client={0} | Topic={1}",
                    args.ClientId, args.Topic));
                return;
            }
            var payloadLength = args.Payload == null ? 0 : args.Payload.Length;
            if (payloadLength > _options.MaxCommandPayloadBytes)
            {
                _logger.Warn(string.Format("MQTT Tag gateway command rejected because its payload is too large | Client={0} | Bytes={1} | Limit={2}",
                    args.ClientId, payloadLength, _options.MaxCommandPayloadBytes));
                return;
            }
            if (!QueueWork(WorkKind.Command, token => HandleCommandAsync(encodedClientId, operation, args.Payload, token)))
                _logger.Warn(string.Format("MQTT Tag gateway command rejected because the work queue is full | Client={0} | Limit={1}",
                    args.ClientId, _options.MaxPendingWorkItems));
        }

        private async Task HandleCommandAsync(string encodedClientId, string operation, byte[] payload, CancellationToken cancellationToken)
        {
            string correlationId = null;
            object response;
            try
            {
                var command = JsonConvert.DeserializeObject<MqttGatewayCommand>(Encoding.UTF8.GetString(payload ?? new byte[0]), _jsonSettings);
                if (command == null) throw new InvalidOperationException("Command payload cannot be null.");
                correlationId = NormalizeCorrelationId(command.CorrelationId);
                if (command.Items == null || command.Items.Count == 0) throw new InvalidOperationException("At least one command item is required.");
                if (command.Items.Count > _options.MaxCommandItems) throw new InvalidOperationException("The command exceeds the configured item limit.");
                if (command.Items.Any(item => item == null)) throw new InvalidOperationException("Command items cannot contain null entries.");

                if (string.Equals(operation, "read", StringComparison.Ordinal))
                {
                    var values = await _gateway.ReadAsync(command.Items.Select(item =>
                        new TagGatewayReadItem(item.Device, item.Tag)).ToList(), cancellationToken).ConfigureAwait(false);
                    response = new
                    {
                        type = "readResult",
                        correlationId,
                        items = values,
                        timestampUtc = DateTimeOffset.UtcNow,
                    };
                }
                else
                {
                    async Task<object> ExecuteWriteAsync()
                    {
                        var results = await _gateway.WriteAsync(command.Items.Select(item =>
                            new TagGatewayWriteItem(item.Device, item.Tag, item.Value)).ToList(), cancellationToken).ConfigureAwait(false);
                        return new { type = "writeResult", correlationId, items = results, timestampUtc = DateTimeOffset.UtcNow };
                    }

                    if (_writeCache == null)
                        response = await ExecuteWriteAsync().ConfigureAwait(false);
                    else if (string.IsNullOrWhiteSpace(command.CorrelationId))
                        response = CommandError(correlationId, "missing_correlation_id", "Write requests require a correlation ID.");
                    else
                        response = await _writeCache.ExecuteAsync(encodedClientId, correlationId,
                            JsonConvert.SerializeObject(command.Items, _jsonSettings), ExecuteWriteAsync, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                correlationId = string.IsNullOrWhiteSpace(correlationId) ? Guid.NewGuid().ToString("N") : correlationId;
                _logger.Error("MQTT Tag gateway command failed.", ex);
                response = new
                {
                    type = "error",
                    correlationId,
                    error = new { code = "command_failed", message = ex.Message },
                    timestampUtc = DateTimeOffset.UtcNow,
                };
            }

            // 设备执行结果已经确定。响应投递失败只能重发原结果，不能再次写设备。
            try
            {
                await PublishResponseAsync(encodedClientId, correlationId, response, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.Error("MQTT Tag gateway response failed. Retrying the original response once.", ex);
                await PublishResponseAsync(encodedClientId, correlationId, response, cancellationToken).ConfigureAwait(false);
            }
        }

        internal static object CommandError(string correlationId, string code, string message) =>
            new { type = "error", correlationId, error = new { code, message }, timestampUtc = DateTimeOffset.UtcNow };

        private void GatewayOnValuesChanged(object sender, TagGatewayValuesChangedEventArgs args)
        {
            var run = _run;
            if (!IsRunning || run == null) return;
            var sequence = Interlocked.Increment(ref _nextValueSequence);
            if (!run.TryQueue(WorkKind.Value, async token =>
            {
                foreach (var value in args.Values)
                    await PublishIfCurrentAsync(run, value, sequence, token).ConfigureAwait(false);
            }))
                _logger.Warn("MQTT Tag gateway value change was dropped because the work queue is full.");
        }

        private void GatewayOnDeviceStateChanged(object sender, TagGatewayDeviceStateChangedEventArgs args)
        {
            if (!QueueWork(WorkKind.State, token => PublishJsonAsync(
                DeviceStateTopic(args.Device.Name),
                new { type = "deviceState", device = args.Device, timestampUtc = DateTimeOffset.UtcNow },
                _options.QualityOfService,
                true,
                token))) _logger.Warn("MQTT Tag gateway device state change was dropped because the work queue is full.");
        }

        private Task PublishValueAsync(TagGatewayValue value, bool snapshot, CancellationToken cancellationToken)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.DeviceName) || string.IsNullOrWhiteSpace(value.TagName)) return Task.CompletedTask;
            return PublishJsonAsync(
                ValueTopic(value.DeviceName, value.TagName),
                new { type = snapshot ? "snapshot" : "change", item = value, timestampUtc = DateTimeOffset.UtcNow },
                _options.QualityOfService,
                _options.RetainTelemetry,
                cancellationToken);
        }

        private async Task HeartbeatLoopAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(_options.HeartbeatInterval, cancellationToken).ConfigureAwait(false);
                    await PublishJsonAsync(
                        Root + "/gateway/heartbeat",
                        new { type = "heartbeat", timestampUtc = DateTimeOffset.UtcNow },
                        0, false, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    _logger.Error("MQTT Tag gateway heartbeat failed. Retrying at the next interval.", ex);
                }
            }
        }

        private Task PublishResponseAsync(string encodedClientId, string correlationId, object response, CancellationToken cancellationToken)
        {
            return PublishJsonAsync(
                Root + "/responses/" + encodedClientId + "/" + EncodeSegment(correlationId),
                response,
                _options.QualityOfService,
                false,
                cancellationToken);
        }

        private Task PublishJsonAsync(string topic, object value, int qualityOfService, bool retain, CancellationToken cancellationToken)
        {
            var payload = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(value, _jsonSettings));
            return _broker.PublishAsync(topic, payload, qualityOfService, retain, cancellationToken);
        }

        private string ValueTopic(string device, string tag)
        {
            return Root + "/devices/" + EncodeSegment(device) + "/tags/" + EncodeSegment(tag);
        }

        private string DeviceStateTopic(string device)
        {
            return Root + "/devices/" + EncodeSegment(device) + "/state";
        }

        private bool TryParseRequestTopic(string topic, out string encodedClientId, out string operation)
        {
            encodedClientId = null;
            operation = null;
            var prefix = Root + "/requests/";
            if (string.IsNullOrWhiteSpace(topic) || !topic.StartsWith(prefix, StringComparison.Ordinal)) return false;
            var remainder = topic.Substring(prefix.Length);
            var segments = remainder.Split('/');
            if (segments.Length != 2 || string.IsNullOrWhiteSpace(segments[0])) return false;
            if (segments[1] != "read" && segments[1] != "write") return false;
            encodedClientId = segments[0];
            operation = segments[1];
            return true;
        }

        private bool QueueWork(WorkKind kind, Func<CancellationToken, Task> action)
        {
            var run = _run;
            return IsRunning && run != null && run.TryQueue(kind, action);
        }

        private static string NormalizeCorrelationId(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return Guid.NewGuid().ToString("N");
            value = value.Trim();
            if (value.Length > 128) throw new InvalidOperationException("Correlation ID cannot exceed 128 characters.");
            return value;
        }

        private static string EncodeSegment(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("MQTT topic segment cannot be empty.", nameof(value));
            return Uri.EscapeDataString(value.Trim());
        }

        private static string NormalizeRoot(string rootTopic)
        {
            if (string.IsNullOrWhiteSpace(rootTopic)) throw new ArgumentException("RootTopic cannot be empty.", nameof(rootTopic));
            return rootTopic.Trim().Trim('/');
        }

        private string Root { get { return NormalizeRoot(_options.RootTopic); } }

        private static void ValidateOptions(MqttTagGatewayOptions options)
        {
            NormalizeRoot(options.RootTopic);
            if (options.QualityOfService < 0 || options.QualityOfService > 2) throw new ArgumentOutOfRangeException(nameof(options.QualityOfService));
            if (options.MaxCommandItems <= 0) throw new ArgumentOutOfRangeException(nameof(options.MaxCommandItems));
            if (options.MaxCommandPayloadBytes <= 0) throw new ArgumentOutOfRangeException(nameof(options.MaxCommandPayloadBytes));
            if (options.MaxPendingWorkItems <= 0) throw new ArgumentOutOfRangeException(nameof(options.MaxPendingWorkItems));
            if (options.MaxConcurrentCommands <= 0 || options.MaxConcurrentCommands > options.MaxPendingWorkItems)
                throw new ArgumentOutOfRangeException(nameof(options.MaxConcurrentCommands));
            if (options.MaxCachedCommands <= 0) throw new ArgumentOutOfRangeException(nameof(options.MaxCachedCommands));
            if (options.CommandCacheDuration <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(options.CommandCacheDuration));
            if (options.HeartbeatInterval <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(options.HeartbeatInterval));
            if (options.ShutdownTimeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(options.ShutdownTimeout));
        }

        private static MqttTagGatewayOptions CloneOptions(MqttTagGatewayOptions options)
        {
            return new MqttTagGatewayOptions
            {
                RootTopic = options.RootTopic,
                QualityOfService = options.QualityOfService,
                RetainTelemetry = options.RetainTelemetry,
                MaxCommandItems = options.MaxCommandItems,
                MaxCommandPayloadBytes = options.MaxCommandPayloadBytes,
                MaxPendingWorkItems = options.MaxPendingWorkItems,
                MaxConcurrentCommands = options.MaxConcurrentCommands,
                EnableCommandDeduplication = options.EnableCommandDeduplication,
                CommandCacheDuration = options.CommandCacheDuration,
                MaxCachedCommands = options.MaxCachedCommands,
                HeartbeatInterval = options.HeartbeatInterval,
                ShutdownTimeout = options.ShutdownTimeout,
            };
        }

        private static async Task<bool> WaitWithinAsync(Task task, TimeSpan timeout, CancellationToken cancellationToken)
        {
            if (task.IsCompleted)
            {
                await task.ConfigureAwait(false);
                return true;
            }
            var delay = Task.Delay(timeout, cancellationToken);
            var completed = await Task.WhenAny(task, delay).ConfigureAwait(false);
            if (completed == task)
            {
                await task.ConfigureAwait(false);
                return true;
            }
            cancellationToken.ThrowIfCancellationRequested();
            return false;
        }

        private static async Task IgnoreFailureAsync(Task task)
        {
            if (task == null) return;
            try { await task.ConfigureAwait(false); } catch { }
        }

        private void ThrowIfDisposed()
        {
            if (Volatile.Read(ref _disposed) != 0) throw new ObjectDisposedException(nameof(MqttTagGatewayBridge));
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            StopAsync(CancellationToken.None).GetAwaiter().GetResult();
            _lifecycleGate.Dispose();
        }

        private sealed class MqttGatewayCommand
        {
            public string CorrelationId { get; set; }
            public List<MqttGatewayCommandItem> Items { get; set; }
        }

        private sealed class MqttGatewayCommandItem
        {
            public string Device { get; set; }
            public string Tag { get; set; }
            public JToken Value { get; set; }
        }

        private enum WorkKind { Command, Value, State }

        private sealed class WorkRun : IDisposable
        {
            private readonly CancellationTokenSource _stopSource = new();
            private readonly Channel<Func<CancellationToken, Task>>[] _queues = new Channel<Func<CancellationToken, Task>>[3];
            private readonly int[] _pending = new int[3];
            private readonly int _capacity;
            private volatile bool _stopping;

            public ConcurrentDictionary<string, PublishedValue> PublishedValues { get; } =
                new(StringComparer.OrdinalIgnoreCase);
            public IReadOnlyList<Task> Workers { get; }
            public CancellationToken Token => _stopSource.Token;

            public WorkRun(MqttTagGatewayOptions options, IInduLinkLogger logger)
            {
                _capacity = options.MaxPendingWorkItems;
                var workers = new List<Task>();
                for (int i = 0; i < _queues.Length; i++)
                {
                    int concurrency = i == (int)WorkKind.State ? 1 : options.MaxConcurrentCommands;
                    _queues[i] = Channel.CreateBounded<Func<CancellationToken, Task>>(new BoundedChannelOptions(_capacity)
                    {
                        SingleReader = concurrency == 1,
                        AllowSynchronousContinuations = false,
                        FullMode = BoundedChannelFullMode.Wait
                    });
                    for (int j = 0; j < concurrency; j++)
                        workers.Add(ConsumeAsync(i, logger));
                }
                Workers = workers;
            }

            public bool TryQueue(WorkKind kind, Func<CancellationToken, Task> action)
            {
                // 容量包括执行中的任务。回调只尝试入队，不等待慢消费者。
                var index = (int)kind;
                if (_stopping) return false;
                if (Interlocked.Increment(ref _pending[index]) <= _capacity && _queues[index].Writer.TryWrite(action))
                    return true;
                Interlocked.Decrement(ref _pending[index]);
                return false;
            }

            private async Task ConsumeAsync(int index, IInduLinkLogger logger)
            {
                await foreach (var action in _queues[index].Reader.ReadAllAsync().ConfigureAwait(false))
                {
                    try
                    {
                        if (!_stopping) await action(Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (Token.IsCancellationRequested) { }
                    catch (Exception ex) { logger.Error("MQTT Tag gateway background operation failed.", ex); }
                    finally { Interlocked.Decrement(ref _pending[index]); }
                }
            }

            public void StopAccepting()
            {
                _stopping = true;
                foreach (var queue in _queues) queue.Writer.TryComplete();
            }

            public void Cancel() => _stopSource.Cancel();
            public void Dispose() => _stopSource.Dispose();
        }
    }
}
