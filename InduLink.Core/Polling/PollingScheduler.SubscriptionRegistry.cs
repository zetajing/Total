using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Diagnostics;

namespace InduLink.Runtime.Polling
{
    /// <summary>
    /// 按设备合并轮询的调度器。同一客户端仅运行一个后台循环，多个订阅到期时会合并重复点位，
    /// 减少重复请求，并使用固定节拍推进下一次轮询时间，避免“读取耗时 + Interval”造成累计漂移。
    /// </summary>
    /// <summary>订阅状态、调度时间和变更比较。</summary>
    public sealed partial class PollingScheduler : IPollingScheduler
    {
        private sealed class SubscriptionRegistration
        {
            private readonly object _sync = new object();
            private string _lastFingerprint;
            // 调度字段只由所属设备的轮询循环读写。
            public long NextDueTicks { get; private set; } = -1;

            public SubscriptionRegistration(SubscriptionRequest request, EventHandler<SubscriptionEvent> handler)
            {
                Request = request;
                Handler = handler;
            }

            public SubscriptionRequest Request { get; private set; }
            public EventHandler<SubscriptionEvent> Handler { get; private set; }

            public void AdvanceSchedule(long now)
            {
                var period = Math.Max(1, Request.Interval.Ticks);
                // 首次采样确定相位；如有延迟，直接跳到下一个节拍。
                var remaining = NextDueTicks < 0 ? period : period - (now - NextDueTicks) % period;
                NextDueTicks = remaining > long.MaxValue - now ? long.MaxValue : now + remaining;
            }

            public bool ShouldReport(IReadOnlyList<DataValue> values)
            {
                if (!Request.ReportOnChangeOnly)
                    return true;

                var fingerprint = BuildFingerprint(values);
                lock (_sync)
                {
                    if (string.Equals(_lastFingerprint, fingerprint, StringComparison.Ordinal))
                        return false;
                    _lastFingerprint = fingerprint;
                    return true;
                }
            }
        }
    }
}
