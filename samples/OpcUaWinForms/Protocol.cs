using InduLink.Protocols.OpcUa;
using InduLink.Runtime;

namespace ProtocolSample;

public partial class MainForm
{
    private void ConfigureProtocol()
    {
        title_label.Text = "OPC UA";
        host_label.Text = "终结点 URL";
        number_label.Visible = false;
        number_box.Visible = false;
        address_label.Text = "Float 节点";
        address_box.Text = "ns=2;s=Demo/Temperature";
        hint_label.Text = "填写完整 opc.tcp:// 地址。使用安全连接，请预先配置信任证书。";
    }

    private async Task RunProtocolAsync(string host, string address, CancellationToken token)
    {
        await using var client = new OpcUaClient(new OpcUaClientOptions
        {
            DeviceId = "sample-opcua",
            EndpointUrl = host,
            UseSecurity = true,
            AutoAcceptUntrustedCertificates = false,
            Username = Environment.GetEnvironmentVariable("OPCUA_USERNAME"),
            Password = Environment.GetEnvironmentVariable("OPCUA_PASSWORD")
        });
        await client.ConnectAsync(token);
        status_label.Text = "已连接，等待读取…";

        // 每次等待上一次读取结束，避免慢设备堆积请求。
        while (!token.IsCancellationRequested)
        {
            var value = await client.ReadFloatAsync(address, token);
            ShowResult(value.ToString());
            await Task.Delay(POLL_MS, token);
        }
    }
}
