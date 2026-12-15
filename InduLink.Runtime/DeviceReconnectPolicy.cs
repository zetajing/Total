using System;

namespace InduLink.Runtime;

// 每台设备独立记录故障，只有连接和订阅都恢复后才复位。
internal sealed class DeviceReconnectPolicy
{
    private const int GROWTH = 2;
    private const int JITTER_DIVISOR = 5;
    private const long LOG_INTERVAL_MS = 60_000;
    private readonly int _base_ms;
    private readonly int _limit_ms;
    private int _delay_ms;
    private Type _last_type;
    private string _last_message;
    private long _last_log_ms;

    public DeviceReconnectPolicy(int base_ms, int limit_ms)
    {
        if (base_ms <= 0) throw new ArgumentOutOfRangeException(nameof(base_ms));
        if (limit_ms != 0 && limit_ms < base_ms)
            throw new ArgumentOutOfRangeException(nameof(limit_ms));

        _base_ms = base_ms;
        _limit_ms = limit_ms == 0 ? base_ms : limit_ms;
        Reset();
    }

    public void Reset()
    {
        _delay_ms = _base_ms;
        _last_type = null;
        _last_message = null;
    }

    public int GetDelayMilliseconds()
    {
        // 错开同时掉线设备的重试时间，固定周期模式不引入抖动。
        int minimum = Math.Max(_base_ms, _delay_ms - _delay_ms / JITTER_DIVISOR);
        return Random.Shared.Next(minimum, _delay_ms);
    }

    public bool RecordFailureAndCheckLog(Exception error, long now_ms)
    {
        // 首次失败仍等一个基础周期。变更错误信息不重置退避。
        if (_last_type != null)
            _delay_ms = (int)Math.Min(_limit_ms, (long)_delay_ms * GROWTH);

        if (_last_type == error.GetType() && _last_message == error.Message &&
            now_ms - _last_log_ms < LOG_INTERVAL_MS)
            return false;

        _last_type = error.GetType();
        _last_message = error.Message;
        _last_log_ms = now_ms;
        return true;
    }
}
