using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace InduLink.Cli
{
    internal static class Program
    {
        public static async Task<int> Main(string[] args)
        {
            // 控制台统一使用无 BOM 的 UTF-8，避免中文设备名和点位名乱码。
            Console.OutputEncoding = new UTF8Encoding(false);
            using var cancellation = new CancellationTokenSource();
            ConsoleCancelEventHandler handler = (sender, event_args) =>
            {
                // 第一次 Ctrl+C 只请求取消，确保宿主有机会停止并释放连接。
                event_args.Cancel = true;
                cancellation.Cancel();
            };
            Console.CancelKeyPress += handler;
            try
            {
                return await InduLinkCli.RunAsync(args, Console.Out, Console.Error, cancellation.Token)
                    .ConfigureAwait(false);
            }
            finally
            {
                Console.CancelKeyPress -= handler;
            }
        }
    }
}
