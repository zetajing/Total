using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace InduLink.Cli
{
    /// <summary>命令行入口逻辑，与 Console 解耦以便测试直接捕获输出。</summary>
    public static class InduLinkCli
    {
        public static async Task<int> RunAsync(
            string[] args, TextWriter output, TextWriter error, CancellationToken cancellationToken = default)
        {
            if (output == null) throw new ArgumentNullException(nameof(output));
            if (error == null) throw new ArgumentNullException(nameof(error));
            var wants_json = args != null && args.Any(argument => string.Equals(argument, "--json", StringComparison.OrdinalIgnoreCase));

            CliArguments arguments;
            try
            {
                arguments = CliArguments.Parse(args);
            }
            catch (CliCommandException ex)
            {
                return WriteError(wants_json, false, output, error, ex.Message, 1);
            }

            if (arguments.Command == CliCommandKind.Help)
            {
                await output.WriteLineAsync(CliArguments.HelpText).ConfigureAwait(false);
                return 0;
            }
            if (arguments.Command == CliCommandKind.Version)
            {
                await output.WriteLineAsync("indulink " + GetVersion()).ConfigureAwait(false);
                return 0;
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(arguments.TimeoutSeconds));
            try
            {
                var result = await CliCommands.ExecuteAsync(arguments, error, timeout.Token).ConfigureAwait(false);
                if (arguments.Json)
                {
                    await output.WriteLineAsync(CliJson.Serialize(result.Payload, arguments.Pretty)).ConfigureAwait(false);
                }
                else if (!string.IsNullOrEmpty(result.Text))
                {
                    await output.WriteLineAsync(result.Text).ConfigureAwait(false);
                }
                return result.ExitCode;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return WriteError(arguments.Json, arguments.Pretty, output, error, "操作已取消。", 130);
            }
            catch (OperationCanceledException)
            {
                return WriteError(arguments.Json, arguments.Pretty, output, error,
                    "命令执行超时（" + arguments.TimeoutSeconds + " 秒）。", 1);
            }
            catch (CliCommandException ex)
            {
                return WriteError(arguments.Json, arguments.Pretty, output, error, ex.Message, 1);
            }
            catch (Exception ex)
            {
                return WriteError(arguments.Json, arguments.Pretty, output, error, "命令执行失败：" + ex.Message, 1);
            }
        }

        private static string GetVersion()
        {
            var version = typeof(InduLinkCli).Assembly.GetName().Version;
            return version == null ? "1.0.0" : version.ToString(3);
        }

        private static int WriteError(bool json, bool pretty, TextWriter output, TextWriter error, string message, int exit_code)
        {
            if (json)
            {
                // 使用 --json 时，错误也写到 stdout，调用方只需解析一处输出。
                output.WriteLine(CliJson.Serialize(new CliErrorOutput { Error = message }, pretty));
            }
            else
            {
                error.WriteLine("错误：" + message);
            }
            return exit_code;
        }
    }
}
