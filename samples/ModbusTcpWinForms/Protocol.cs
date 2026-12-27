using InduLink.Protocols.Modbus;
using InduLink.Runtime;

namespace ProtocolSample;

public partial class MainForm
{
    private void ConfigureProtocol()
    {
        title_label.Text = "Modbus TCP";
        host_label.Text = "PLC 地址";
        number_label.Text = "端口";
        number_box.Value = 502;
        address_label.Text = "保持寄存器";
        address_box.Text = "HR0";
        hint_label.Text = "站号 1，读取 UINT16。地址按零基偏移填写。";
    }

    private async Task RunProtocolAsync(string host, string address, CancellationToken token)
    {
        int port = (int)number_box.Value;
        await using var client = ModbusTcpClient.Create(
            host, port: port, deviceProfile: ModbusDeviceProfiles.Generic);
        await client.ConnectAsync(token);
        status_label.Text = "已连接，等待读取…";

        // 每次等待上一次读取结束，避免慢设备堆积请求。
        while (!token.IsCancellationRequested)
        {
            var value = await client.ReadUInt16Async(address, token);
            ShowResult(value.ToString());
            await Task.Delay(POLL_MS, token);
        }
    }
}
