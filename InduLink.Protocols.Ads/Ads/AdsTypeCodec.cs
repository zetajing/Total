using System;
using System.Globalization;
using System.Text;
using InduLink.Abstractions;
using InduLink.Exceptions;
using TwinCAT.PlcOpen;

namespace InduLink.Protocols.Ads
{
    internal static class AdsTypeCodec
    {
        public static bool SupportsGenericRead(Type type)
        {
            return type == typeof(bool)
                || type == typeof(byte)
                || type == typeof(sbyte)
                || type == typeof(char)
                || type == typeof(short)
                || type == typeof(ushort)
                || type == typeof(int)
                || type == typeof(uint)
                || type == typeof(long)
                || type == typeof(ulong)
                || type == typeof(float)
                || type == typeof(double)
                || type == typeof(string)
                || type == typeof(TimeSpan);
        }

        public static Type GetClrType(DataType dataType)
        {
            switch (dataType)
            {
                case DataType.Bool: return typeof(bool);
                case DataType.Byte: return typeof(byte);
                case DataType.SByte: return typeof(sbyte);
                case DataType.Char: return typeof(char);
                case DataType.Int16: return typeof(short);
                case DataType.UInt16: return typeof(ushort);
                case DataType.Int32: return typeof(int);
                case DataType.UInt32: return typeof(uint);
                case DataType.Int64: return typeof(long);
                case DataType.UInt64: return typeof(ulong);
                case DataType.Float: return typeof(float);
                case DataType.Double: return typeof(double);
                case DataType.String:
                case DataType.WString: return typeof(string);
                case DataType.Time: return typeof(TimeSpan);
                case DataType.Date: return typeof(DATE);
                case DataType.DateTime: return typeof(DT);
                case DataType.TimeOfDay: return typeof(TOD);
                case DataType.LTime: return typeof(LTIME);
                case DataType.ByteArray: return typeof(byte[]);
                default:
                    throw new InduLinkProtocolException("TwinCAT ADS does not map DataType " + dataType + "; use ReadAnyAsync/WriteAnyAsync for custom types.");
            }
        }

        public static int[] GetArguments(DataType dataType, ushort length)
        {
            switch (dataType)
            {
                case DataType.String:
                case DataType.WString:
                case DataType.ByteArray:
                    if (length == 0) throw new InduLinkDataConversionException("ADS string and byte-array lengths must be greater than zero.");
                    return new[] { (int)length };
                case DataType.S7String:
                    throw new InduLinkProtocolException("S7String is not an ADS data type; use DataType.String with the PLC STRING length.");
                default:
                    return null;
            }
        }

        public static Encoding GetEncoding(DataType dataType)
        {
            return dataType == DataType.WString ? Encoding.Unicode : null;
        }

        public static int EstimateSize(DataType dataType, ushort length)
        {
            switch (dataType)
            {
                case DataType.Bool:
                case DataType.Byte:
                case DataType.SByte:
                case DataType.Char: return 1;
                case DataType.Int16:
                case DataType.UInt16: return 2;
                case DataType.Int32:
                case DataType.UInt32:
                case DataType.Float:
                case DataType.Time: return 4;
                case DataType.Date:
                case DataType.DateTime:
                case DataType.TimeOfDay: return 4;
                case DataType.LTime: return 8;
                case DataType.Int64:
                case DataType.UInt64:
                case DataType.Double: return 8;
                case DataType.String:
                case DataType.WString:
                case DataType.ByteArray: return Math.Max(1, (int)length) * (dataType == DataType.WString ? 2 : 1);
                default: return 256;
            }
        }

        public static object ConvertForWrite(DataType dataType, object value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            try
            {
                switch (dataType)
                {
                    case DataType.Bool: return Convert.ToBoolean(value, CultureInfo.InvariantCulture);
                    case DataType.Byte: return Convert.ToByte(value, CultureInfo.InvariantCulture);
                    case DataType.SByte: return Convert.ToSByte(value, CultureInfo.InvariantCulture);
                    case DataType.Char:
                        if (value is char) return value;
                        var text = Convert.ToString(value, CultureInfo.InvariantCulture);
                        if (text.Length != 1) throw new InvalidCastException("ADS CHAR writes require a single character.");
                        return text[0];
                    case DataType.Int16: return Convert.ToInt16(value, CultureInfo.InvariantCulture);
                    case DataType.UInt16: return Convert.ToUInt16(value, CultureInfo.InvariantCulture);
                    case DataType.Int32: return Convert.ToInt32(value, CultureInfo.InvariantCulture);
                    case DataType.UInt32: return Convert.ToUInt32(value, CultureInfo.InvariantCulture);
                    case DataType.Int64: return Convert.ToInt64(value, CultureInfo.InvariantCulture);
                    case DataType.UInt64: return Convert.ToUInt64(value, CultureInfo.InvariantCulture);
                    case DataType.Float: return Convert.ToSingle(value, CultureInfo.InvariantCulture);
                    case DataType.Double: return Convert.ToDouble(value, CultureInfo.InvariantCulture);
                    case DataType.String:
                    case DataType.WString: return Convert.ToString(value, CultureInfo.InvariantCulture);
                    case DataType.Time:
                        return ToTimeSpan(value);
                    case DataType.LTime:
                        if (value is LTIME) return value;
                        return new LTIME(ToTimeSpan(value));
                    case DataType.TimeOfDay:
                        if (value is TOD) return value;
                        return new TOD(ToTimeSpan(value));
                    case DataType.Date:
                        if (value is DATE) return value;
                        if (value is DateTimeOffset dateValue) return new DATE(dateValue);
                        if (value is DateTime dateValueAsDateTime) return new DATE(dateValueAsDateTime);
                        if (value is string dateText)
                        {
                            if (DateTimeOffset.TryParse(dateText, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsedDate))
                                return new DATE(parsedDate);
                            throw new FormatException("Invalid ADS DATE value: " + dateText);
                        }
                        throw new InvalidCastException("ADS DATE writes require DateTime, DateTimeOffset or DATE.");
                    case DataType.DateTime:
                        if (value is DT) return value;
                        if (value is DateTimeOffset dateTimeValue) return new DT(dateTimeValue);
                        if (value is DateTime dateTimeValueAsDateTime) return new DT(dateTimeValueAsDateTime);
                        if (value is string dateTimeText)
                        {
                            if (DateTimeOffset.TryParse(dateTimeText, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsedDateTime))
                                return new DT(parsedDateTime);
                            throw new FormatException("Invalid ADS DT value: " + dateTimeText);
                        }
                        throw new InvalidCastException("ADS DT writes require DateTime, DateTimeOffset or DT.");
                    case DataType.ByteArray:
                        var bytes = value as byte[];
                        if (bytes == null) throw new InvalidCastException("ADS ByteArray writes require a byte[] value.");
                        return bytes;
                    default:
                        GetClrType(dataType);
                        throw new InvalidOperationException("Unreachable ADS data type branch.");
                }
            }
            catch (InduLinkCommunicationException) { throw; }
            catch (Exception ex)
            {
                throw new InduLinkDataConversionException("Cannot convert value to ADS " + dataType + ".", ex);
            }
        }

        public static object ConvertForRead(DataType dataType, object value)
        {
            if (value == null) return null;

            switch (dataType)
            {
                case DataType.Date:
                    var date = value as DATE;
                    return date == null ? value : new DateTimeOffset(date.Date);
                case DataType.DateTime:
                    var dateTime = value as DT;
                    return dateTime == null ? value : new DateTimeOffset(dateTime.DateTime);
                case DataType.Time:
                    var time = value as TIME;
                    return time == null ? value : time.Time;
                case DataType.TimeOfDay:
                    var timeOfDay = value as TOD;
                    return timeOfDay == null ? value : timeOfDay.Time;
                case DataType.LTime:
                    var longTime = value as LTIME;
                    return longTime == null ? value : longTime.Time;
                default:
                    return value;
            }
        }

        private static TimeSpan ToTimeSpan(object value)
        {
            if (value is TimeSpan timeSpan) return timeSpan;
            if (value is TIME plcTime) return plcTime.Time;
            if (value is LTIME plcLongTime) return plcLongTime.Time;
            if (value is TOD plcTimeOfDay) return plcTimeOfDay.Time;
            if (value is string timeText) return TimeSpan.Parse(timeText, CultureInfo.InvariantCulture);
            return TimeSpan.FromMilliseconds(Convert.ToDouble(value, CultureInfo.InvariantCulture));
        }
    }
}
