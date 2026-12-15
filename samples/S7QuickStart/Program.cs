using System;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Protocols.S7;
using InduLink.Runtime;

const int ARGUMENT_COUNT = 3;
const string S7_1200 = "1200";
const string S7_1500 = "1500";
const int POLL_INTERVAL_MS = 1000;

// 不设置默认目标，避免第一次调试就连接到现场设备。
if (args.Length != ARGUMENT_COUNT || args[0] is not (S7_1200 or S7_1500))
{
    Console.Error.WriteLine("用法：S7QuickStart <1200|1500> <PLC地址> <REAL地址>");
    return 1;
}

var model = args[0];
var host = args[1];
var address = args[2];
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += CancelPolling;

try
{
    await using var plc = model == S7_1200
        ? SiemensS7Client.Create1200(host)
        : SiemensS7Client.Create1500(host);

    await plc.ConnectAsync(stop.Token);
    Console.WriteLine($"已连接 {plc.DeviceId}，按 Ctrl+C 停止读取。");

    await ReadPeriodicallyAsync(plc, address, stop.Token);
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    Console.WriteLine("已停止采集。");
}
catch (Exception error)
{
    // 读取失败就结束，避免将上一轮的值当作实时结果。
    Console.Error.WriteLine($"{host}  {address}  {error.Message}");
    return 1;
}
finally
{
    Console.CancelKeyPress -= CancelPolling;
}
return 0;

static async Task ReadPeriodicallyAsync(
    SiemensS7Client client, string real_address, CancellationToken token)
{
    // 等上一次读取结束再计时，慢响应时不会堆积下一轮请求。
    while (!token.IsCancellationRequested)
    {
        float value = await client.ReadFloatAsync(real_address, token);
        Console.WriteLine($"{DateTime.Now:HH:mm:ss}  {real_address} = {value}");
        await Task.Delay(POLL_INTERVAL_MS, token);
    }
}

void CancelPolling(object sender, ConsoleCancelEventArgs cancel_event)
{
    cancel_event.Cancel = true;
    stop.Cancel();
}
