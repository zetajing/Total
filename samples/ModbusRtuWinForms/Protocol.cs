using InduLink.Protocols.Modbus;
using InduLink.Runtime;

namespace ProtocolSample;

public partial class MainForm
{
    private void ConfigureProtocol()
    {
        title_label.Text = "Modbus RTU";
        host_label.Text = "串口名称";
        number_label.Text = "站号";
        number_box.Value = 1;
        number_box.Maximum = 247;
        address_label.Text = "保持寄存器";
        address_box.Text = "HR0";
        hint_label.Text = "示例 COM3，9600 波特，8 位数据、偶校验、1 位停止。读取 UINT16。";
    }

    private async Task RunProtocolAsync(string host, string address, CancellationToken token)
    {
        int station = (int)number_box.Value;
        await using var client = ModbusRtuClient.Create(host, slaveId: (byte)station);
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
