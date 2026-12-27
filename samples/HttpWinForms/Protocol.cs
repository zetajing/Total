using System.Net.Http;
using InduLink.Web.Http;

namespace ProtocolSample;

public partial class MainForm
{
    private void ConfigureProtocol()
    {
        title_label.Text = "HTTP / HTTPS";
        host_label.Text = "完整 URL";
        number_label.Visible = false;
        number_box.Visible = false;
        address_label.Visible = false;
        address_box.Visible = false;
        hint_label.Text = "发送一次 GET，显示状态码和响应正文。请使用已授权的查询接口。";
    }

    private async Task RunProtocolAsync(string host, string address, CancellationToken token)
    {
        var uri = new Uri(host);
        using var client = new HttpApiClient();
        var request = new HttpApiRequest(HttpMethod.Get, uri);
        var response = await client.SendAsync(request, token);
        ShowResult($"HTTP {(int)response.StatusCode}\r\n{response.ReadText()}");
    }
}
