using System;
using System.Linq;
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
            ClosePlc();
            var plc = new Plc(_options.CpuType, _options.Host, _options.Rack, _options.Slot);
            try
            {
                using (var timeoutCts = new CancellationTokenSource(_options.ConnectTimeoutMilliseconds))
                using (var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token))
                {
                    try { await plc.OpenAsync(linkedCts.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                    { throw new InduLinkTimeoutException("Siemens S7 connect timeout."); }
                }
                if (!plc.IsConnected)
                    throw new InduLinkConnectionException("S7.NetPlus completed OpenAsync but the PLC is not connected.");
                _plc = plc;
            }
            catch (InduLinkTimeoutException)
            {
                SafeClose(plc);
                throw;
            }
            catch (OperationCanceledException)
            {
                SafeClose(plc);
                throw;
            }
            catch (Exception ex)
            {
                SafeClose(plc);
                throw new InduLinkConnectionException("Failed to connect Siemens S7 device.", ex);
            }
        }

        protected override Task DisconnectCoreAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ClosePlc();
            return Task.CompletedTask;
        }

        protected override void OnOperationTimeout() { ClosePlc(); }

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
            catch (OperationCanceledException ex)
            {
                if (writeOperation)
                {
                    ClosePlc();
                    throw new InduLinkWriteUncertainException(
                        "S7 write outcome is unknown; the write was not replayed.", ex);
                }
                throw;
            }
            catch (InduLinkAddressParseException) { throw; }
            catch (InduLinkDataConversionException) { throw; }
            catch (PlcException ex) when (!writeOperation || IsExplicitPlcWriteRejection(ex))
            {
                // S7.Net 0.20 wraps both explicit write response errors and IO
                // failures in PlcException(ErrorCode.WriteData). Only a response
                // that contains a documented PLC rejection is deterministic.
                throw new InduLinkProtocolException("S7 PLC rejected the request.", ex);
            }
            catch (Exception ex) when (writeOperation && IsExplicitPlcWriteRejection(ex))
            {
                // The typed WriteAsync API reports item-level PLC rejections as an
                // AggregateException instead of wrapping them in PlcException.
                throw new InduLinkProtocolException("S7 PLC rejected the write.", ex);
            }
            catch (Exception first)
            {
                ClosePlc();
                if (!_options.AutoReconnect || !allowRetry)
                {
                    if (writeOperation)
                    {
                        throw new InduLinkWriteUncertainException(
                            "S7 write outcome is unknown; the write was not replayed.", first);
                    }
                    throw new InduLinkConnectionException("S7 communication failed.", first);
                }

                try
                {
                    await ConnectCoreAsync(cancellationToken).ConfigureAwait(false);
                    return await operation(cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception retry)
                {
                    ClosePlc();
                    if (writeOperation)
                    {
                        throw new InduLinkWriteUncertainException(
                            "S7 write outcome is unknown after reconnect; the write may have been applied and was not replayed again.", retry);
                    }
                    throw new InduLinkConnectionException("S7 communication failed after reconnect.", retry);
                }
            }
        }

        internal static bool IsExplicitPlcWriteRejection(PlcException exception)
        {
            if (exception == null || exception.ErrorCode != ErrorCode.WriteData)
                return false;

            return HasExplicitPlcStatus(exception.InnerException);
        }

        private static bool IsExplicitPlcWriteRejection(Exception exception)
        {
            return HasExplicitPlcStatus(exception);
        }

        private static bool HasExplicitPlcStatus(Exception exception)
        {
            if (exception is AggregateException aggregate)
                return aggregate.InnerExceptions.Count > 0 && aggregate.InnerExceptions.All(HasExplicitPlcStatus);

            // WriteBytesWithASingleRequestAsync wraps ValidateResponseCode failures
            // in a generic Exception whose message identifies the PLC's status.
            // In 0.20.0, scalar WriteAsync exposes the same ValidateResponseCode
            // text inside an AggregateException. Socket/stream/framing failures
            // have different types or messages and remain outcome-unknown.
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
