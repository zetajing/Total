using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace InduLink.Simulation
{
    /// <summary>管理本机 Snap7Server 子进程及模拟端口。仅处理该进程的 S7 请求。</summary>
    public sealed class Snap7Simulator : IAsyncDisposable
    {
        private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);
        private readonly ProcessStartInfo _start;
        private readonly TcpListener _listener;
        private readonly int _localPort;
        private Process _process;
        private CancellationTokenSource _stop;
        private Task _sessions = Task.CompletedTask;
        private bool _disposed;
        private volatile int _badByte = -1;

        /// <summary>读取覆盖指定 DB1 字节偏移时返回设备错误，传 null 关闭。</summary>
        public void SetBadReadByte(int? offset)
        {
            if (offset is < 0 or > 65535) throw new ArgumentOutOfRangeException(nameof(offset));
            _badByte = offset ?? -1;
        }

        /// <summary>创建 S7 模拟器。使用项目自带的 Snap7Server.exe，默认只监听本机 102 端口。</summary>
        public Snap7Simulator(string executable, string address = "127.0.0.1", int port = 102,
            float initialFloat = 12.5f, bool initialBool = true, IEnumerable<string> points = null)
        {
            if (port is < 1 or > 65535) throw new ArgumentOutOfRangeException(nameof(port));
            _listener = new TcpListener(IPAddress.Parse(address), port);
            _start = new ProcessStartInfo(Path.GetFullPath(executable))
            {
                WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(executable)),
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            // x64 测试宿主可能传入自己的 DOTNET_ROOT。仅为依赖运行时的 x86 子进程选择本机 x86 安装。
            var x86Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "dotnet");
            if (OperatingSystem.IsWindows() && !File.Exists(Path.Combine(_start.WorkingDirectory, "hostfxr.dll")) &&
                !_start.Environment.ContainsKey("DOTNET_ROOT_X86") && File.Exists(Path.Combine(x86Root, "dotnet.exe")))
                _start.Environment["DOTNET_ROOT_X86"] = x86Root;
            using var reservation = new TcpListener(IPAddress.Loopback, 0);
            reservation.Start();
            _localPort = ((IPEndPoint)reservation.LocalEndpoint).Port;
            var arguments = _start.ArgumentList;
            arguments.Add("--address");
            arguments.Add("127.0.0.1");
            arguments.Add("--port");
            arguments.Add(_localPort.ToString(CultureInfo.InvariantCulture));
            arguments.Add("--float");
            arguments.Add(initialFloat.ToString("R", CultureInfo.InvariantCulture));
            arguments.Add("--bool");
            arguments.Add(initialBool.ToString());
            if (points == null) return;
            foreach (var point in points)
            {
                arguments.Add("--point");
                arguments.Add(point);
            }
        }

        /// <summary>仅作用于 S7 变量读写，连接握手不消耗故障。</summary>
        public SimulationRequestFaults Faults { get; } = new SimulationRequestFaults();
        /// <summary>模拟进程是否仍在运行。</summary>
        public bool IsRunning => _process != null && !_process.HasExited;
        /// <summary>模拟断线时保留子进程及 DB1 当前值。</summary>
        public bool IsOffline => _stop == null;
        /// <summary>最近一次会话处理错误。</summary>
        public string LastError { get; private set; }

        /// <summary>启动模拟进程和外部监听端口。</summary>
        public Task StartAsync(CancellationToken token = default) => OpenAsync(false, token);

        /// <summary>重新启动模拟进程，DB1 恢复初值。</summary>
        public Task RestartAsync(CancellationToken token = default) => OpenAsync(true, token);

        /// <summary>恢复原端口，保留断线前的 DB1。</summary>
        public Task RestoreConnectionAsync(CancellationToken token = default) => OpenAsync(false, token);

        private async Task OpenAsync(bool restart, CancellationToken token)
        {
            await _gate.WaitAsync(token).ConfigureAwait(false);
            bool startProcess = restart || !IsRunning;
            try
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (IsRunning && !IsOffline && !restart) return;
                if (startProcess)
                {
                    await CloseConnectionsAsync().ConfigureAwait(false);
                    await StopProcessAsync().ConfigureAwait(false);
                    _process = Process.Start(_start) ?? throw new InvalidOperationException("无法启动 Snap7Server。");
                    using var startup = CancellationTokenSource.CreateLinkedTokenSource(token);
                    startup.CancelAfter(TimeSpan.FromSeconds(10));
                    var ready = await _process.StandardOutput.ReadLineAsync(startup.Token).ConfigureAwait(false);
                    if (ready == null || _process.HasExited)
                        throw new InvalidOperationException(await _process.StandardError.ReadToEndAsync(startup.Token));
                }
                token.ThrowIfCancellationRequested();
                _listener.Start();
                LastError = null;
                _stop = new CancellationTokenSource();
                _sessions = ListenAsync(_stop.Token);
            }
            catch
            {
                _listener.Stop();
                if (startProcess) await StopProcessAsync().ConfigureAwait(false);
                throw;
            }
            finally { _gate.Release(); }
        }

        /// <summary>断开所有客户端，暂停监听。</summary>
        public async Task SimulateDisconnectAsync()
        {
            await _gate.WaitAsync().ConfigureAwait(false);
            try { await CloseConnectionsAsync().ConfigureAwait(false); }
            finally { _gate.Release(); }
        }

        private async Task CloseConnectionsAsync()
        {
            if (_stop == null) return;
            _stop.Cancel();
            try
            {
                await _sessions.ConfigureAwait(false);
                await SimulatorConnections.DrainAsync(_listener).ConfigureAwait(false);
            }
            finally
            {
                _listener.Stop();
                _stop.Dispose();
                _stop = null;
            }
        }

        private async Task StopProcessAsync()
        {
            var process = _process;
            _process = null;
            if (process == null) return;
            using (process)
            {
                if (process.HasExited) return;
                process.Kill();
                await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            }
        }

        /// <summary>停止全部连接并释放本实例启动的子进程。</summary>
        public async ValueTask DisposeAsync()
        {
            await _gate.WaitAsync().ConfigureAwait(false);
            try
            {
                _disposed = true;
                try { await CloseConnectionsAsync().ConfigureAwait(false); }
                finally { await StopProcessAsync().ConfigureAwait(false); }
            }
            finally { _gate.Release(); }
        }

        private async Task ListenAsync(CancellationToken token)
        {
            const int MAX_SESSIONS = 64;
            var sessions = new List<Task>();
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var client = await _listener.AcceptTcpClientAsync(token).ConfigureAwait(false);
                    sessions.RemoveAll(task => task.IsCompletedSuccessfully);
                    if (token.IsCancellationRequested || sessions.Count >= MAX_SESSIONS || !IsRunning) client.Dispose();
                    else sessions.Add(ServeAsync(client, token));
                }
            }
            catch (Exception error) when (token.IsCancellationRequested &&
                error is OperationCanceledException or SocketException or ObjectDisposedException)
            { return; }
            finally { await Task.WhenAll(sessions).ConfigureAwait(false); }
        }

        private async Task ServeAsync(TcpClient client, CancellationToken token)
        {
            using var connection = client;
            using var local = new TcpClient();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            try
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(3));
                await local.ConnectAsync(IPAddress.Loopback, _localPort, timeout.Token).ConfigureAwait(false);
                var source = client.GetStream();
                var server = local.GetStream();
                while (!token.IsCancellationRequested)
                {
                    timeout.CancelAfter(Timeout.Infinite);
                    var request = await ReadPacketAsync(source, timeout, true).ConfigureAwait(false);
                    if (request == null) return;
                    timeout.CancelAfter(Timeout.Infinite);
                    // TPKT + COTP 共 7 字节，S7 Job 头为 10 字节，随后是读变量 04 或写变量 05。
                    bool isJob = request.Length >= 19 && request[5] == 0xF0 && request[7] == 0x32 && request[8] == 1;
                    bool isWrite = isJob && request[17] == 5;
                    var fault = SimulationReadFault.None;
                    if (isWrite || (isJob && request[17] == 4))
                    {
                        fault = Faults.Select(isWrite, out int delay);
                        if (!isWrite && fault == SimulationReadFault.None && HitsBadByte(request))
                            fault = SimulationReadFault.DeviceError;
                        if (delay > 0) await Task.Delay(delay, token).ConfigureAwait(false);
                    }
                    if (fault == SimulationReadFault.Disconnect)
                    {
                        Faults.Record("读取断线");
                        return;
                    }
                    if (fault == SimulationReadFault.Timeout)
                    {
                        Faults.Record("请求超时，未执行");
                        continue;
                    }
                    timeout.CancelAfter(TimeSpan.FromSeconds(10));
                    if (fault == SimulationReadFault.DeviceError)
                    {
                        Faults.Record("设备异常，未执行");
                        await source.WriteAsync(CreateErrorReply(request), timeout.Token).ConfigureAwait(false);
                        continue;
                    }

                    await server.WriteAsync(request, timeout.Token).ConfigureAwait(false);
                    var reply = await ReadPacketAsync(server, timeout, false).ConfigureAwait(false);
                    if (reply == null) return;
                    if (isWrite && WriteSucceeded(reply) && Faults.TakeWriteFault()) continue;
                    if (fault != SimulationReadFault.None) reply = ChangeReadReply(reply, fault);
                    await source.WriteAsync(reply, timeout.Token).ConfigureAwait(false);
                }
            }
            catch (Exception error) when (error is OperationCanceledException or IOException or SocketException or InvalidDataException)
            {
                if (!token.IsCancellationRequested) LastError = error.Message;
            }
        }

        private static async Task<byte[]> ReadPacketAsync(NetworkStream stream, CancellationTokenSource timeout, bool allowIdle)
        {
            var header = new byte[4];
            if (await stream.ReadAsync(header.AsMemory(0, 1), timeout.Token).ConfigureAwait(false) == 0) return null;
            if (allowIdle) timeout.CancelAfter(TimeSpan.FromSeconds(10));
            await stream.ReadExactlyAsync(header.AsMemory(1), timeout.Token).ConfigureAwait(false);
            int length = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(2));
            if (header[0] != 3 || length < 7) throw new InvalidDataException("无效的 TPKT 帧。");
            var packet = new byte[length];
            header.CopyTo(packet, 0);
            await stream.ReadExactlyAsync(packet.AsMemory(4), timeout.Token).ConfigureAwait(false);
            return packet;
        }

        private bool HitsBadByte(byte[] request)
        {
            int target = _badByte;
            if (target < 0) return false;
            // S7ANY 每项 12 字节，地址按位编码。命中任一项时拒绝整个读请求。
            for (int i = 0; i < request[18]; i++)
            {
                int start = 19 + i * 12;
                if (start + 12 > request.Length || request[start + 2] != 0x10) break;
                if (request[start + 8] != 0x84 || BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(start + 6)) != 1)
                    continue;
                int bits = request[start + 3] switch
                {
                    1 => 1,
                    2 or 3 => 8,
                    4 or 5 => 16,
                    6 or 7 or 8 => 32,
                    _ => 0
                };
                int count = BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(start + 4));
                int first = request[start + 9] << 16 | request[start + 10] << 8 | request[start + 11];
                if (bits > 0 && first < (target + 1) * 8 && first + bits * count > target * 8) return true;
            }
            return false;
        }

        private static bool WriteSucceeded(byte[] reply)
        {
            if (reply.Length < 22 || reply[17] != 0 || reply[18] != 0 || reply[19] != 5 ||
                reply[20] == 0 || reply.Length < 21 + reply[20]) return false;
            for (int i = 0; i < reply[20]; i++)
                if (reply[21 + i] != 0xff) return false;
            return true;
        }

        private static byte[] CreateErrorReply(byte[] request)
        {
            // S7 Ack_Data，保留请求序号，返回资源错误，写请求不会进入 DB1。
            var reply = new byte[19];
            Array.Copy(request, reply, 13);
            reply[2] = 0;
            reply[3] = 19;
            reply[8] = 3;
            reply[17] = 0x83;
            reply[18] = 1;
            return reply;
        }

        private byte[] ChangeReadReply(byte[] reply, SimulationReadFault fault)
        {
            // 19 字节响应头、2 字节参数和首项 4 字节数据头之后才是实际值。
            if (reply.Length < 26 || reply[19] != 4 || reply[21] != 0xff) return reply;
            if (fault == SimulationReadFault.CorruptValue)
            {
                reply[25] ^= 1;
                Faults.Record("读取值首字节最低位翻转");
            }
            else if (fault == SimulationReadFault.ShortResponse)
            {
                // 保持 TPKT 边界，S7 数据区比声明的长度少一个字节。
                Array.Resize(ref reply, reply.Length - 1);
                BinaryPrimitives.WriteUInt16BigEndian(reply.AsSpan(2), (ushort)reply.Length);
                Faults.Record("读取响应少一个字节");
            }
            return reply;
        }
    }
}
