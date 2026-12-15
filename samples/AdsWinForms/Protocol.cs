using InduLink.Protocols.Ads;
using InduLink.Runtime;

namespace ProtocolSample;

public partial class MainForm
{
    private void ConfigureProtocol()
    {
        title_label.Text = "TwinCAT ADS";
        host_label.Text = "AMS Net ID";
        number_label.Text = "AMS 端口";
        number_box.Value = 851;
        address_label.Text = "DINT 符号";
        address_box.Text = "MAIN.nCount";
        hint_label.Text = "输入目标 AMS Net ID，例如 192.168.1.20.1.1。请先配置 ADS 路由。";
    }

    private async Task RunProtocolAsync(string host, string address, CancellationToken token)
    {
        int port = (int)number_box.Value;
        await using var client = AdsClient.Create(host, port);
        await client.ConnectAsync(token);
        status_label.Text = "已连接，等待读取…";

        // 每次等待上一次读取结束，避免慢设备堆积请求。
        while (!token.IsCancellationRequested)
        {
            var value = await client.ReadInt32Async(address, token);
            ShowResult(value.ToString());
            await Task.Delay(POLL_MS, token);
        }
    }
}
