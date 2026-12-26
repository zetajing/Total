using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace InduLink.Simulation
{
    internal static class SimulatorConnections
    {
        internal static async Task DrainAsync(TcpListener listener)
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
                    if (!listener.Pending())
                    {
                        await Task.Delay(QUIET_MS, deadline.Token).ConfigureAwait(false);
                        if (!listener.Pending()) return;
                    }
                    try
                    {
                        using var client = await listener.AcceptTcpClientAsync(deadline.Token).ConfigureAwait(false);
                    }
                    catch (SocketException error) when (error.SocketErrorCode is SocketError.ConnectionReset
                        or SocketError.ConnectionAborted)
                    {
                        // 对端抢先断开时仍需清理队列中其他连接。
                        continue;
                    }
                }
            }
            catch (OperationCanceledException) when (deadline.IsCancellationRequested) { return; }
        }
    }
}
