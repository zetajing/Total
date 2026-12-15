using System;
using InduLink.Abstractions;
using InduLink.Diagnostics;
using InduLink.Exceptions;

namespace InduLink.Runtime;

internal sealed class ClientDiagnostics
{
    private readonly object _sync = new();
    private ConnectionStatus _status = ConnectionStatus.Disconnected;
    private InduLinkFailureCategory _category;
    private DateTimeOffset? _last_success;
    private DateTimeOffset? _last_operation;
    private string _last_error;
    private OperationFailureSnapshot _most_recent_failure;
    private int _consecutive_failures;
    private long _successes;
    private long _failures;
    private long _timeouts;
    private long _queue_timeouts;
    private long _elapsed_ms;
    private long _port_failures;
    private long _response_timeouts;
    private long _frame_errors;

    public void SetStatus(ConnectionStatus status)
    {
        lock (_sync) _status = status;
    }

    public void RecordSuccess(long elapsed_ms, bool is_connected, bool is_partial = false)
    {
        lock (_sync)
        {
            _successes++;
            _elapsed_ms = elapsed_ms;
            _last_operation = DateTimeOffset.UtcNow;
            _last_success = _last_operation;
            _category = InduLinkFailureCategory.None;
            if (is_connected) _status = ConnectionStatus.Connected;

            // 保持原有批次口径，有有效点位算一次成功，部分异常仍需在健康状态中反映。
            _consecutive_failures = is_partial ? _consecutive_failures + 1 : 0;
            _last_error = is_partial ? "Batch read completed with partial bad quality values." : null;
        }
    }

    public void RecordFailure(Exception error, bool is_connection_failure, long elapsed_ms)
    {
        var category = ClassifyFailure(error);
        bool is_timeout = IsTimeoutFailure(error);
        var is_queue_timeout = error is InduLinkQueueTimeoutException;
        var message = error?.Message;
        lock (_sync)
        {
            _failures++;
            _consecutive_failures++;
            if (is_timeout) _timeouts++;
            if (is_queue_timeout) _queue_timeouts++;
            _elapsed_ms = elapsed_ms;
            _category = category;
            _last_operation = DateTimeOffset.UtcNow;
            _last_error = message;
            // 与计数共用同一把锁和时间戳，避免并发读取到另一笔操作的耗时。
            _most_recent_failure = new OperationFailureSnapshot(
                _last_operation.Value, category, elapsed_ms, is_timeout, is_queue_timeout);
            if (is_connection_failure) _status = ConnectionStatus.Faulted;
        }
    }

    public void RecordSerialPortOpenFailure()
    {
        lock (_sync) _port_failures++;
    }

    public void RecordResponseTimeout()
    {
        lock (_sync) _response_timeouts++;
    }

    public void RecordFrameError()
    {
        lock (_sync) _frame_errors++;
    }

    public HealthSnapshot GetHealth()
    {
        lock (_sync)
            return new HealthSnapshot(_status, _last_success, _consecutive_failures, _last_error);
    }

    public InduLinkDiagnosticSnapshot GetSnapshot(string device_id, ProtocolKind kind, int waiting)
    {
        // 总数由同一时刻的两个计数推导，不会读到更新一半的操作。
        lock (_sync)
        {
            return new InduLinkDiagnosticSnapshot(
                device_id, kind, _successes + _failures, _successes, _failures, _timeouts,
                _consecutive_failures, _elapsed_ms, _category, _last_error, _last_operation,
                _port_failures, _response_timeouts, _frame_errors)
            {
                MostRecentFailure = _most_recent_failure,
                WaitingOperations = waiting,
                QueueTimeoutCount = _queue_timeouts
            };
        }
    }

    private static bool IsTimeoutFailure(Exception error)
    {
        while (error != null)
        {
            if (error is InduLinkTimeoutException or TimeoutException) return true;
            error = error.InnerException;
        }
        return false;
    }

    private static InduLinkFailureCategory ClassifyFailure(Exception error)
    {
        while (error != null)
        {
            if (error is InduLinkTimeoutException or TimeoutException)
                return InduLinkFailureCategory.Timeout;
            if (error is InduLinkAddressParseException) return InduLinkFailureCategory.Address;
            if (error is InduLinkDataConversionException)
                return InduLinkFailureCategory.DataConversion;
            if (error is InduLinkProtocolException) return InduLinkFailureCategory.Protocol;
            if (error is InduLinkConnectionException or InduLinkWriteUncertainException
                or System.IO.IOException or System.Net.Sockets.SocketException)
                return InduLinkFailureCategory.Connection;
            error = error.InnerException;
        }
        return InduLinkFailureCategory.Unknown;
    }
}
