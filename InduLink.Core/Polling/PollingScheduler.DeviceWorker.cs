using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Diagnostics;

namespace InduLink.Runtime.Polling
{
    /// <summary>
    /// 按设备合并轮询的调度器。同一客户端仅运行一个后台循环，多个订阅到期时会合并重复点位，
    /// 减少重复请求，并使用固定节拍推进下一次轮询时间，避免“读取耗时 + Interval”造成累计漂移。
    /// </summary>
    public sealed partial class PollingScheduler : IPollingScheduler
    {
        private sealed class DeviceWorker : IDisposable, IAsyncDisposable
        {
            private const int StateActive = 0;
            private const int StateStopping = 1;
            private const int StateStopped = 2;

            private static readonly AsyncLocal<DeviceWorker> CurrentWorker = new AsyncLocal<DeviceWorker>();
            [ThreadStatic]
            private static DeviceWorker _dispatchingWorker;

            private readonly string _deviceId;
            private IInduLinkClient _client;
            private IBatchOperationPlanner _planner;
            private readonly ProtocolCapabilities _capabilities;
            private readonly IInduLinkLogger _logger;
            private readonly Action<string, DeviceWorker> _onStopped;
            private readonly ConcurrentDictionary<string, SubscriptionRegistration> _registrations =
                new ConcurrentDictionary<string, SubscriptionRegistration>(StringComparer.OrdinalIgnoreCase);
            private readonly CancellationTokenSource _cts = new CancellationTokenSource();
            private readonly SemaphoreSlim _wakeSignal = new SemaphoreSlim(0, 1);
            private readonly object _lifecycleSync = new object();
            private readonly Task _loopTask;
            private readonly TimeProvider _clock;
            private volatile SubscriptionRegistration[] _snapshot = Array.Empty<SubscriptionRegistration>();
            // 仅由单个设备循环使用，不向客户端或回调暴露可复用集合。
            private readonly HashSet<RequestKey> _uniqueRequests = new();
            private readonly Dictionary<RequestKey, DataValue> _readResults = new();
            private int _state;
            private int _resourcesDisposed;

            public DeviceWorker(
                IInduLinkClient client,
                ProtocolCapabilities capabilities,
                IInduLinkLogger logger,
                Action<string, DeviceWorker> onStopped,
                TimeProvider clock)
            {
                _clock = clock;
                _client = client;
                _deviceId = client.DeviceId;
                _planner = client as IBatchOperationPlanner;
                _capabilities = capabilities ?? ProtocolCapabilities.ForProtocol(client.Kind);
                _logger = logger;
                _onStopped = onStopped;
                _loopTask = Task.Run(LoopAsync);
            }

            public bool TryAdd(IInduLinkClient client, SubscriptionRegistration registration)
            {
                lock (_lifecycleSync)
                {
                    if (_state != StateActive)
                        return false;

                    if (!ReferenceEquals(_client, client))
                        throw new InvalidOperationException(
                            string.Format(
                                "Device '{0}' already has an active polling worker for a different client instance.",
                                client.DeviceId));

                    if (!_registrations.TryAdd(registration.Request.SubscriptionKey, registration))
                        throw new InvalidOperationException("Subscription is already registered on this device worker.");

                    _snapshot = _registrations.Values.ToArray();
                    SignalWakeNoLock();
                    return true;
                }
            }

            public bool IsStopped
            {
                get
                {
                    lock (_lifecycleSync)
                        return _state == StateStopped;
                }
            }

            public void Remove(string subscriptionId)
            {
                lock (_lifecycleSync)
                {
                    if (_state != StateActive)
                        return;

                    SubscriptionRegistration ignored;
                    _registrations.TryRemove(subscriptionId, out ignored);
                    _snapshot = _registrations.Values.ToArray();
                    if (_registrations.IsEmpty)
                    {
                        _state = StateStopping;
                        CancelNoThrow();
                    }
                    else
                    {
                        SignalWakeNoLock();
                    }
                }
            }

            private async Task LoopAsync()
            {
                CurrentWorker.Value = this;
                var start = _clock.GetTimestamp();
                var due = new List<SubscriptionRegistration>();
                try
                {
                    while (!_cts.IsCancellationRequested)
                    {
                        var snapshot = _snapshot;
                        if (snapshot.Length == 0)
                        {
                            await WaitForWakeAsync(Timeout.InfiniteTimeSpan).ConfigureAwait(false);
                            continue;
                        }

                        // 以单调时间计算间隔，系统校时只影响上报的 UTC 时间。
                        var now = _clock.GetElapsedTime(start).Ticks;
                        long next = long.MaxValue;
                        due.Clear();
                        foreach (var item in snapshot)
                        {
                            if (item.NextDueTicks <= now) due.Add(item);
                            else next = Math.Min(next, item.NextDueTicks);
                        }
                        if (due.Count == 0)
                        {
                            var delay = TimeSpan.FromTicks(Math.Min(next - now, TimeSpan.TicksPerDay));
                            await WaitForWakeAsync(delay).ConfigureAwait(false);
                            continue;
                        }

                        await PollDueSubscriptionsAsync(due, _clock.GetUtcNow()).ConfigureAwait(false);
                        foreach (var registration in due)
                            registration.AdvanceSchedule(now);
                    }
                }
                catch (OperationCanceledException)
                {
                }
                catch (ObjectDisposedException) when (_cts.IsCancellationRequested)
                {
                }
                catch (Exception ex)
                {
                    _logger.Error("Device polling worker terminated unexpectedly | Device=" + _deviceId, ex);
                }
                finally
                {
                    lock (_lifecycleSync)
                    {
                        _state = StateStopped;
                        _client = null;
                        _planner = null;
                    }

                    try
                    {
                        if (_onStopped != null)
                            _onStopped(_deviceId, this);
                    }
                    finally
                    {
                        CurrentWorker.Value = null;
                        DisposeResources();
                    }
                }
            }

            private async Task PollDueSubscriptionsAsync(
                List<SubscriptionRegistration> due,
                DateTimeOffset now)
            {
                var mergedRequests = new List<ReadRequest>();
                _uniqueRequests.Clear();
                foreach (var registration in due)
                {
                    foreach (var request in registration.Request.Items)
                    {
                        if (_uniqueRequests.Add(new RequestKey(request)))
                            mergedRequests.Add(request);
                    }
                }

                if (mergedRequests.Count == 0)
                    return;

                var valuesByKey = await ExecutePollingReadsAsync(mergedRequests)
                    .ConfigureAwait(false);
                _cts.Token.ThrowIfCancellationRequested();

                foreach (var registration in due)
                {
                    _cts.Token.ThrowIfCancellationRequested();
                    DispatchResult(registration, valuesByKey, now);
                }
                // 长周期订阅在下次采集前不持有上一批原始数据。
                valuesByKey.Clear();
            }

            private void DispatchResult(
                SubscriptionRegistration registration,
                IReadOnlyDictionary<RequestKey, DataValue> results,
                DateTimeOffset timestamp)
            {
                var handler = registration.Handler;
                if (handler == null) return;
                var values = new List<DataValue>(registration.Request.Items.Count);
                foreach (var request in registration.Request.Items)
                {
                    if (!results.TryGetValue(new RequestKey(request), out var value))
                    {
                        value = new DataValue(request.Address, request.DataType, null, null,
                            QualityStatus.Bad, DateTimeOffset.UtcNow,
                            "Polling batch result did not contain the requested item.");
                    }
                    values.Add(value);
                }
                if (!registration.ShouldReport(values)) return;

                // 读操作期间同名订阅可能被替换，即使复用请求对象也必须核对注册实例。
                var key = registration.Request.SubscriptionKey;
                if (!_registrations.TryGetValue(key, out var current) ||
                    !ReferenceEquals(current, registration)) return;
                var client = _client;
                if (client == null) throw new OperationCanceledException(_cts.Token);
                var previous = _dispatchingWorker;
                _dispatchingWorker = this;
                try { handler(client, new SubscriptionEvent(key, values, timestamp)); }
                catch (Exception error)
                {
                    _logger.Error("Subscription handler failed | Key=" + key, error);
                }
                finally { _dispatchingWorker = previous; }
            }

            private async Task<Dictionary<RequestKey, DataValue>> ExecutePollingReadsAsync(
                IReadOnlyList<ReadRequest> mergedRequests)
            {
                var valuesByKey = _readResults;
                var batches = CreatePollingReadBatches(mergedRequests);

                for (var i = 0; i < batches.Count; i++)
                {
                    var batch = batches[i];
                    if (batch.Count == 0) continue;

                    try
                    {
                        var client = _client;
                        if (client == null)
                            throw new OperationCanceledException(_cts.Token);
                        var result = await client.ReadManyAsync(batch, _cts.Token).ConfigureAwait(false);
                        MapBatchResults(batch, result, valuesByKey);
                    }
                    catch (OperationCanceledException) when (_cts.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        _logger.Error(
                            string.Format(
                                CultureInfo.InvariantCulture,
                                "Polling read batch failed | Device={0} | Protocol={1} | Batch={2}/{3} | Requests={4}",
                                _deviceId,
                                _capabilities.DisplayName,
                                i + 1,
                                batches.Count,
                                batch.Count),
                            ex);
                        MapFailedBatch(batch, valuesByKey, ex.Message);
                    }
                }

                return valuesByKey;
            }

            private IReadOnlyList<IReadOnlyList<ReadRequest>> CreatePollingReadBatches(IReadOnlyList<ReadRequest> mergedRequests)
            {
                if (_planner != null)
                {
                    try
                    {
                        var options = new BatchReadOptions(
                            maxItemsPerBatch: _capabilities.MaxReadItems,
                            maxAddressSpan: _capabilities.MaxAddressSpan,
                            maxPduBytes: _capabilities.MaxPduBytes > 0 ? (int?)_capabilities.MaxPduBytes : null);
                        var plan = _planner.PlanRead(mergedRequests, options, _capabilities);
                        var planned = ExtractReadBatches(plan);
                        if (planned.Count > 0)
                        {
                            if (_logger.IsTraceEnabled)
                            {
                                _logger.Trace(
                                    string.Format(
                                        CultureInfo.InvariantCulture,
                                        "Polling batch plan | Device={0} | Protocol={1} | Planner={2} | OriginalRequests={3} | PlannedBatches={4} | SavedCalls={5}",
                                        _deviceId,
                                        _capabilities.DisplayName,
                                        _planner.GetType().Name,
                                        plan.OriginalRequestCount,
                                        plan.PlannedRequestCount,
                                        plan.SavedRequestCount));
                            }

                            return planned;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.Error(
                            string.Format(
                                CultureInfo.InvariantCulture,
                                "Polling batch planner failed; using fallback split | Device={0} | Protocol={1}",
                                _deviceId,
                                _capabilities.DisplayName),
                            ex);
                    }
                }

                return CreateFallbackReadBatches(mergedRequests);
            }

            private IReadOnlyList<IReadOnlyList<ReadRequest>> ExtractReadBatches(BatchSplitPlan plan)
            {
                var batches = new List<IReadOnlyList<ReadRequest>>();
                if (plan == null || plan.Groups == null || plan.Groups.Count == 0)
                    return batches;

                foreach (var group in plan.Groups.OrderBy(item => item.Sequence))
                {
                    if (group.ReadRequests == null || group.ReadRequests.Count == 0)
                        continue;
                    batches.Add(group.ReadRequests.ToList());
                }
                return batches;
            }

            private IReadOnlyList<IReadOnlyList<ReadRequest>> CreateFallbackReadBatches(IReadOnlyList<ReadRequest> mergedRequests)
            {
                var maxItems = Math.Max(1, _capabilities.MaxReadItems);
                var batches = new List<IReadOnlyList<ReadRequest>>();

                if (mergedRequests.Count <= maxItems)
                {
                    batches.Add(mergedRequests);
                    return batches;
                }

                _logger.Warn(
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "Polling read split by capability | Device={0} | Protocol={1} | Requests={2} | MaxReadItems={3}",
                        _deviceId,
                        _capabilities.DisplayName,
                        mergedRequests.Count,
                        maxItems));

                for (var offset = 0; offset < mergedRequests.Count; offset += maxItems)
                {
                    batches.Add(mergedRequests.Skip(offset).Take(maxItems).ToList());
                }

                return batches;
            }

            private static void MapBatchResults(
                IReadOnlyList<ReadRequest> batch,
                BatchReadResult result,
                IDictionary<RequestKey, DataValue> valuesByKey)
            {
                var values = result == null || result.Values == null ? new DataValue[0] : result.Values;
                for (var i = 0; i < batch.Count; i++)
                {
                    var request = batch[i];
                    valuesByKey[new RequestKey(request)] = i < values.Count
                        ? values[i]
                        : new DataValue(
                            request.Address,
                            request.DataType,
                            null,
                            null,
                            QualityStatus.Bad,
                            DateTimeOffset.UtcNow,
                            "Polling batch returned fewer values than requested.");
                }
            }

            private static void MapFailedBatch(
                IReadOnlyList<ReadRequest> batch,
                IDictionary<RequestKey, DataValue> valuesByKey,
                string error)
            {
                foreach (var request in batch)
                {
                    valuesByKey[new RequestKey(request)] = new DataValue(
                        request.Address,
                        request.DataType,
                        null,
                        null,
                        QualityStatus.Bad,
                        DateTimeOffset.UtcNow,
                        error);
                }
            }

            private async Task WaitForWakeAsync(TimeSpan delay)
            {
                if (delay != Timeout.InfiniteTimeSpan && delay <= TimeSpan.Zero)
                    return;

                // The timed semaphore wait removes itself when the timeout wins. Using
                // Task.WhenAny with a separate WaitAsync leaves a losing waiter behind,
                // and that stale waiter can consume a later subscription wake-up.
                await _wakeSignal.WaitAsync(delay, _cts.Token).ConfigureAwait(false);
            }

            private void SignalWakeNoLock()
            {
                try
                {
                    if (_wakeSignal.CurrentCount == 0)
                        _wakeSignal.Release();
                }
                catch (ObjectDisposedException)
                {
                }
                catch (SemaphoreFullException)
                {
                }
            }

            private void CancelNoThrow()
            {
                try
                {
                    _cts.Cancel();
                }
                catch (Exception ex)
                {
                    _logger.Error("Polling worker cancellation callback failed | Device=" + _deviceId, ex);
                }
            }

            internal void BeginStop()
            {
                lock (_lifecycleSync)
                {
                    if (_state != StateActive)
                        return;

                    _state = StateStopping;
                    CancelNoThrow();
                }
            }

            private void DisposeResources()
            {
                if (Interlocked.Exchange(ref _resourcesDisposed, 1) != 0)
                    return;

                _wakeSignal.Dispose();
                _cts.Dispose();
            }

            public void Dispose()
            {
                DisposeAsync().AsTask().GetAwaiter().GetResult();
            }

            public async ValueTask DisposeAsync()
            {
                BeginStop();

                // A handler may synchronously dispose its scheduler. Waiting for this
                // worker from its own callback would deadlock; LoopAsync owns cleanup.
                // A callback can complete a TaskCompletionSource whose continuation runs
                // inline with a clean ExecutionContext. AsyncLocal is hidden in that case,
                // but the continuation is still physically blocking this dispatch thread.
                if (ReferenceEquals(CurrentWorker.Value, this) || ReferenceEquals(_dispatchingWorker, this))
                    return;

                await _loopTask.ConfigureAwait(false);
                DisposeResources();
            }
        }
    }
}
