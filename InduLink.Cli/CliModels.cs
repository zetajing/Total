using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace InduLink.Cli
{
    /// <summary>命令失败时的 JSON 错误结构。</summary>
    public sealed class CliErrorOutput
    {
        public string Error { get; set; }
    }

    public sealed class CliValidationOutput
    {
        public string Config { get; set; }
        public bool Valid { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
    }

    public sealed class CliDeviceSummary
    {
        public string Name { get; set; }
        public string Protocol { get; set; }
        public string DeviceId { get; set; }
        public string PointsFile { get; set; }
        public int TagCount { get; set; }
    }

    public sealed class CliDevicesOutput
    {
        public string Config { get; set; }
        public List<CliDeviceSummary> Devices { get; set; } = new List<CliDeviceSummary>();
    }

    public sealed class CliTagSummary
    {
        public string Name { get; set; }
        public string DataType { get; set; }
        public ushort Length { get; set; }
        public bool Writable { get; set; }
        public string Address { get; set; }
    }

    public sealed class CliTagsOutput
    {
        public string Config { get; set; }
        public string Device { get; set; }
        public List<CliTagSummary> Tags { get; set; } = new List<CliTagSummary>();
    }

    public sealed class CliStatusSnapshot
    {
        public string Name { get; set; }
        public string Protocol { get; set; }
        public string State { get; set; }
        public bool IsConnected { get; set; }
        public bool HasSubscription { get; set; }
        public string LastError { get; set; }
        public DateTimeOffset? LastSuccessUtc { get; set; }
        public int ConsecutiveFailures { get; set; }
        public long ReconnectAttempts { get; set; }
        public DateTimeOffset? LastReceivedUtc { get; set; }
        public int TagCount { get; set; }
    }

    public sealed class CliStatusOutput
    {
        public string Config { get; set; }
        public List<CliStatusSnapshot> Devices { get; set; } = new List<CliStatusSnapshot>();
    }

    public sealed class CliReadValue
    {
        public string Device { get; set; }
        public string Tag { get; set; }
        public string DataType { get; set; }
        public object Value { get; set; }
        public string Quality { get; set; }
        public DateTimeOffset Timestamp { get; set; }
        public string ErrorMessage { get; set; }
        public string Address { get; set; }
    }

    public sealed class CliReadOutput
    {
        public string Device { get; set; }
        public List<CliReadValue> Results { get; set; } = new List<CliReadValue>();
    }

    public sealed class CliWriteOutput
    {
        public string Device { get; set; }
        public string Tag { get; set; }
        public string Status { get; set; }
        public bool Succeeded { get; set; }
        public string ErrorMessage { get; set; }
        public DateTimeOffset Timestamp { get; set; }
    }

    /// <summary>统一 JSON 输出格式，供 skill、脚本和人工排查共同使用。</summary>
    public static class CliJson
    {
        private static readonly JsonSerializerSettings SETTINGS = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            NullValueHandling = NullValueHandling.Ignore,
        };

        public static string Serialize(object value, bool pretty)
        {
            return JsonConvert.SerializeObject(value, pretty ? Formatting.Indented : Formatting.None, SETTINGS);
        }

        /// <summary>把值转换成适合文本输出的形式；字节数组按 Base64 显示，与 JSON 保持一致。</summary>
        public static string FormatValue(object value)
        {
            if (value == null) return "<null>";
            if (value is byte[] bytes) return Convert.ToBase64String(bytes);
            if (value is DateTimeOffset offset) return offset.ToString("O", CultureInfo.InvariantCulture);
            if (value is DateTime time) return time.ToString("O", CultureInfo.InvariantCulture);
            if (value is TimeSpan span) return span.ToString("c", CultureInfo.InvariantCulture);
            if (value is IFormattable formattable) return formattable.ToString(null, CultureInfo.InvariantCulture);
            return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        }
    }
}
