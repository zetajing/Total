using InduLink.Mes;

namespace ProtocolSample;

public partial class MainForm
{
    private void ConfigureProtocol()
    {
        title_label.Text = "MES JSON · 本机测试";
        host_label.Text = "本机端口";
        number_label.Visible = false;
        number_box.Visible = false;
        address_label.Text = "相对路径";
        address_box.Text = "echo";
        hint_label.Text = "只向 127.0.0.1 的测试接口 POST 空 JSON，不接入任何生产业务。";
    }

    private async Task RunProtocolAsync(string host, string address, CancellationToken token)
    {
        if (!ushort.TryParse(host, out var local_port) || local_port == 0)
            throw new ArgumentException("请输入有效的本机测试端口。");

        // 生产接口的字段和幂等规则由具体项目定义，示例仅验证本机 JSON 往返。
        var options = new MesHttpClientOptions
        {
            BaseUrl = $"http://127.0.0.1:{local_port}/",
            MaxRetries = 0
        };
        using var client = new MesHttpClient(options);
        var response = await client.SendJsonAsync(address, "{}", token);
        ShowResult($"HTTP {response.StatusCode}\r\n{response.Body}");
    }
}
