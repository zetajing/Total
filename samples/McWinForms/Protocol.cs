using InduLink.Protocols.Mc;
using InduLink.Runtime;

namespace ProtocolSample;

public partial class MainForm
{
    private void ConfigureProtocol()
    {
        title_label.Text = "三菱 MC 3E";
        host_label.Text = "PLC 地址";
        number_label.Text = "端口";
        number_box.Value = 5000;
        address_label.Text = "数据寄存器";
        address_box.Text = "D100";
        hint_label.Text = "按有符号 16 位整数读取。请核对 PLC 的 MC 3E 端口。";
    }

    private async Task RunProtocolAsync(string host, string address, CancellationToken token)
    {
        int port = (int)number_box.Value;
        await using var client = MitsubishiMcClient.Create(host, port);
        await client.ConnectAsync(token);
        status_label.Text = "已连接，等待读取…";

        // 每次等待上一次读取结束，避免慢设备堆积请求。
        while (!token.IsCancellationRequested)
        {
            var value = await client.ReadInt16Async(address, token);
            ShowResult(value.ToString());
            await Task.Delay(POLL_MS, token);
        }
    }
}
