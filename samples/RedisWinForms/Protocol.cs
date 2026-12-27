using InduLink.Protocols.Redis;
using InduLink.Runtime;

namespace ProtocolSample;

public partial class MainForm
{
    private void ConfigureProtocol()
    {
        title_label.Text = "Redis";
        host_label.Text = "Redis 主机";
        number_label.Text = "端口";
        number_box.Value = 6379;
        address_label.Text = "文本键";
        address_box.Text = "demo:status";
        hint_label.Text = "仅供隔离测试网络，明文连接数据库 0。读取文本值。";
    }

    private async Task RunProtocolAsync(string host, string address, CancellationToken token)
    {
        int port = (int)number_box.Value;
        await using var client = new RedisClient(new RedisClientOptions
        {
            DeviceId = "sample-redis",
            Host = host,
            Port = port,
            Database = 0,
            Ssl = false
        });
        await client.ConnectAsync(token);
        status_label.Text = "已连接，等待读取…";

        // 每次等待上一次读取结束，避免慢设备堆积请求。
        const ushort TEXT_LENGTH = 80;
        while (!token.IsCancellationRequested)
        {
            var value = await client.ReadStringAsync(address, TEXT_LENGTH, token);
            ShowResult(value.ToString());
            await Task.Delay(POLL_MS, token);
        }
    }
}
