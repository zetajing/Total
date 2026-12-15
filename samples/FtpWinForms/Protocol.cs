using InduLink.FileTransfer.Ftp;

namespace ProtocolSample;

public partial class MainForm
{
    private void ConfigureProtocol()
    {
        title_label.Text = "FTP / FTPS";
        host_label.Text = "服务器地址";
        number_label.Text = "端口";
        number_box.Value = 21;
        address_label.Text = "远程目录";
        address_box.Text = "/";
        hint_label.Text = "显式 FTPS，只列目录。账号和密码从 FTP_USERNAME、FTP_PASSWORD 读取。";
    }

    private async Task RunProtocolAsync(string host, string address, CancellationToken token)
    {
        int port = (int)number_box.Value;
        var options = new FtpClientOptions
        {
            Host = host,
            Port = port,
            Username = Environment.GetEnvironmentVariable("FTP_USERNAME") ?? "anonymous",
            Password = Environment.GetEnvironmentVariable("FTP_PASSWORD") ?? "anonymous@"
        };
        using var client = new FtpFileClient(options);
        await client.ConnectAsync(token);
        var items = await client.ListDirectoryAsync(address, token);
        var names = new List<string>();
        foreach (var item in items) names.Add(item.Name);
        ShowResult(items.Count == 0 ? "空目录" : string.Join(Environment.NewLine, names));
    }
}
