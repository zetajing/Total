using System;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Exceptions;
using S7.Net;

namespace InduLink.Protocols.S7
{
    public sealed partial class SiemensS7Client
    {
        protected override async Task ConnectCoreAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ClosePlc();
            var plc = new Plc(_options.CpuType, _options.Host, _options.Port, _options.Rack, _options.Slot);
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(_options.ConnectTimeoutMilliseconds);
            try
            {
                await plc.OpenAsync(deadline.Token).ConfigureAwait(false);
                if (!plc.IsConnected)
                    throw new InduLinkConnectionException(
                        "S7.NetPlus completed OpenAsync but the PLC is not connected.");
                _plc = plc;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                SafeClose(plc);
                throw new InduLinkTimeoutException("Siemens S7 connect timeout.");
            }
            catch (OperationCanceledException)
            {
                SafeClose(plc);
                throw;
            }
            catch (Exception error)
            {
                SafeClose(plc);
                throw new InduLinkConnectionException(
                    "Failed to connect Siemens S7 device.", error);
            }
        }

        protected override Task DisconnectCoreAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ClosePlc();
            return Task.CompletedTask;
        }

        protected override void OnOperationTimeout() { ClosePlc(); }

        private const string WRITE_NOT_REPLAYED =
            "S7 write outcome is unknown; the write was not replayed.";

        private async Task<T> ExecuteWithReconnectAsync<T>(
            Func<CancellationToken, Task<T>> operation,
            CancellationToken cancellationToken,
            bool allowRetry = true,
            bool writeOperation = false)
        {
            EnsureConnected();
            try
            {
                return await operation(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException error) when (writeOperation)
            {
                ClosePlc();
                throw new InduLinkWriteUncertainException(WRITE_NOT_REPLAYED, error);
            }
            catch (OperationCanceledException) { throw; }
            catch (InduLinkAddressParseException) { throw; }
            catch (InduLinkDataConversionException) { throw; }
            catch (PlcException ex) when (!writeOperation || IsExplicitPlcWriteRejection(ex))
            {
                // 写入错误也可能来自网络中断，只有 PLC 明确拒绝才确定未执行。
                throw new InduLinkProtocolException("S7 PLC rejected the request.", ex);
            }
            catch (Exception ex) when (writeOperation && HasExplicitPlcStatus(ex))
            {
                // 类型化写入可能把 PLC 返回码包装在 AggregateException 中。
                throw new InduLinkProtocolException("S7 PLC rejected the write.", ex);
            }
            catch (Exception first)
            {
                ClosePlc();
                if (_options.AutoReconnect && allowRetry)
                    return await RetryOnceAsync(operation, cancellationToken, writeOperation)
                        .ConfigureAwait(false);

                if (writeOperation)
                    throw new InduLinkWriteUncertainException(WRITE_NOT_REPLAYED, first);

                throw new InduLinkConnectionException("S7 communication failed.", first);
            }
        }

        private async Task<T> RetryOnceAsync<T>(
            Func<CancellationToken, Task<T>> operation, CancellationToken token, bool is_write)
        {
            // 不递归调用重连入口，避免持续故障时无限重试。
            try
            {
                await ConnectCoreAsync(token).ConfigureAwait(false);
                return await operation(token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception error)
            {
                ClosePlc();
                if (is_write)
                    throw new InduLinkWriteUncertainException(
                        "S7 write outcome is unknown after reconnect; " +
                        "the write may have been applied and was not replayed again.", error);

                throw new InduLinkConnectionException(
                    "S7 communication failed after reconnect.", error);
            }
        }

        internal static bool IsExplicitPlcWriteRejection(PlcException exception)
        {
            if (exception == null || exception.ErrorCode != ErrorCode.WriteData)
                return false;

            return HasExplicitPlcStatus(exception.InnerException);
        }

        private static bool HasExplicitPlcStatus(Exception exception)
        {
            if (exception is AggregateException aggregate)
            {
                // 混合异常中只要有一次网络失败，就不能断言所有写入都被拒绝。
                if (aggregate.InnerExceptions.Count == 0) return false;
                foreach (var error in aggregate.InnerExceptions)
                {
                    if (!HasExplicitPlcStatus(error)) return false;
                }
                return true;
            }

            // S7.Net 0.20 的 PLC 拒绝状态通过普通 Exception 的固定前缀返回。
            return exception != null && exception.GetType() == typeof(Exception) &&
                exception.Message.StartsWith("Received error from PLC:", StringComparison.Ordinal);
        }

        protected override void DisposeCore()
        {
            ClosePlc();
        }

        private void EnsureConnected()
        {
            if (!IsConnected) throw new InduLinkConnectionException("S7 client is not connected.");
        }

        private void ClosePlc()
        {
            var plc = _plc;
            _plc = null;
            SafeClose(plc);
        }

        private void SafeClose(Plc plc)
        {
            if (plc == null) return;
            // 关闭失败应留下诊断，同时保留最初的通信异常。
            try { plc.Close(); }
            catch (Exception error) { Logger.Warn("S7 关闭连接失败，" + error.Message); }
        }
    }
}
