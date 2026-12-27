using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Exceptions;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace InduLink.Runtime
{
    /// <summary>控制工业点位向 HTTP、MQTT 和 WebSocket 等远程入口公开时的安全策略。</summary>
    public sealed class InduLinkTagGatewayOptions
    {
        /// <summary>单批读请求的最大并发设备数，共用通道时可设为 1。</summary>
        public int MaxConcurrentReads { get; set; } = 4;

        /// <summary>单批写请求的最大并发设备数。默认按顺序写，仅独立设备可设为大于 1。</summary>
        public int MaxConcurrentWrites { get; set; } = 1;

        /// <summary>是否允许远程写入。点位自身还必须标记为 Writable。</summary>
        public bool EnableRemoteWrites { get; set; }

        /// <summary>是否允许绕过点位名称直接读取协议地址；默认关闭。</summary>
        public bool AllowRawAddressReads { get; set; }

        /// <summary>是否在对外元数据和结果中公开底层协议地址；默认关闭。</summary>
        public bool ExposeRawAddresses { get; set; }
    }

    /// <summary>为外部通信入口提供仅按配置点位访问的统一设备网关。</summary>
    public interface IInduLinkTagGateway
    {
        InduLinkTagGatewayOptions Options { get; }
        IReadOnlyList<TagGatewayDevice> Devices { get; }
        IReadOnlyList<TagGatewayTag> GetTags(string deviceName);
        Task<IReadOnlyList<TagGatewayValue>> ReadAsync(IReadOnlyCollection<TagGatewayReadItem> items, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<TagGatewayWriteResult>> WriteAsync(IReadOnlyCollection<TagGatewayWriteItem> items, CancellationToken cancellationToken = default);
        Task<TagGatewayValue> ReadAddressAsync(TagGatewayRawReadItem item, CancellationToken cancellationToken = default);
        event EventHandler<TagGatewayValuesChangedEventArgs> ValuesChanged;
        event EventHandler<TagGatewayDeviceStateChangedEventArgs> DeviceStateChanged;
    }

    /// <summary>基于 InduLinkDeviceHost 的默认点位网关实现。</summary>
    public sealed class InduLinkTagGateway : IInduLinkTagGateway, IDisposable
    {
        private readonly InduLinkDeviceHost _host;
        private int _disposed;

        public InduLinkTagGateway(InduLinkDeviceHost host, InduLinkTagGatewayOptions options = null)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            Options = options ?? new InduLinkTagGatewayOptions();
            _host.ValuesReceived += HostOnValuesReceived;
            _host.DeviceStateChanged += HostOnDeviceStateChanged;
        }

        public InduLinkTagGatewayOptions Options { get; }

        public IReadOnlyList<TagGatewayDevice> Devices
        {
            get
            {
                ThrowIfDisposed();
                return _host.Devices.Values
                    .OrderBy(device => device.Device.DeviceName, StringComparer.OrdinalIgnoreCase)
                    .Select(CreateDeviceSnapshot)
                    .ToList()
                    .AsReadOnly();
            }
        }

        public event EventHandler<TagGatewayValuesChangedEventArgs> ValuesChanged;
        public event EventHandler<TagGatewayDeviceStateChangedEventArgs> DeviceStateChanged;

        public IReadOnlyList<TagGatewayTag> GetTags(string deviceName)
        {
            ThrowIfDisposed();
            var device = _host.Get(Require(deviceName, nameof(deviceName)));
            return device.Device.Tags.Tags
                .Where(tag => !string.IsNullOrWhiteSpace(tag.Name))
                .Select(tag => new TagGatewayTag(
                    tag.Name,
                    tag.DataType,
                    tag.Length,
                    tag.Writable,
                    Options.ExposeRawAddresses ? tag.Address : null))
                .ToList()
                .AsReadOnly();
        }

        public async Task<IReadOnlyList<TagGatewayValue>> ReadAsync(
            IReadOnlyCollection<TagGatewayReadItem> items,
            CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            if (items == null) throw new ArgumentNullException(nameof(items));

            var requested = items.ToList();
            var results = new TagGatewayValue[requested.Count];
            var reads = new List<ReadWorkItem>(requested.Count);
            for (int i = 0; i < requested.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var item = requested[i];
                if (item == null)
                {
                    results[i] = TagGatewayValue.Failure(null, null, null,
                        "Read item cannot be null.");
                    continue;
                }

                try
                {
                    var name = Require(item.DeviceName, nameof(item.DeviceName));
                    var device = _host.Get(name).Device;
                    var tag = device.Tags.Get(Require(item.TagName, nameof(item.TagName)));
                    reads.Add(new ReadWorkItem(i, device, tag));
                }
                catch (Exception error)
                {
                    results[i] = TagGatewayValue.Failure(
                        item.DeviceName, item.TagName, null, error.Message);
                }
            }

            var groups = reads.GroupBy(work => work.Device).ToList();
            var limit = Options.MaxConcurrentReads;
            if (limit <= 0) throw new ArgumentOutOfRangeException(nameof(Options.MaxConcurrentReads));
            if (groups.Count <= 1 || limit == 1)
            {
                foreach (var group in groups)
                    await ReadGroupAsync(group.Key, group.ToList(), results, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                var options = new ParallelOptions { MaxDegreeOfParallelism = limit, CancellationToken = cancellationToken };
                await Parallel.ForEachAsync(groups, options, async (group, token) =>
                {
                    await ReadGroupAsync(group.Key, group.ToList(), results, token).ConfigureAwait(false);
                }).ConfigureAwait(false);
            }
            return Array.AsReadOnly(results);
        }

        private async Task ReadGroupAsync(
            InduLinkConfiguredClient device, List<ReadWorkItem> group,
            TagGatewayValue[] results, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var client = device.Client;
            var name = device.DeviceName;
            try
            {
                var requests = group.Select(work => new ReadRequest(client.DeviceId,
                    work.Tag.Address, work.Tag.DataType, work.Tag.Length)).ToList();
                var batch = await client.ReadManyAsync(requests, token).ConfigureAwait(false);
                // 按原请求位置回填，跨设备批次及重复点位不能改变返回顺序。
                for (int i = 0; i < group.Count; i++)
                {
                    var work = group[i];
                    var tag = work.Tag;
                    results[work.Index] = i < batch.Values.Count
                        ? CreateValue(name, tag, batch.Values[i])
                        : TagGatewayValue.Failure(name, tag.Name, tag.DataType,
                            "The device returned fewer values than requested.");
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
            catch (Exception error)
            {
                var detail = Options.ExposeRawAddresses ? error.Message : "Device read failed.";
                foreach (var work in group)
                    results[work.Index] = TagGatewayValue.Failure(
                        name, work.Tag.Name, work.Tag.DataType, detail);
            }
        }

        public async Task<IReadOnlyList<TagGatewayWriteResult>> WriteAsync(
            IReadOnlyCollection<TagGatewayWriteItem> items,
            CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            if (items == null) throw new ArgumentNullException(nameof(items));

            var requested = items.ToList();
            var results = new TagGatewayWriteResult[requested.Count];
            var writes = new List<WriteWorkItem>(requested.Count);
            for (int i = 0; i < requested.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var item = requested[i];
                if (item == null)
                {
                    results[i] = TagGatewayWriteResult.Failure(null, null,
                        "Write item cannot be null.");
                    continue;
                }

                try
                {
                    if (!Options.EnableRemoteWrites)
                        throw new UnauthorizedAccessException("Remote writes are disabled.");
                    var name = Require(item.DeviceName, nameof(item.DeviceName));
                    var device = _host.Get(name).Device;
                    var tag = device.Tags.Get(Require(item.TagName, nameof(item.TagName)));
                    if (!tag.Writable)
                        throw new UnauthorizedAccessException("The requested tag is not writable.");
                    var value = ConvertValue(item.Value, tag.DataType);
                    writes.Add(new WriteWorkItem(i, device, tag, value));
                }
                catch (Exception error)
                {
                    results[i] = TagGatewayWriteResult.Failure(
                        item.DeviceName, item.TagName, error.Message);
                }
            }

            var groups = writes.GroupBy(work => work.Device).ToList();
            var limit = Options.MaxConcurrentWrites;
            if (limit <= 0) throw new ArgumentOutOfRangeException(nameof(Options.MaxConcurrentWrites));
            if (groups.Count <= 1 || limit == 1)
            {
                foreach (var group in groups)
                    await WriteGroupAsync(group, results, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                // 取消后仍需逐项区分未发送与结果未知，不能让调度器直接丢弃剩余分组。
                var options = new ParallelOptions { MaxDegreeOfParallelism = limit };
                await Parallel.ForEachAsync(groups, options, async (group, _) =>
                {
                    await WriteGroupAsync(group, results, cancellationToken).ConfigureAwait(false);
                }).ConfigureAwait(false);
            }
            return Array.AsReadOnly(results);
        }

        private async Task WriteGroupAsync(IEnumerable<WriteWorkItem> group,
            TagGatewayWriteResult[] results, CancellationToken token)
        {
            // 一台设备写入失败后，保留前面已确认的结果，后续项不再下发。
            var is_stopped = false;
            foreach (var work in group)
            {
                var name = work.Device.DeviceName;
                var tag = work.Tag.Name;
                if (is_stopped || token.IsCancellationRequested)
                {
                    results[work.Index] = TagGatewayWriteResult.NotAttempted(name, tag);
                    continue;
                }

                try
                {
                    await work.Device.WriteAsync(tag, work.Value, token).ConfigureAwait(false);
                    results[work.Index] = TagGatewayWriteResult.Success(name, tag);
                }
                catch (InduLinkWriteUncertainException)
                {
                    results[work.Index] = TagGatewayWriteResult.Uncertain(name, tag);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    // 第三方客户端可能无法判断取消前是否已发送。
                    results[work.Index] = TagGatewayWriteResult.Uncertain(name, tag);
                }
                catch (Exception error)
                {
                    var detail = Options.ExposeRawAddresses
                        ? error.Message : "Device write failed.";
                    results[work.Index] = TagGatewayWriteResult.Failure(name, tag, detail);
                }
                is_stopped = !results[work.Index].Succeeded;
            }
        }

        public async Task<TagGatewayValue> ReadAddressAsync(
            TagGatewayRawReadItem item, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            ArgumentNullException.ThrowIfNull(item);
            if (!Options.AllowRawAddressReads)
                throw new UnauthorizedAccessException("Raw address reads are disabled.");

            var device = _host.Get(Require(item.DeviceName, nameof(item.DeviceName))).Device;
            var request = new ReadRequest(device.Client.DeviceId,
                Require(item.Address, nameof(item.Address)), item.DataType, item.Length);
            try
            {
                var read = device.Client.ReadAsync(request, cancellationToken);
                var value = await read.ConfigureAwait(false);
                return CreateValue(device.DeviceName, null, value);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception) when (!Options.ExposeRawAddresses)
            {
                // 允许按地址读取并不同时授权公开驱动报错中的内部地址。
                return TagGatewayValue.Failure(device.DeviceName, null, item.DataType,
                    "Device read failed.");
            }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            _host.ValuesReceived -= HostOnValuesReceived;
            _host.DeviceStateChanged -= HostOnDeviceStateChanged;
        }

        private void HostOnValuesReceived(object sender, InduLinkDeviceValuesEventArgs args)
        {
            var values = new List<TagGatewayValue>();
            var count = Math.Min(args.Tags.Count, args.Values.Count);
            for (var i = 0; i < count; i++)
            {
                if (string.IsNullOrWhiteSpace(args.Tags[i].Name)) continue;
                values.Add(CreateValue(args.DeviceName, args.Tags[i], args.Values[i]));
            }

            if (values.Count > 0)
            {
                ValuesChanged?.Invoke(this, new TagGatewayValuesChangedEventArgs(values.AsReadOnly(), args.Timestamp));
            }
        }

        private void HostOnDeviceStateChanged(object sender, InduLinkDeviceStateChangedEventArgs args)
        {
            var error = args.ErrorMessage ?? args.Health.LastError;
            if (!Options.ExposeRawAddresses && !string.IsNullOrWhiteSpace(error))
                error = "Device communication error.";
            DeviceStateChanged?.Invoke(this, new TagGatewayDeviceStateChangedEventArgs(new TagGatewayDevice(
                args.DeviceName,
                args.Health.Status,
                args.Health.LastSuccessUtc,
                args.Health.ConsecutiveFailures,
                error)));
        }

        private TagGatewayValue CreateValue(string deviceName, InduLinkTag tag, DataValue value)
        {
            return new TagGatewayValue(
                deviceName,
                tag?.Name,
                value.DataType,
                value.Value,
                value.Quality,
                value.Timestamp,
                Options.ExposeRawAddresses || string.IsNullOrWhiteSpace(value.ErrorMessage)
                    ? value.ErrorMessage
                    : "Device read returned an error.",
                Options.ExposeRawAddresses ? value.Address : null);
        }

        private TagGatewayDevice CreateDeviceSnapshot(InduLinkHostedDevice device)
        {
            var health = device.Health;
            var error = device.LastError ?? health.LastError;
            if (!Options.ExposeRawAddresses && !string.IsNullOrWhiteSpace(error))
                error = "Device communication error.";
            return new TagGatewayDevice(
                device.Device.DeviceName,
                health.Status,
                health.LastSuccessUtc,
                health.ConsecutiveFailures,
                error);
        }

        private static object ConvertValue(object value, DataType dataType)
        {
            if (value is JValue jsonValue) value = jsonValue.Value;
            if (value == null) throw new ArgumentNullException(nameof(value), "Write value cannot be null.");

            switch (dataType)
            {
                case DataType.Bool:
                    if (value is string boolText)
                    {
                        if (string.Equals(boolText, "1", StringComparison.Ordinal)) return true;
                        if (string.Equals(boolText, "0", StringComparison.Ordinal)) return false;
                    }
                    return Convert.ToBoolean(value, CultureInfo.InvariantCulture);
                case DataType.SByte: return Convert.ToSByte(value, CultureInfo.InvariantCulture);
                case DataType.Int16: return Convert.ToInt16(value, CultureInfo.InvariantCulture);
                case DataType.UInt16: return Convert.ToUInt16(value, CultureInfo.InvariantCulture);
                case DataType.Int32: return Convert.ToInt32(value, CultureInfo.InvariantCulture);
                case DataType.UInt32: return Convert.ToUInt32(value, CultureInfo.InvariantCulture);
                case DataType.Int64: return Convert.ToInt64(value, CultureInfo.InvariantCulture);
                case DataType.UInt64: return Convert.ToUInt64(value, CultureInfo.InvariantCulture);
                case DataType.Float: return Convert.ToSingle(value, CultureInfo.InvariantCulture);
                case DataType.Double: return Convert.ToDouble(value, CultureInfo.InvariantCulture);
                case DataType.Byte: return Convert.ToByte(value, CultureInfo.InvariantCulture);
                case DataType.Char:
                    var text = Convert.ToString(value, CultureInfo.InvariantCulture);
                    if (string.IsNullOrEmpty(text) || text.Length != 1) throw new FormatException("Char values must contain exactly one character.");
                    return text[0];
                case DataType.String:
                case DataType.WString: return Convert.ToString(value, CultureInfo.InvariantCulture);
                case DataType.Time:
                case DataType.TimeOfDay:
                case DataType.LTime:
                    if (value is TimeSpan) return value;
                    if (value is string timeText) return TimeSpan.Parse(timeText, CultureInfo.InvariantCulture);
                    return TimeSpan.FromMilliseconds(Convert.ToDouble(value, CultureInfo.InvariantCulture));
                case DataType.Date:
                case DataType.DateTime:
                    if (value is DateTimeOffset || value is DateTime) return value;
                    return DateTimeOffset.Parse(Convert.ToString(value, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
                case DataType.ByteArray:
                    if (value is byte[] bytes) return bytes;
                    if (value is JArray jsonArray) return jsonArray.ToObject<byte[]>();
                    if (value is string base64) return Convert.FromBase64String(base64);
                    if (value is IEnumerable<byte> byteSequence) return byteSequence.ToArray();
                    throw new FormatException("ByteArray values must be a byte array or Base64 string.");
                default: throw new ArgumentOutOfRangeException(nameof(dataType), dataType, "Unsupported data type.");
            }
        }

        private static string Require(string value, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Value cannot be null or empty.", parameterName);
            return value.Trim();
        }

        private void ThrowIfDisposed()
        {
            if (Volatile.Read(ref _disposed) != 0) throw new ObjectDisposedException(nameof(InduLinkTagGateway));
        }

        private class ReadWorkItem
        {
            public ReadWorkItem(int index, InduLinkConfiguredClient device, InduLinkTag tag)
            {
                Index = index;
                Device = device;
                Tag = tag;
            }

            public int Index { get; }
            public InduLinkConfiguredClient Device { get; }
            public InduLinkTag Tag { get; }
        }

        private sealed class WriteWorkItem : ReadWorkItem
        {
            public WriteWorkItem(int index, InduLinkConfiguredClient device,
                InduLinkTag tag, object value)
                : base(index, device, tag)
            {
                Value = value;
            }

            public object Value { get; }
        }
    }

    public sealed class TagGatewayDevice
    {
        public TagGatewayDevice(string name, ConnectionStatus status, DateTimeOffset? lastSuccessUtc, int consecutiveFailures, string lastError)
        {
            Name = name;
            Status = status;
            LastSuccessUtc = lastSuccessUtc;
            ConsecutiveFailures = consecutiveFailures;
            LastError = lastError;
        }

        public string Name { get; }
        public ConnectionStatus Status { get; }
        public DateTimeOffset? LastSuccessUtc { get; }
        public int ConsecutiveFailures { get; }
        public string LastError { get; }
    }

    public sealed class TagGatewayTag
    {
        public TagGatewayTag(string name, DataType dataType, ushort length, bool writable, string address)
        {
            Name = name;
            DataType = dataType;
            Length = length;
            Writable = writable;
            Address = address;
        }

        public string Name { get; }
        public DataType DataType { get; }
        public ushort Length { get; }
        public bool Writable { get; }
        public string Address { get; }
    }

    public sealed class TagGatewayReadItem
    {
        public TagGatewayReadItem(string deviceName, string tagName)
        {
            DeviceName = deviceName;
            TagName = tagName;
        }

        public string DeviceName { get; }
        public string TagName { get; }
    }

    public sealed class TagGatewayWriteItem
    {
        public TagGatewayWriteItem(string deviceName, string tagName, object value)
        {
            DeviceName = deviceName;
            TagName = tagName;
            Value = value;
        }

        public string DeviceName { get; }
        public string TagName { get; }
        public object Value { get; }
    }

    public sealed class TagGatewayRawReadItem
    {
        public TagGatewayRawReadItem(string deviceName, string address, DataType dataType, ushort length = 1)
        {
            if (length == 0) throw new ArgumentOutOfRangeException(nameof(length));
            DeviceName = deviceName;
            Address = address;
            DataType = dataType;
            Length = length;
        }

        public string DeviceName { get; }
        public string Address { get; }
        public DataType DataType { get; }
        public ushort Length { get; }
    }

    public sealed class TagGatewayValue
    {
        public TagGatewayValue(
            string deviceName,
            string tagName,
            DataType? dataType,
            object value,
            QualityStatus quality,
            DateTimeOffset timestamp,
            string errorMessage,
            string address)
        {
            DeviceName = deviceName;
            TagName = tagName;
            DataType = dataType;
            Value = value;
            Quality = quality;
            Timestamp = timestamp;
            ErrorMessage = errorMessage;
            Address = address;
        }

        public string DeviceName { get; }
        public string TagName { get; }
        public DataType? DataType { get; }
        public object Value { get; }
        public QualityStatus Quality { get; }
        public DateTimeOffset Timestamp { get; }
        public string ErrorMessage { get; }
        public string Address { get; }

        public static TagGatewayValue Failure(string deviceName, string tagName, DataType? dataType, string errorMessage)
        {
            return new TagGatewayValue(deviceName, tagName, dataType, null, QualityStatus.Bad, DateTimeOffset.UtcNow, errorMessage, null);
        }
    }

    [JsonConverter(typeof(StringEnumConverter))]
    public enum TagGatewayWriteStatus
    {
        Succeeded,
        Failed,
        Uncertain,
        NotAttempted,
    }

    public sealed class TagGatewayWriteResult
    {
        private TagGatewayWriteResult(string deviceName, string tagName, TagGatewayWriteStatus status, DateTimeOffset timestamp, string errorMessage)
        {
            DeviceName = deviceName;
            TagName = tagName;
            Status = status;
            Timestamp = timestamp;
            ErrorMessage = errorMessage;
        }

        public string DeviceName { get; }
        public string TagName { get; }
        public TagGatewayWriteStatus Status { get; }
        public bool Succeeded => Status == TagGatewayWriteStatus.Succeeded;
        public DateTimeOffset Timestamp { get; }
        public string ErrorMessage { get; }

        public static TagGatewayWriteResult Success(string deviceName, string tagName)
        {
            return new TagGatewayWriteResult(deviceName, tagName, TagGatewayWriteStatus.Succeeded, DateTimeOffset.UtcNow, null);
        }

        public static TagGatewayWriteResult Failure(string deviceName, string tagName, string errorMessage)
        {
            return new TagGatewayWriteResult(deviceName, tagName, TagGatewayWriteStatus.Failed, DateTimeOffset.UtcNow, errorMessage);
        }

        public static TagGatewayWriteResult Uncertain(string deviceName, string tagName)
        {
            return new TagGatewayWriteResult(deviceName, tagName, TagGatewayWriteStatus.Uncertain, DateTimeOffset.UtcNow,
                "Device write outcome is uncertain; do not replay automatically.");
        }

        public static TagGatewayWriteResult NotAttempted(string deviceName, string tagName)
        {
            return new TagGatewayWriteResult(deviceName, tagName, TagGatewayWriteStatus.NotAttempted, DateTimeOffset.UtcNow,
                "Write was not attempted because an earlier item for this device failed.");
        }
    }

    public sealed class TagGatewayValuesChangedEventArgs : EventArgs
    {
        public TagGatewayValuesChangedEventArgs(IReadOnlyList<TagGatewayValue> values, DateTimeOffset timestamp)
        {
            Values = values ?? throw new ArgumentNullException(nameof(values));
            Timestamp = timestamp;
        }

        public IReadOnlyList<TagGatewayValue> Values { get; }
        public DateTimeOffset Timestamp { get; }
    }

    public sealed class TagGatewayDeviceStateChangedEventArgs : EventArgs
    {
        public TagGatewayDeviceStateChangedEventArgs(TagGatewayDevice device)
        {
            Device = device ?? throw new ArgumentNullException(nameof(device));
        }

        public TagGatewayDevice Device { get; }
    }
}
