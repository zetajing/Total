using System;

namespace InduLink.Mes
{
    /// <summary>MES HTTP 客户端选项。</summary>
    public sealed class MesHttpClientOptions
    {
        /// <summary>MES API 基地址，如 "http://mes-server:8080/api"。</summary>
        public string BaseUrl { get; set; }

        /// <summary>单次 HTTP 请求超时，单位为毫秒。默认 5000。</summary>
        public int TimeoutMilliseconds { get; set; } = 5000;

        /// <summary>
        /// 请求失败时最大重试次数（仅对 5xx/超时/网络异常重试）。默认 0。
        /// POST 可能产生重复业务，只有服务端支持幂等时才应设置为大于 0。
        /// </summary>
        public int MaxRetries { get; set; } = 0;

        /// <summary>首次重试等待时间，后续按倍数退避，单位为毫秒。默认 500。</summary>
        public int RetryDelayMilliseconds { get; set; } = 500;

        /// <summary>重试用尽后保留 5xx 的状态码和正文。默认沿用抛出 HttpRequestException 的行为。</summary>
        public bool ReturnServerErrorResponse { get; set; }

        /// <summary>允许读取的最大 JSON 响应体字节数。默认 1 MiB。</summary>
        public int MaxResponseContentBytes { get; set; } = 1024 * 1024;
    }
}
