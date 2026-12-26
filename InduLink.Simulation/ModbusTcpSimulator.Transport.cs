using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using NModbus;
using FaultAction = InduLink.Simulation.ModbusSimulationFaults.Action;

namespace InduLink.Simulation
{
    public sealed partial class ModbusTcpSimulator
    {
        private const int MAX_CLIENTS = 128;
        private const int FRAME_TIMEOUT_MS = 10000;
        private const int HEADER_LENGTH = 6; // 事务标识、协议标识和长度，站号放在后面的消息中。
        private readonly ModbusFactory _factory = new ModbusFactory();
        private int? _boundPort;
        private TcpListener _listener;
        private CancellationTokenSource _listenCancellation;
        private Task _listenTask = Task.CompletedTask;

        /// <summary>仅影响本实例的网络请求，本地查看和修改模拟值不触发故障。</summary>
        public ModbusSimulationFaults Faults { get; } = new ModbusSimulationFaults();

        protected override Task StartTransportAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            // 端口 0 只在首次启动时分配，模拟断网或重启必须恢复原来的端口。
            _listener = new TcpListener(_address, Port);
            _listener.Start();
            _boundPort = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _listenCancellation = new CancellationTokenSource();
            var slave = _factory.CreateSlave(_slaveId, _store);
            _listenTask = ListenAsync(slave, _listenCancellation.Token);
            return Task.CompletedTask;
        }

        protected override async Task StopTransportAsync()
        {
            try
            {
                _listenCancellation?.Cancel();
                await _listenTask.ConfigureAwait(false);
                if (_listenCancellation != null) await DrainConnectionsAsync().ConfigureAwait(false);
            }
            finally
            {
                _listener?.Stop();
                _listener = null;
                _listenCancellation?.Dispose();
                _listenCancellation = null;
                _listenTask = Task.CompletedTask;
                if (!IsRunning)
                {
                    _boundPort = null;
                    Faults.Clear();
                }
            }
        }

        private async Task DrainConnectionsAsync()
        {
            // Windows 上已完成握手的连接可能还排在 Accept 队列中。只接收并关闭，不再处理请求。
            // 等待一个短暂的空闲窗口，同时限制持续接入时的总等待时间。
            const int QUIET_MS = 5;
            const int MAX_DRAIN_MS = 50;
            using var deadline = new CancellationTokenSource(MAX_DRAIN_MS);
            try
            {
                while (!deadline.IsCancellationRequested)
                {
                    if (!_listener.Pending())
                    {
                        await Task.Delay(QUIET_MS, deadline.Token).ConfigureAwait(false);
                        if (!_listener.Pending()) return;
                    }
                    using var client = await _listener.AcceptTcpClientAsync(deadline.Token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (deadline.IsCancellationRequested) { return; }
        }

        private async Task ListenAsync(IModbusSlave slave, CancellationToken token)
        {
            // 只有接入循环管理会话集合，退出时等所有会话结束，避免旧连接修改重启后的点位。
            var sessions = new List<Task>();
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var client = await _listener.AcceptTcpClientAsync(token).ConfigureAwait(false);
                    sessions.RemoveAll(session => session.IsCompletedSuccessfully);
                    if (token.IsCancellationRequested || sessions.Count >= MAX_CLIENTS)
                    {
                        client.Dispose();
                        continue;
                    }
                    sessions.Add(ServeClientAsync(client, slave, token));
                }
            }
            catch (Exception error) when (token.IsCancellationRequested &&
                error is OperationCanceledException or ObjectDisposedException or SocketException)
            {
                // 关闭监听时取消正在等待的新连接。
                return;
            }
            finally
            {
                await Task.WhenAll(sessions).ConfigureAwait(false);
            }
        }

        private async Task ServeClientAsync(TcpClient client, IModbusSlave slave, CancellationToken token)
        {
            using var connection = client;
            try
            {
                var stream = client.GetStream();
                var header = new byte[HEADER_LENGTH];
                while (!token.IsCancellationRequested)
                {
                    // 空闲连接可等待下一条命令。收到首字节后限制半帧的等待时间。
                    if (await stream.ReadAsync(header.AsMemory(0, 1), token).ConfigureAwait(false) == 0) return;
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                    timeout.CancelAfter(FRAME_TIMEOUT_MS);
                    await stream.ReadExactlyAsync(header.AsMemory(1), timeout.Token).ConfigureAwait(false);
                    int length = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(4));
                    if (header[2] != 0 || header[3] != 0 || length is < 2 or > 254) return;
                    var frame = new byte[length];
                    await stream.ReadExactlyAsync(frame, timeout.Token).ConfigureAwait(false);
                    if (frame[0] != _slaveId) continue;
                    timeout.CancelAfter(Timeout.Infinite);

                    var response = await ProcessFrameAsync(slave, frame, token).ConfigureAwait(false);
                    if (response == null) continue;
                    if (response.Length == 0) return;

                    // 复用原事务标识，短响应也写入实际帧长，避免破坏下一帧的边界。
                    BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(4), (ushort)response.Length);
                    var packet = new byte[HEADER_LENGTH + response.Length];
                    header.CopyTo(packet, 0);
                    response.CopyTo(packet, HEADER_LENGTH);
                    timeout.CancelAfter(FRAME_TIMEOUT_MS);
                    await stream.WriteAsync(packet, timeout.Token).ConfigureAwait(false);
                }
            }
            catch (Exception error) when (error is IOException or SocketException or OperationCanceledException)
            {
                // 对端断开、半帧超时或服务停止只结束当前会话。
                return;
            }
            catch (Exception error)
            {
                ReportTransportError(error);
            }
        }

        // 自行控制 TCP 帧的收发时机，功能码解析和实际数据读写仍交给 NModbus。
        private async Task<byte[]> ProcessFrameAsync(IModbusSlave slave, byte[] frame, CancellationToken token)
        {
            byte function = frame[1];
            var service = _factory.GetFunctionService(function);
            if (service == null) return ExceptionFrame(function, SlaveExceptionCodes.IllegalFunction);
            IModbusMessage request;
            try { request = service.CreateRequest(frame); }
            catch (Exception error) when (error is ArgumentException or FormatException or IndexOutOfRangeException)
            {
                return ExceptionFrame(function, SlaveExceptionCodes.IllegalDataValue);
            }

            var action = Faults.SelectAction(frame, out int delayMs);
            if (delayMs > 0) await Task.Delay(delayMs, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            switch (action)
            {
                case FaultAction.Timeout:
                    Faults.Record("请求超时，未执行");
                    return null;
                case FaultAction.Disconnect:
                    Faults.Record("读取中断开连接");
                    return Array.Empty<byte>();
                case FaultAction.DeviceError:
                    Faults.Record("设备故障 04");
                    return ExceptionFrame(function, SlaveExceptionCodes.SlaveDeviceFailure);
                case FaultAction.BadAddress:
                    Faults.Record("读取命中故障地址 02");
                    return ExceptionFrame(function, SlaveExceptionCodes.IllegalDataAddress);
            }

            byte[] response;
            try { response = slave.ApplyRequest(request).MessageFrame; }
            catch (InvalidModbusRequestException error)
            {
                return ExceptionFrame(function, error.ExceptionCode);
            }

            if (response[1] != function) return response;
            if (action == FaultAction.DropReply && Faults.TryDropWriteReply()) return null;
            if (action == FaultAction.ShortResponse && response.Length > 3)
            {
                response[2]--;
                Array.Resize(ref response, response.Length - 1);
                Faults.Record("读取响应少 1 字节");
            }
            if (action == FaultAction.CorruptValue && response.Length > 3)
            {
                response[3] ^= 1;
                Faults.Record("读取数据首字节最低位翻转");
            }
            return response;
        }

        private byte[] ExceptionFrame(byte function, byte code)
        {
            return new byte[] { _slaveId, (byte)(function | 0x80), code };
        }
    }
}
