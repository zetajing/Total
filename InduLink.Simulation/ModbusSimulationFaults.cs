using System;
using System.Buffers.Binary;
using InduLink.Protocols.Modbus;

namespace InduLink.Simulation
{
    /// <summary>下一帧标准读请求（功能码 01～04）的模拟结果。</summary>
    public enum ModbusReadFault
    {
        /// <summary>不注入单次故障。</summary>
        None,
        /// <summary>不返回响应，连接保持打开。</summary>
        Timeout,
        /// <summary>收到请求后断开当前客户端。</summary>
        Disconnect,
        /// <summary>返回字节数和实际数据均比正常响应少一个字节的完整 TCP 帧。</summary>
        ShortResponse,
        /// <summary>改变首个数据字节，不修改内存点位。</summary>
        CorruptValue
    }

    /// <summary>单台 Modbus TCP 模拟器的故障设置。所有客户端共享，默认关闭。</summary>
    public sealed class ModbusSimulationFaults
    {
        private readonly object _sync = new object();
        private int _delayMs;
        private int _jitterMs;
        private int _timeoutPercent;
        private int _errorPercent;
        private ModbusAddress _badAddress;
        private ModbusReadFault _nextRead;
        private bool _dropWriteReply;
        private string _lastFault;
        private long _count;

        /// <summary>尚未触发的单次读故障。</summary>
        public ModbusReadFault PendingRead { get { lock (_sync) return _nextRead; } }
        /// <summary>是否等待丢弃下一次成功写入的确认。</summary>
        public bool IsWriteReplyPending { get { lock (_sync) return _dropWriteReply; } }
        /// <summary>最近一次生效的故障说明，不含报文内容。</summary>
        public string LastFault { get { lock (_sync) return _lastFault; } }
        /// <summary>自上次清除以来实际注入的次数，单纯延迟不计入。</summary>
        public long Count { get { lock (_sync) return _count; } }

        /// <summary>配置固定延迟和额外随机延迟（毫秒），超时与设备异常的概率合计不超过 100%。</summary>
        /// <param name="delayMs">处理请求前的等待时间，0～60000。</param>
        /// <param name="jitterMs">额外等待 0 到此值，0～60000。</param>
        /// <param name="timeoutPercent">不执行、不回复的概率，0～100。</param>
        /// <param name="errorPercent">返回 04 设备故障且不执行的概率，0～100。</param>
        /// <param name="badReadAddress">读范围包含此地址时返回 02，空值关闭。</param>
        public void Configure(int delayMs = 0, int jitterMs = 0, int timeoutPercent = 0,
            int errorPercent = 0, string badReadAddress = null)
        {
            if (delayMs is < 0 or > 60000) throw new ArgumentOutOfRangeException(nameof(delayMs));
            if (jitterMs is < 0 or > 60000) throw new ArgumentOutOfRangeException(nameof(jitterMs));
            if (timeoutPercent is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(timeoutPercent));
            if (errorPercent < 0 || errorPercent > 100 - timeoutPercent)
                throw new ArgumentOutOfRangeException(nameof(errorPercent), "超时和异常概率合计不能超过 100%。");
            var address = string.IsNullOrWhiteSpace(badReadAddress)
                ? null : ModbusDeviceProfiles.Generic.ParseAddress(badReadAddress.Trim());
            lock (_sync)
            {
                _delayMs = delayMs;
                _jitterMs = jitterMs;
                _timeoutPercent = timeoutPercent;
                _errorPercent = errorPercent;
                _badAddress = address;
            }
        }

        /// <summary>设置或替换一次读故障，写请求和本地刷新不消耗它。</summary>
        public void SetNextReadFault(ModbusReadFault fault)
        {
            if (!Enum.IsDefined(fault)) throw new ArgumentOutOfRangeException(nameof(fault));
            lock (_sync) _nextRead = fault;
        }

        /// <summary>下一次标准写入成功后保留新值，但不发送确认。重复设置不叠加。</summary>
        public void DropNextWriteReply()
        {
            lock (_sync) _dropWriteReply = true;
        }

        /// <summary>清除持续设置、待触发故障及计数。已接收的请求按原计划执行。</summary>
        public void Clear()
        {
            lock (_sync)
            {
                Configure();
                _nextRead = ModbusReadFault.None;
                _dropWriteReply = false;
                _lastFault = null;
                _count = 0;
            }
        }

        internal enum Action { Normal, Timeout, Disconnect, ShortResponse, CorruptValue, BadAddress, DeviceError, DropReply }

        // 一个请求只选择一种故障。并发连接争用时，只有第一个匹配的请求能消耗单次设置。
        internal Action SelectAction(byte[] request, out int delayMs)
        {
            lock (_sync)
            {
                delayMs = _delayMs + Random.Shared.Next(_jitterMs + 1);
                var function = request[1];
                if (function is >= 1 and <= 4)
                {
                    if (_nextRead != ModbusReadFault.None)
                    {
                        var fault = _nextRead;
                        _nextRead = ModbusReadFault.None;
                        return fault switch
                        {
                            ModbusReadFault.Timeout => Action.Timeout,
                            ModbusReadFault.Disconnect => Action.Disconnect,
                            ModbusReadFault.ShortResponse => Action.ShortResponse,
                            ModbusReadFault.CorruptValue => Action.CorruptValue,
                            _ => throw new InvalidOperationException()
                        };
                    }
                    if (ContainsBadAddress(request)) return Action.BadAddress;
                }

                if (function is 5 or 6 or 15 or 16 or 23 && _dropWriteReply)
                    return Action.DropReply;

                if (_timeoutPercent + _errorPercent == 0) return Action.Normal;
                var sample = Random.Shared.Next(100);
                if (sample < _timeoutPercent) return Action.Timeout;
                if (sample < _timeoutPercent + _errorPercent) return Action.DeviceError;
                return Action.Normal;
            }
        }

        private bool ContainsBadAddress(byte[] request)
        {
            if (_badAddress == null || request.Length < 6) return false;
            var area = request[1] switch
            {
                1 => ModbusArea.Coil,
                2 => ModbusArea.DiscreteInput,
                3 => ModbusArea.HoldingRegister,
                4 => ModbusArea.InputRegister,
                _ => throw new InvalidOperationException()
            };
            int start = BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(2));
            int length = BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(4));
            int target = _badAddress.ZeroBasedAddress;
            return area == _badAddress.Area && start <= target && target < start + length;
        }

        internal bool TryDropWriteReply()
        {
            lock (_sync)
            {
                if (!_dropWriteReply) return false;
                _dropWriteReply = false;
                Record("写入已执行，确认已丢弃");
                return true;
            }
        }

        internal void Record(string description)
        {
            lock (_sync)
            {
                _count++;
                _lastFault = description;
            }
        }
    }
}
