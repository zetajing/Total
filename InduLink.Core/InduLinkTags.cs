using System;
using System.Collections.Generic;
using InduLink.Abstractions;
using InduLink.Exceptions;

namespace InduLink.Runtime
{
    /// <summary>描述一个包含地址、数据类型和长度的工业点位。</summary>
    public class InduLinkTag
    {
        /// <summary>创建一个非泛型点位定义。</summary>
        public InduLinkTag(string address, DataType dataType, ushort length = 1, string name = null, bool writable = false)
        {
            if (string.IsNullOrWhiteSpace(address)) throw new ArgumentException("Address cannot be null or empty.", nameof(address));
            if (length == 0) throw new ArgumentOutOfRangeException(nameof(length), "Length must be greater than zero.");

            Address = address.Trim();
            DataType = dataType;
            Length = length;
            Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
            Writable = writable;
        }

        /// <summary>获取协议地址。</summary>
        public string Address { get; private set; }
        /// <summary>获取点位数据类型。</summary>
        public DataType DataType { get; private set; }
        /// <summary>获取读取长度；字符串和字节数组使用该值指定长度。</summary>
        public ushort Length { get; private set; }
        /// <summary>获取可选的业务名称。</summary>
        public string Name { get; private set; }
        /// <summary>获取该点位是否允许通过远程网关写入；默认不允许。</summary>
        public bool Writable { get; private set; }

        internal ReadRequest ToReadRequest(string deviceId)
        {
            return new ReadRequest(deviceId, Address, DataType, Length);
        }

        internal WriteRequest ToWriteRequest(string deviceId, object value)
        {
            return new WriteRequest(deviceId, Address, DataType, value, Length);
        }
    }

    /// <summary>描述带有 CLR 返回类型的工业点位。</summary>
    public sealed class InduLinkTag<T> : InduLinkTag
    {
        /// <summary>创建一个强类型点位定义。</summary>
        public InduLinkTag(string address, DataType dataType, ushort length = 1, string name = null, bool writable = false)
            : base(address, dataType, length, name, writable)
        {
        }

        /// <summary>将点位和值组合成可用于批量写入的请求。</summary>
        public InduLinkWrite WithValue(T value)
        {
            return new InduLinkWrite(this, value);
        }
    }

    /// <summary>表示一个点位及其待写入值。</summary>
    public sealed class InduLinkWrite
    {
        /// <summary>创建单个写入项。</summary>
        public InduLinkWrite(InduLinkTag tag, object value)
        {
            Tag = tag ?? throw new ArgumentNullException(nameof(tag));
            Value = value ?? throw new ArgumentNullException(nameof(value));
        }

        /// <summary>获取目标点位。</summary>
        public InduLinkTag Tag { get; private set; }
        /// <summary>获取待写入值。</summary>
        public object Value { get; private set; }

        internal WriteRequest ToWriteRequest(string deviceId)
        {
            return Tag.ToWriteRequest(deviceId, Value);
        }
    }

    /// <summary>表示简化 API 的强类型成功或失败结果。</summary>
    public sealed class InduLinkResult<T>
    {
        private InduLinkResult(bool isSuccess, T value, DataValue dataValue, string errorMessage, Exception exception)
        {
            IsSuccess = isSuccess;
            Value = value;
            DataValue = dataValue;
            ErrorMessage = errorMessage;
            Exception = exception;
        }

        /// <summary>获取操作是否成功。</summary>
        public bool IsSuccess { get; private set; }
        /// <summary>获取成功时转换后的值。</summary>
        public T Value { get; private set; }
        /// <summary>获取 SDK 返回的原始数据值及质量信息。</summary>
        public DataValue DataValue { get; private set; }
        /// <summary>获取失败原因。</summary>
        public string ErrorMessage { get; private set; }
        /// <summary>获取导致失败的原始异常。</summary>
        public Exception Exception { get; private set; }

        /// <summary>创建成功结果。</summary>
        public static InduLinkResult<T> Success(T value, DataValue dataValue)
        {
            return new InduLinkResult<T>(true, value, dataValue, null, null);
        }

        /// <summary>创建失败结果。</summary>
        public static InduLinkResult<T> Failure(string errorMessage, DataValue dataValue = null, Exception exception = null)
        {
            return new InduLinkResult<T>(false, default(T), dataValue, errorMessage, exception);
        }
    }

    /// <summary>保存一次批量读取的点位定义和对应结果。</summary>
    public sealed partial class InduLinkTagReadResult
    {
        private readonly Dictionary<InduLinkTag, int> _tagIndexes;
        private readonly Dictionary<string, int> _addressIndexes;
        private readonly Dictionary<string, int> _nameIndexes;

        /// <summary>创建批量读取结果；点位与值必须按索引一一对应。</summary>
        public InduLinkTagReadResult(IReadOnlyList<InduLinkTag> tags, IReadOnlyList<DataValue> values, StringComparer addressComparer = null)
        {
            Tags = tags ?? throw new ArgumentNullException(nameof(tags));
            Values = values ?? throw new ArgumentNullException(nameof(values));

            if (tags.Count != values.Count)
            {
                throw new ArgumentException("Tag count must match value count.", nameof(values));
            }

            _tagIndexes = new Dictionary<InduLinkTag, int>();
            _addressIndexes = new Dictionary<string, int>(addressComparer ?? StringComparer.Ordinal);
            _nameIndexes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (var i = 0; i < tags.Count; i++)
            {
                _tagIndexes[tags[i]] = i;
                if (!_addressIndexes.ContainsKey(tags[i].Address))
                {
                    _addressIndexes.Add(tags[i].Address, i);
                }
                // 直接构造的结果可能有重名点位；标记歧义，不影响原有按地址取值。
                if (!string.IsNullOrWhiteSpace(tags[i].Name))
                    _nameIndexes[tags[i].Name] = _nameIndexes.ContainsKey(tags[i].Name) ? -1 : i;
            }
        }

        /// <summary>获取本次读取的点位。</summary>
        public IReadOnlyList<InduLinkTag> Tags { get; private set; }
        /// <summary>获取与 Tags 索引对应的数据值。</summary>
        public IReadOnlyList<DataValue> Values { get; private set; }

        /// <summary>按强类型点位取得并转换值。</summary>
        public T Get<T>(InduLinkTag<T> tag)
        {
            if (tag == null) throw new ArgumentNullException(nameof(tag));

            int index;
            if (!_tagIndexes.TryGetValue(tag, out index))
            {
                if (!_addressIndexes.TryGetValue(tag.Address, out index))
                {
                    throw new KeyNotFoundException(string.Format("Tag address {0} was not found in the read result.", tag.Address));
                }
            }

            return ConvertValue<T>(Values[index], tag.Address, tag.DataType);
        }

        /// <summary>按地址取得并转换值。</summary>
        public T Get<T>(string address)
        {
            if (string.IsNullOrWhiteSpace(address)) throw new ArgumentException("Address cannot be null or empty.", nameof(address));

            int index;
            if (!_addressIndexes.TryGetValue(address, out index))
            {
                throw new KeyNotFoundException(string.Format("Address {0} was not found in the read result.", address));
            }

            return ConvertValue<T>(Values[index], address, Values[index].DataType);
        }

        /// <summary>按业务名称取得值，名称不区分大小写；缺失、重名、坏质量或转换失败时抛出异常。</summary>
        public T GetByName<T>(string tagName)
        {
            if (string.IsNullOrWhiteSpace(tagName)) throw new ArgumentException("Tag name cannot be null or empty.", nameof(tagName));
            if (!_nameIndexes.TryGetValue(tagName, out var index))
                throw new KeyNotFoundException(string.Format("Tag '{0}' was not found in the read result.", tagName));
            if (index < 0)
                throw new InvalidOperationException(string.Format("Tag name '{0}' is ambiguous in the read result.", tagName));
            return ConvertValue<T>(Values[index], Tags[index].Address, Tags[index].DataType);
        }

        /// <summary>
        /// 尝试按业务名称取得值；名称缺失、重名、坏质量或无法转换时返回 false。
        /// 原始质量、时间戳和错误信息仍可从 Values 查看。
        /// </summary>
        public bool TryGetByName<T>(string tagName, out T value)
        {
            value = default(T);
            if (string.IsNullOrWhiteSpace(tagName) || !_nameIndexes.TryGetValue(tagName, out var index) || index < 0)
                return false;
            try
            {
                value = ConvertValue<T>(Values[index], Tags[index].Address, Tags[index].DataType);
                return true;
            }
            catch (InduLinkCommunicationException) { return false; }
        }

        private static T ConvertValue<T>(DataValue dataValue, string address, DataType dataType)
        {
            if (dataValue == null)
            {
                throw new InduLinkProtocolException(string.Format("Read result is null for address {0}.", address));
            }

            if (dataValue.Quality != QualityStatus.Good)
            {
                throw new InduLinkProtocolException(
                    string.IsNullOrWhiteSpace(dataValue.ErrorMessage)
                        ? string.Format("Read failed for address {0}.", address)
                        : dataValue.ErrorMessage);
            }

            if (dataValue.Value == null)
            {
                throw new InduLinkDataConversionException(string.Format("Read value is null for address {0}.", address));
            }

            if (dataValue.Value is T typed)
            {
                return typed;
            }

            try
            {
                if (typeof(T) == typeof(DateTime) && dataValue.Value is DateTimeOffset dateTimeOffset)
                {
                    return (T)(object)dateTimeOffset.DateTime;
                }

                if (typeof(T) == typeof(DateTimeOffset) && dataValue.Value is DateTime dateTime)
                {
                    return (T)(object)new DateTimeOffset(dateTime);
                }

                return (T)Convert.ChangeType(dataValue.Value, typeof(T));
            }
            catch (Exception ex)
            {
                throw new InduLinkDataConversionException(
                    string.Format("Cannot convert address {0} value from {1} to {2} for data type {3}.",
                        address,
                        dataValue.Value.GetType().Name,
                        typeof(T).Name,
                        dataType),
                    ex);
            }
        }
    }

    /// <summary>提供常用数据类型的强类型点位快捷构造方法。</summary>
    public static class Tag
    {
        /// <summary>创建布尔点位。</summary>
        public static InduLinkTag<bool> Bool(string address, string name = null)
        {
            return new InduLinkTag<bool>(address, DataType.Bool, 1, name);
        }

        /// <summary>创建 8 位有符号整数点位。</summary>
        public static InduLinkTag<sbyte> SByte(string address, string name = null)
        {
            return new InduLinkTag<sbyte>(address, DataType.SByte, 1, name);
        }

        /// <summary>创建 16 位有符号整数点位。</summary>
        public static InduLinkTag<short> Int16(string address, string name = null)
        {
            return new InduLinkTag<short>(address, DataType.Int16, 1, name);
        }

        /// <summary>创建 16 位无符号整数点位。</summary>
        public static InduLinkTag<ushort> UInt16(string address, string name = null)
        {
            return new InduLinkTag<ushort>(address, DataType.UInt16, 1, name);
        }

        /// <summary>创建 32 位有符号整数点位。</summary>
        public static InduLinkTag<int> Int32(string address, string name = null)
        {
            return new InduLinkTag<int>(address, DataType.Int32, 1, name);
        }

        /// <summary>创建 32 位无符号整数点位。</summary>
        public static InduLinkTag<uint> UInt32(string address, string name = null)
        {
            return new InduLinkTag<uint>(address, DataType.UInt32, 1, name);
        }

        /// <summary>创建 64 位有符号整数点位。</summary>
        public static InduLinkTag<long> Int64(string address, string name = null)
        {
            return new InduLinkTag<long>(address, DataType.Int64, 1, name);
        }

        /// <summary>创建 64 位无符号整数点位。</summary>
        public static InduLinkTag<ulong> UInt64(string address, string name = null)
        {
            return new InduLinkTag<ulong>(address, DataType.UInt64, 1, name);
        }

        /// <summary>创建单精度浮点点位。</summary>
        public static InduLinkTag<float> Float(string address, string name = null)
        {
            return new InduLinkTag<float>(address, DataType.Float, 1, name);
        }

        /// <summary>创建双精度浮点点位。</summary>
        public static InduLinkTag<double> Double(string address, string name = null)
        {
            return new InduLinkTag<double>(address, DataType.Double, 1, name);
        }

        /// <summary>创建字节点位。</summary>
        public static InduLinkTag<byte> Byte(string address, string name = null)
        {
            return new InduLinkTag<byte>(address, DataType.Byte, 1, name);
        }

        /// <summary>创建字符点位。</summary>
        public static InduLinkTag<char> Char(string address, string name = null)
        {
            return new InduLinkTag<char>(address, DataType.Char, 1, name);
        }

        /// <summary>创建指定长度的字符串点位。</summary>
        public static InduLinkTag<string> String(string address, ushort length, string name = null)
        {
            return new InduLinkTag<string>(address, DataType.String, length, name);
        }

        /// <summary>创建指定长度的 TwinCAT WSTRING 点位。</summary>
        public static InduLinkTag<string> WString(string address, ushort length, string name = null)
        {
            return new InduLinkTag<string>(address, DataType.WString, length, name);
        }

        /// <summary>创建 TwinCAT TIME 点位。</summary>
        public static InduLinkTag<TimeSpan> Time(string address, string name = null)
        {
            return new InduLinkTag<TimeSpan>(address, DataType.Time, 1, name);
        }

        /// <summary>创建 TwinCAT DATE 点位。</summary>
        public static InduLinkTag<DateTimeOffset> Date(string address, string name = null)
        {
            return new InduLinkTag<DateTimeOffset>(address, DataType.Date, 1, name);
        }

        /// <summary>创建 TwinCAT DT/DATE_AND_TIME 点位。</summary>
        public static InduLinkTag<DateTimeOffset> DateTime(string address, string name = null)
        {
            return new InduLinkTag<DateTimeOffset>(address, DataType.DateTime, 1, name);
        }

        /// <summary>创建 TwinCAT TOD/TIME_OF_DAY 点位。</summary>
        public static InduLinkTag<TimeSpan> TimeOfDay(string address, string name = null)
        {
            return new InduLinkTag<TimeSpan>(address, DataType.TimeOfDay, 1, name);
        }

        /// <summary>创建 TwinCAT LTIME 点位。</summary>
        public static InduLinkTag<TimeSpan> LTime(string address, string name = null)
        {
            return new InduLinkTag<TimeSpan>(address, DataType.LTime, 1, name);
        }

        /// <summary>创建指定最大长度的西门子 S7 原生 STRING[n] 点位。</summary>
        public static InduLinkTag<string> S7String(string address, ushort reservedLength, string name = null)
        {
            return new InduLinkTag<string>(address, DataType.S7String, reservedLength, name);
        }

        /// <summary>创建指定长度的字节数组点位。</summary>
        public static InduLinkTag<byte[]> Bytes(string address, ushort length, string name = null)
        {
            return new InduLinkTag<byte[]>(address, DataType.ByteArray, length, name);
        }
    }
}
