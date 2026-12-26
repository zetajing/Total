using System;

namespace InduLink.Simulation
{
    /// <summary>S7、OPC UA 模拟点位的单次读故障。</summary>
    public enum SimulationReadFault
    {
        /// <summary>取消待触发的读故障。</summary>
        None,
        /// <summary>模拟超时。</summary>
        Timeout,
        /// <summary>断开 S7 连接或让 OPC UA 会话失效。</summary>
        Disconnect,
        /// <summary>返回不完整的结果集。</summary>
        ShortResponse,
        /// <summary>返回异常值，不改变模拟内存。</summary>
        CorruptValue,
        /// <summary>返回设备错误。</summary>
        DeviceError
    }

    /// <summary>每台模拟设备独立的请求设置，同一实例的客户端共享单次触发机会。</summary>
    public sealed class SimulationRequestFaults
    {
        private readonly object _sync = new object();
        private int _delayMs;
        private int _jitterMs;
        private int _timeoutPercent;
        private int _errorPercent;
        private SimulationReadFault _nextRead;
        private bool _dropWrite;
        private long _count;
        private string _lastFault;

        /// <summary>固定延迟和额外随机上限各为 0～60000 毫秒。超时与设备错误概率合计不超过 100%。</summary>
        public void Configure(int delayMs = 0, int jitterMs = 0, int timeoutPercent = 0, int errorPercent = 0)
        {
            if (delayMs is < 0 or > 60000) throw new ArgumentOutOfRangeException(nameof(delayMs), "延迟应在 0～60000 毫秒之间。");
            if (jitterMs is < 0 or > 60000) throw new ArgumentOutOfRangeException(nameof(jitterMs), "随机增加应在 0～60000 毫秒之间。");
            if (timeoutPercent is < 0 or > 100 || errorPercent < 0 || errorPercent > 100 - timeoutPercent)
                throw new ArgumentException("概率必须为非负整数，合计不能超过 100%。");
            lock (_sync)
            {
                _delayMs = delayMs;
                _jitterMs = jitterMs;
                _timeoutPercent = timeoutPercent;
                _errorPercent = errorPercent;
            }
        }

        /// <summary>设置下一次读故障。重复设置时以后一次为准。</summary>
        public void SetNextReadFault(SimulationReadFault fault)
        {
            if (!Enum.IsDefined(fault)) throw new ArgumentOutOfRangeException(nameof(fault));
            lock (_sync) _nextRead = fault;
        }

        /// <summary>下一次写成功后不返回成功确认。S7 丢包，OPC UA 返回服务超时。</summary>
        public void DropNextWriteReply()
        {
            lock (_sync) _dropWrite = true;
        }

        /// <summary>清除持续设置、待触发故障及统计。</summary>
        public void Clear()
        {
            lock (_sync)
            {
                Configure();
                _nextRead = SimulationReadFault.None;
                _dropWrite = false;
                _count = 0;
                _lastFault = null;
            }
        }

        /// <summary>尚未触发的读故障。</summary>
        public SimulationReadFault PendingRead { get { lock (_sync) return _nextRead; } }
        /// <summary>是否等待写入成功。</summary>
        public bool IsWriteReplyPending { get { lock (_sync) return _dropWrite; } }
        /// <summary>触发次数，不含纯延迟。</summary>
        public long Count { get { lock (_sync) return _count; } }
        /// <summary>最近一次触发的故障。</summary>
        public string LastFault { get { lock (_sync) return _lastFault; } }

        internal SimulationReadFault Select(bool isWrite, out int delayMs)
        {
            lock (_sync)
            {
                delayMs = _delayMs + Random.Shared.Next(_jitterMs + 1);
                if (!isWrite && _nextRead != SimulationReadFault.None)
                {
                    var fault = _nextRead;
                    _nextRead = SimulationReadFault.None;
                    return fault;
                }
                var sample = Random.Shared.Next(100);
                if (sample < _timeoutPercent) return SimulationReadFault.Timeout;
                if (sample < _timeoutPercent + _errorPercent) return SimulationReadFault.DeviceError;
                return SimulationReadFault.None;
            }
        }

        internal bool TakeWriteFault()
        {
            lock (_sync)
            {
                if (!_dropWrite) return false;
                _dropWrite = false;
                Record("写入已执行，未返回成功确认");
                return true;
            }
        }

        internal void Record(string message)
        {
            lock (_sync)
            {
                _lastFault = message;
                _count++;
            }
        }
    }
}
