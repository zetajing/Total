using System;
using System.Threading;
using System.Threading.Tasks;
using MQTTnet.Client;

namespace InduLink.Protocols.Mqtt
{
    // 托管模式下由宿主负责重连，独立客户端才启动本地重连循环。
    public sealed partial class MqttClient
    {
        private Task OnDisconnectedAsync(MqttClientDisconnectedEventArgs args)
        {
            Volatile.Write(ref _connectionReady, 0);
            ResetSamples();
            RaiseConnectionChanged(new MqttConnectionChangedEventArgs(false,
                string.IsNullOrWhiteSpace(args.ReasonString)
                    ? args.Reason.ToString() : args.ReasonString,
                args.Exception));

            if (_options.AutoReconnect && CanReconnect())
                ScheduleReconnect();
            return Task.CompletedTask;
        }

        private bool CanReconnect()
        {
            return Volatile.Read(ref _manualDisconnect) == 0 &&
                Volatile.Read(ref _disposeRequested) == 0;
        }

        private void ScheduleReconnect()
        {
            lock (_reconnectSync)
            {
                if (!CanReconnect() || _reconnectCancellation.IsCancellationRequested) return;
                if (!_reconnectTask.IsCompleted) return;
                var token = _reconnectCancellation.Token;
                _reconnectTask = Task.Run(() => ReconnectLoopAsync(token), token);
            }
        }

        private async Task ReconnectLoopAsync(CancellationToken cancellationToken)
        {
            const long BACKOFF_FACTOR = 2;
            var delay = _options.ReconnectInitialDelayMilliseconds;
            while (!cancellationToken.IsCancellationRequested && CanReconnect())
            {
                try
                {
                    await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
                    // 传输层连通后仍须确认订阅恢复完成。
                    if (IsConnected) return;
                    await ConnectAsync(cancellationToken).ConfigureAwait(false);
                    if (IsConnected) return;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    Logger.Warn($"MQTT 重连失败，设备 {DeviceId}，{ex.Message}");
                }

                delay = (int)Math.Min(_options.ReconnectMaxDelayMilliseconds, delay * BACKOFF_FACTOR);
            }
        }

        private void EnsureReconnectCancellationAvailable()
        {
            lock (_reconnectSync)
            {
                if (!_reconnectCancellation.IsCancellationRequested) return;
                _reconnectCancellation.Dispose();
                _reconnectCancellation = new CancellationTokenSource();
                _reconnectTask = Task.CompletedTask;
            }
        }

        private void CancelReconnect()
        {
            lock (_reconnectSync)
            {
                if (!_reconnectCancellation.IsCancellationRequested) _reconnectCancellation.Cancel();
            }
        }
    }
}
