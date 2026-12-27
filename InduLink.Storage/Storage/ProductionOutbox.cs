using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace InduLink.Storage;

/// <summary>接收方按业务编号去重，仅在事务提交或确认已提交后返回成功。</summary>
public interface IProductionSink
{
    Task SaveOnceAsync(
        string event_id, IReadOnlyList<InduLinkDataRecord> records, CancellationToken token);
}

/// <summary>一个目录对应一个业务接收端。每次派送只尝试一次，失败保留原始记录。</summary>
public sealed class ProductionOutbox
{
    private const string EXTENSION = ".pending";
    private const string LOCK_FILE = ".delivery.lock";
    private readonly string _directory;

    private sealed record Batch(string EventId, InduLinkDataRecord[] Records);

    public ProductionOutbox(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = Directory.CreateDirectory(directory).FullName;
    }

    public void Enqueue(string event_id, params InduLinkDataRecord[] records)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(event_id);
        ArgumentNullException.ThrowIfNull(records);
        if (records.Length == 0 || Array.Exists(records, record => record == null))
            throw new ArgumentException("生产记录不能为空。", nameof(records));

        var path = GetPath(event_id);
        var payload = JsonSerializer.SerializeToUtf8Bytes(new Batch(event_id, records));
        PublishBatch(path, payload);
    }

    private void PublishBatch(string path, byte[] payload)
    {
        var temporary = Path.Combine(_directory, Path.GetRandomFileName());
        var has_created = false;
        try
        {
            // 先刷盘再发布，消费者不会读取到只写了一半的 JSON。
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            {
                has_created = true;
                WriteCheckedBatch(stream, payload);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path);
        }
        catch (IOException) when (File.Exists(path))
        {
            // 同一编号不能覆盖另一份生产结果。
            var existing = ReadCheckedPayload(File.ReadAllBytes(path), path);
            if (!payload.AsSpan().SequenceEqual(existing))
                throw new InvalidOperationException("同一业务编号已存在不同的待提交数据。");
        }
        finally
        {
            if (has_created) File.Delete(temporary);
        }
    }

    private const string BATCH_KEY = "Batch";
    private const string HASH_KEY = "Sha256";

    private static void WriteCheckedBatch(Stream stream, byte[] payload)
    {
        // 校验原始字节，避免升级后字段顺序或默认值变化导致误报。
        using var writer = new Utf8JsonWriter(stream);
        writer.WriteStartObject();
        writer.WritePropertyName(BATCH_KEY);
        writer.WriteRawValue(payload, skipInputValidation: true);
        writer.WriteString(HASH_KEY, Convert.ToHexString(SHA256.HashData(payload)));
        writer.WriteEndObject();
        writer.Flush();
    }

    private static byte[] ReadCheckedPayload(byte[] file, string path)
    {
        var root = JsonSerializer.Deserialize<JsonElement>(file);
        if (root.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("生产记录格式错误，已保留原文件。");

        // 旧版直接写入批次，升级后仍需处理尚未确认的记录。
        if (!root.TryGetProperty(BATCH_KEY, out var batch) &&
            !root.TryGetProperty(HASH_KEY, out _))
            return file;

        if (batch.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty(HASH_KEY, out var hash) || hash.ValueKind != JsonValueKind.String)
            throw new InvalidDataException("生产记录缺少批次或校验值，已保留原文件。");

        var payload = Encoding.UTF8.GetBytes(batch.GetRawText());
        var actual = Convert.ToHexString(SHA256.HashData(payload));
        if (actual != hash.GetString())
            throw new InvalidDataException($"生产记录校验失败，已保留文件 {Path.GetFileName(path)}。");
        return payload;
    }

    public async Task<int> DeliverPendingAsync(
        IProductionSink sink, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(sink);
        token.ThrowIfCancellationRequested();
        var lock_path = Path.Combine(_directory, LOCK_FILE);
        // 文件独占跨实例生效，异常退出后操作系统会释放锁。
        using var lease = File.Open(lock_path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        var delivered = 0;
        foreach (var path in Directory.EnumerateFiles(_directory, "*" + EXTENSION))
        {
            token.ThrowIfCancellationRequested();
            var payload = await File.ReadAllBytesAsync(path, token).ConfigureAwait(false);
            var batch = JsonSerializer.Deserialize<Batch>(ReadCheckedPayload(payload, path));
            if (batch == null || string.IsNullOrWhiteSpace(batch.EventId) ||
                batch.Records is not { Length: > 0 } || GetPath(batch.EventId) != path ||
                Array.Exists(batch.Records, record => record == null))
                throw new InvalidDataException("生产记录或编号无效，已保留原文件。");

            // 确认后才删除。提交后断网时由接收端使用同一编号识别重复请求。
            var write = sink.SaveOnceAsync(batch.EventId, batch.Records, token);
            await write.ConfigureAwait(false);
            File.Delete(path);
            delivered++;
        }
        return delivered;
    }

    /// <summary>由宿主等待并取消。仅对业务明确允许的临时故障退避重试。</summary>
    public async Task RunDeliveryAsync(
        IProductionSink sink, TimeSpan interval, Func<Exception, bool> can_retry,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(sink);
        ArgumentNullException.ThrowIfNull(can_retry);
        const int MAX_MULTIPLIER = 16;
        const int BACKOFF_FACTOR = 2;
        if (interval < TimeSpan.FromMilliseconds(1) ||
            interval.TotalMilliseconds > int.MaxValue / MAX_MULTIPLIER)
            throw new ArgumentOutOfRangeException(nameof(interval));

        var multiplier = 1;
        while (true)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                await DeliverPendingAsync(sink, token).ConfigureAwait(false);
                multiplier = 1;
            }
            catch (Exception error) when (error is not (
                InvalidDataException or JsonException or OperationCanceledException))
            {
                token.ThrowIfCancellationRequested();
                if (!can_retry(error)) throw;

                // 故障期间限制请求频率，等待时不持有派送文件锁。
                await Task.Delay(interval * multiplier, token).ConfigureAwait(false);
                multiplier = Math.Min(MAX_MULTIPLIER, multiplier * BACKOFF_FACTOR);
                continue;
            }

            await Task.Delay(interval, token).ConfigureAwait(false);
        }
    }

    private string GetPath(string event_id)
    {
        // 条码可能包含斜杠等路径字符，文件名不直接使用业务输入。
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(event_id));
        return Path.Combine(_directory, Convert.ToHexString(hash) + EXTENSION);
    }
}
