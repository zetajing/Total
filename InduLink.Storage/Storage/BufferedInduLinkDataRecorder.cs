using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Diagnostics;

namespace InduLink.Storage
{
    public sealed class BufferedDataRecorderOptions
    {
        /// <summary>
        /// 单次调用存储写入的最大记录数。超过上限的采集批次会按原顺序拆分。
        /// 数值过小会增加事务次数，数值过大会让单次事务持续更久。
        /// </summary>
        public int BatchSize { get; set; } = 100;
        /// <summary>
        /// 内存中最多排队的读取批次数。
        /// 使用上限可以防止数据库长期不可用时队列无限增长，最终耗尽上位机内存。
        /// </summary>
        public int QueueCapacity { get; set; } = 1000;
        /// <summary>等待写入的记录总数上限，包括已拆分批次的剩余部分，不含正在写入的记录。</summary>
        public int MaxQueuedRecords { get; set; } = 50000;
        /// <summary>
        /// Dispose 等待优雅排空的最长时间。超时后会取消后台写入并丢弃仍在队列中的批次；
        /// 若底层存储不响应取消，资源会在后台任务真正退出后再释放。
        /// </summary>
        public TimeSpan DisposeTimeout { get; set; } = TimeSpan.FromSeconds(5);
    }

    public sealed class BufferedRecorderSnapshot
    {
        public bool IsRunning { get; set; }
        public int QueuedBatchCount { get; set; }
        public int QueuedRecordCount { get; set; }
        public long AcceptedRecordCount { get; set; }
        public long WrittenRecordCount { get; set; }
        public long DroppedRecordCount { get; set; }
        public long UnconfirmedRecordCount { get; set; }
        public long WriteFailureCount { get; set; }
        public DateTimeOffset? LastSuccessfulWrite { get; set; }
        public string LastError { get; set; }
    }

    /// <summary>
    /// 把通信线程产生的读取结果放入有界队列，再由单独后台任务批量写库。
    /// <para>完整数据流如下：</para>
    /// <para>PLC 读取回调 → <see cref="TryRecord"/> 快速入队 → 后台任务合并批次 → 配置的数据库。</para>
    /// <para>
    /// 这种结构叫“生产者/消费者”：通信线程是生产者，数据库线程是消费者。
    /// 数据库变慢或短暂断线时不会阻塞设备通信；队列满时会丢弃最新批次并记录警告，
    /// 以保证实时通信优先于历史数据完整性。
    /// </para>
    /// </summary>
    public sealed class BufferedInduLinkDataRecorder : IDisposable
    {
        private readonly IInduLinkDataStore _store;
        private readonly BufferedDataRecorderOptions _options;
        private readonly int _batchSize;
        private readonly int _maxQueuedRecords;
        private int _queuedRecords;
        private readonly IInduLinkLogger _logger;
        // BlockingCollection 同时提供线程安全队列、容量限制和“完成添加”通知，
        // 很适合 .NET 8 下实现简单可靠的生产者/消费者模型。
        private readonly BlockingCollection<InduLinkDataRecord[]> _queue;

        // 该取消源只属于后台工作任务。正常停止使用 CompleteAdding 排空队列，
        // Dispose 才会取消仍在等待的任务。
        private readonly CancellationTokenSource _stopSource = new CancellationTokenSource();
        private Task _worker;
        private readonly SemaphoreSlim _lifecycleGate = new SemaphoreSlim(1, 1);
        private Task _stopTask;

        // 使用整数配合 Interlocked/Volatile 代替普通 bool，确保多线程能看到一致的启动状态。
        private int _started;
        private long _acceptedRecordCount;
        private long _writtenRecordCount;
        private long _droppedRecordCount;
        private long _writeFailureCount;
        private long _unconfirmed_record_count;
        private long _lastSuccessfulWriteUtcTicks;
        private string _lastError;
        private int _disposed;
        private int _resourcesDisposed;

        /// <summary>
        /// 创建后台记录器，但此时还没有连接数据库或启动后台任务。
        /// 调用方必须继续调用 <see cref="StartAsync"/>。
        /// </summary>
        public BufferedInduLinkDataRecorder(
            IInduLinkDataStore store,
            BufferedDataRecorderOptions options = null,
            IInduLinkLogger logger = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _options = options ?? new BufferedDataRecorderOptions();

            // 配置错误属于编程错误，应在启动前立即报告，而不是让后台线程静默失败。
            if (_options.BatchSize <= 0) throw new ArgumentOutOfRangeException(nameof(options), "BatchSize 必须大于 0。");
            _batchSize = _options.BatchSize;
            _maxQueuedRecords = _options.MaxQueuedRecords;
            if (_maxQueuedRecords <= 0) throw new ArgumentOutOfRangeException(nameof(options), "MaxQueuedRecords 必须大于 0。");
            if (_options.QueueCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(options), "QueueCapacity 必须大于 0。");

            if (_options.DisposeTimeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(options), "DisposeTimeout 必须大于 0。");
            _logger = logger ?? NullInduLinkLogger.Instance;
            _queue = new BlockingCollection<InduLinkDataRecord[]>(_options.QueueCapacity);
        }

        /// <summary>
        /// 检查数据库、创建表并启动后台写入任务。
        /// 只有初始化成功后才启动消费者，避免把数据放入一个永远无法写出的队列。
        /// </summary>
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            if (Volatile.Read(ref _disposed) != 0) throw new ObjectDisposedException(nameof(BufferedInduLinkDataRecorder));
            await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (Volatile.Read(ref _disposed) != 0) throw new ObjectDisposedException(nameof(BufferedInduLinkDataRecorder));
                if (Volatile.Read(ref _started) != 0) return;
                if (_stopTask != null || _queue.IsAddingCompleted)
                    throw new InvalidOperationException("A stopped database recorder cannot be restarted. Create a new recorder instance.");

                await _store.InitializeAsync(cancellationToken).ConfigureAwait(false);
                if (Volatile.Read(ref _disposed) != 0) throw new ObjectDisposedException(nameof(BufferedInduLinkDataRecorder));
                cancellationToken.ThrowIfCancellationRequested();

                // Task.Run 把持续运行的队列消费者放到线程池，不占用 WPF UI 线程。
                _worker = Task.Run(() => ProcessQueueAsync(_stopSource.Token));
                Volatile.Write(ref _started, 1);
                _logger.Info($"记录器启动，容量 {_options.QueueCapacity}，批量 {_options.BatchSize}");
            }
            finally
            {
                _lifecycleGate.Release();
            }
        }

        /// <summary>
        /// 非阻塞地把一批读取结果加入写库队列。
        /// <para>
        /// “非阻塞”是这里最重要的约束：该方法可能直接运行在 PLC 轮询回调中，
        /// 因此不能等待数据库，也不能在队列满时停住通信线程。
        /// </para>
        /// </summary>
        public bool TryRecord(ProtocolKind protocol, string deviceId, IReadOnlyCollection<DataValue> values)
        {
            if (Volatile.Read(ref _disposed) != 0 || Volatile.Read(ref _started) == 0 ||
                _worker is not { IsCompleted: false } || values == null ||
                values.Count == 0 || _queue.IsAddingCompleted)
            {
                return false;
            }

            // 先预留记录名额，避免并发生产者同时越过上限，满载时也不复制大批数据。
            int count = values.Count;
            int queued;
            do
            {
                queued = Volatile.Read(ref _queuedRecords);
                if (count > _maxQueuedRecords - queued) return RejectFullBatch(count);
            }
            while (Interlocked.CompareExchange(ref _queuedRecords, queued + count, queued) != queued);

            bool added = false;
            try
            {
                var records = values.Select(value => InduLinkDataRecord.FromDataValue(protocol, deviceId, value)).ToArray();
                if (records.Length != count) throw new InvalidOperationException("采集集合在入队期间发生变化。");
                try
                {
                    added = _queue.TryAdd(records);
                }
                catch (InvalidOperationException) { return false; } // 停机时可能已关闭队列。
                if (!added) return RejectFullBatch(count);
                Interlocked.Add(ref _acceptedRecordCount, count);
                if (_logger.IsTraceEnabled)
                    _logger.Trace($"DATABASE batch queued | Records={count} | QueuedRecords={Volatile.Read(ref _queuedRecords)}");
                return true;
            }
            finally
            {
                if (!added) Interlocked.Add(ref _queuedRecords, -count);
            }
        }

        private bool RejectFullBatch(int count)
        {
            _logger.Warn("数据库写入队列已满，本批采集数据已丢弃。");
            Interlocked.Add(ref _droppedRecordCount, count);
            return false;
        }

        public BufferedRecorderSnapshot GetSnapshot()
        {
            var ticks = Interlocked.Read(ref _lastSuccessfulWriteUtcTicks);
            return new BufferedRecorderSnapshot {
                IsRunning = Volatile.Read(ref _started) != 0 && _worker is { IsCompleted: false },
                UnconfirmedRecordCount = Interlocked.Read(ref _unconfirmed_record_count),
                QueuedBatchCount = _queue.Count,
                QueuedRecordCount = Volatile.Read(ref _queuedRecords),
                AcceptedRecordCount = Interlocked.Read(ref _acceptedRecordCount), WrittenRecordCount = Interlocked.Read(ref _writtenRecordCount),
                DroppedRecordCount = Interlocked.Read(ref _droppedRecordCount), WriteFailureCount = Interlocked.Read(ref _writeFailureCount),
                LastSuccessfulWrite = ticks == 0 ? (DateTimeOffset?)null : new DateTimeOffset(ticks, TimeSpan.Zero), LastError = Volatile.Read(ref _lastError) };
        }

        /// <summary>
        /// 停止接收新数据，并等待队列中的记录写完。
        /// 这叫“优雅停止”：应用退出时先禁止入队，再把已经采集的数据排空，减少停机丢数。
        /// </summary>
        public async Task StopAsync(CancellationToken cancellationToken)
        {
            Task stopTask;
            await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (_stopTask == null)
                {
                    if (Volatile.Read(ref _started) == 0)
                    {
                        return;
                    }

                    // 取消调用方的等待不会取消实际排空过程；后续 StopAsync 或 Dispose
                    // 仍可取得同一个任务并继续等待，避免队列处于“已停止但无人收尾”的状态。
                    Volatile.Write(ref _started, 0);
                    _queue.CompleteAdding();
                    _stopTask = CompleteStopAsync();
                }
                stopTask = _stopTask;
            }
            finally
            {
                _lifecycleGate.Release();
            }

            var completed = await Task.WhenAny(stopTask, Task.Delay(Timeout.Infinite, cancellationToken)).ConfigureAwait(false);
            if (completed != stopTask) cancellationToken.ThrowIfCancellationRequested();
            await stopTask.ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            // Dispose 不能无限期等待数据库驱动或自定义存储实现。正常情况下先
            // 优雅排空；超时后取消消费者并丢弃尚未开始写入的队列数据。
            Task stopTask = null;
            try
            {
                stopTask = StopAsync(CancellationToken.None);
                if (!stopTask.Wait(_options.DisposeTimeout))
                {
                    _logger.Warn("停止数据库记录器超时，取消后台写入并丢弃未处理队列数据。");
                    try { _stopSource.Cancel(); } catch (ObjectDisposedException) { }
                    DropQueuedRecords();
                }
            }
            catch (Exception ex)
            {
                _logger.Error("停止数据库记录器失败。", ex);
            }

            if (stopTask == null || stopTask.IsCompleted)
            {
                DisposeResources();
            }
            else
            {
                // 自定义存储可能忽略取消。不要在消费者仍运行时释放队列或存储，
                // 让后台任务退出后完成最后的资源回收，避免并发 Dispose 竞态。
                _ = stopTask.ContinueWith(
                    completed =>
                    {
                        if (completed.IsFaulted)
                            _logger.Error("后台数据库记录器最终停止失败。", completed.Exception);
                        DisposeResources();
                    },
                    CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
            }
        }

        private void DropQueuedRecords()
        {
            while (_queue.TryTake(out var records))
            {
                Interlocked.Add(ref _queuedRecords, -records.Length);
                Interlocked.Add(ref _droppedRecordCount, records.Length);
            }
        }

        private void DisposeResources()
        {
            if (Interlocked.Exchange(ref _resourcesDisposed, 1) != 0) return;
            try { _queue.Dispose(); } catch { }
            try { _stopSource.Dispose(); } catch { }
            try { _store.Dispose(); } catch { }
            try { _lifecycleGate.Dispose(); } catch { }
            Interlocked.Exchange(ref _started, 0);
        }

        private async Task CompleteStopAsync()
        {
            if (_worker != null)
            {
                await _worker.ConfigureAwait(false);
            }
            _logger.Info(string.Format(CultureInfo.InvariantCulture, "DATABASE recorder stopped | Accepted={0} | Written={1} | Dropped={2} | Failures={3}", Interlocked.Read(ref _acceptedRecordCount), Interlocked.Read(ref _writtenRecordCount), Interlocked.Read(ref _droppedRecordCount), Interlocked.Read(ref _writeFailureCount)));
        }

        private async Task ProcessQueueAsync(CancellationToken cancellationToken)
        {
            // 复用 List 缓冲区，避免每一轮消费者循环都创建新的可增长集合。
            var batch = new List<InduLinkDataRecord>(_batchSize);
            InduLinkDataRecord[] current = null;
            var offset = 0;
            while (current != null || !_queue.IsCompleted)
            {
                try
                {
                    // 没有数据时 Take 会等待，不会让后台线程空转并持续占用 CPU。
                    current ??= _queue.Take(cancellationToken);
                }
                catch (InvalidOperationException)
                {
                    // CompleteAdding 且队列已空时，Take 会抛出该异常，表示可以正常结束消费者。
                    break;
                }

                batch.Clear();
                // 合并小批次时同样遵守上限，当前采集批次的剩余部分优先于下一批。
                do
                {
                    var count = Math.Min(_batchSize - batch.Count, current.Length - offset);
                    batch.AddRange(current.AsSpan(offset, count));
                    offset += count;
                    if (offset < current.Length) break;
                    current = null;
                    offset = 0;
                }
                while (batch.Count < _batchSize && _queue.TryTake(out current));

                Interlocked.Add(ref _queuedRecords, -batch.Count);
                try
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        Interlocked.Add(ref _droppedRecordCount, batch.Count);
                        cancellationToken.ThrowIfCancellationRequested();
                    }
                    await WriteBatchAsync(batch.ToArray(), cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    if (current != null)
                    {
                        Interlocked.Add(ref _queuedRecords, -(current.Length - offset));
                        Interlocked.Add(ref _droppedRecordCount, current.Length - offset);
                    }
                    throw;
                }
            }
        }

        private async Task WriteBatchAsync(
            IReadOnlyCollection<InduLinkDataRecord> records, CancellationToken token)
        {
            try
            {
                await _store.WriteAsync(records, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                Interlocked.Add(ref _unconfirmed_record_count, records.Count);
                throw;
            }
            catch (Exception ex)
            {
                // 此通道没有业务唯一编号，驱动抛错后不能假设事务未提交。
                Interlocked.Increment(ref _writeFailureCount);
                Interlocked.Add(ref _unconfirmed_record_count, records.Count);
                Volatile.Write(ref _lastError, ex.Message);
                _logger.Error("存储写入结果未确认，本批不会自动重试。", ex);
                return;
            }

            Interlocked.Add(ref _writtenRecordCount, records.Count);
            Interlocked.Exchange(ref _lastSuccessfulWriteUtcTicks, DateTimeOffset.UtcNow.UtcTicks);
            Volatile.Write(ref _lastError, null);
        }
    }
}
