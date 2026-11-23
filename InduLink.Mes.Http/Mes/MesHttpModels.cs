using System;
using System.Globalization;
using System.Text.Json;

namespace InduLink.Mes
{
    /// <summary>开放 MES JSON 请求的 HTTP 响应。</summary>
    public sealed class MesJsonResponse
    {
        /// <summary>本次请求使用的相对端点。</summary>
        public string Endpoint { get; internal set; }
        /// <summary>HTTP 数字状态码。</summary>
        public int StatusCode { get; internal set; }
        /// <summary>服务端返回的 HTTP 原因短语。</summary>
        public string ReasonPhrase { get; internal set; }
        /// <summary>服务端返回的 Content-Type 响应头。</summary>
        public string ContentType { get; internal set; }
        /// <summary>服务端返回的原始响应正文。</summary>
        public string Body { get; internal set; }
        /// <summary>状态码是否位于 200 到 299。</summary>
        public bool IsSuccessStatusCode => StatusCode >= 200 && StatusCode <= 299;

        /// <summary>按字段名读取业务码以及 message 或 msg。空回包或重复业务码返回空业务码。</summary>
        public (string Code, string Message) ReadBusinessResult(string codeField)
        {
            if (string.IsNullOrWhiteSpace(Body) || string.IsNullOrEmpty(codeField)) return (null, null);
            try
            {
                using var document = JsonDocument.Parse(Body.TrimStart('\uFEFF'));
                if (document.RootElement.ValueKind != JsonValueKind.Object) return (null, null);

                string code = null;
                string message = null;
                string shortMessage = null;
                bool foundCode = false;
                foreach (var property in document.RootElement.EnumerateObject())
                {
                    if (property.Name.Equals(codeField, StringComparison.OrdinalIgnoreCase))
                    {
                        if (foundCode) return (null, null);
                        foundCode = true;
                        if (property.Value.ValueKind == JsonValueKind.String)
                            code = property.Value.GetString()?.Trim();
                        else if (property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetInt64(out long value))
                            code = value.ToString(CultureInfo.InvariantCulture);
                    }
                    else if (property.Value.ValueKind == JsonValueKind.String)
                    {
                        if (property.Name.Equals("message", StringComparison.OrdinalIgnoreCase))
                            message = property.Value.GetString();
                        else if (property.Name.Equals("msg", StringComparison.OrdinalIgnoreCase))
                            shortMessage = property.Value.GetString();
                    }
                }
                return (string.IsNullOrEmpty(code) ? null : code, string.IsNullOrWhiteSpace(message) ? shortMessage : message);
            }
            catch (JsonException)
            {
                return (null, null);
            }
        }
    }
}
