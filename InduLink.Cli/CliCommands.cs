using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Runtime;
using InduLink.Runtime.Configuration;

namespace InduLink.Cli
{
    internal sealed class CliCommandResult
    {
        public CliCommandResult(int exit_code, object payload, string text)
        {
            ExitCode = exit_code;
            Payload = payload;
            Text = text;
        }

        public int ExitCode { get; }
        public object Payload { get; }
        public string Text { get; }
    }

    /// <summary>各命令的实现。只通过 InduLinkTagGateway 按点位名称访问设备，不开放原始地址读写。</summary>
    internal static class CliCommands
    {
        public static Task<CliCommandResult> ExecuteAsync(CliArguments args, TextWriter error, CancellationToken token)
        {
            switch (args.Command)
            {
                case CliCommandKind.Validate: return Task.FromResult(ExecuteValidate(args));
                case CliCommandKind.Devices: return Task.FromResult(ExecuteDevices(args));
                case CliCommandKind.Tags: return Task.FromResult(ExecuteTags(args));
                case CliCommandKind.Status: return ExecuteStatusAsync(args, error, token);
                case CliCommandKind.Read: return ExecuteReadAsync(args, error, token);
                case CliCommandKind.Write: return ExecuteWriteAsync(args, error, token);
                default: throw new CliCommandException("不支持的命令：" + args.Command);
            }
        }

        private static CliCommandResult ExecuteValidate(CliArguments args)
        {
            var sdk = InduLinkSdk.CreateDefault();
            var config_path = ResolveConfigPath(args);
            var config_directory = Path.GetDirectoryName(config_path) ?? throw new CliCommandException("无法确定配置文件目录：" + config_path);
            var output = new CliValidationOutput { Config = config_path };
            try
            {
                var config = sdk.LoadConfiguration(config_path);
                var validation = config.Validate(config_directory, sdk.Protocols);
                output.Valid = validation.IsValid;
                output.Errors.AddRange(validation.Errors);
            }
            catch (Exception ex)
            {
                // validate 命令把读取或解析异常当作校验结果返回，方便脚本统一读取 valid/errors。
                output.Valid = false;
                output.Errors.Add(ex.Message);
            }

            var text = new StringBuilder();
            text.AppendLine("配置：" + config_path);
            text.AppendLine(output.Valid ? "校验通过。" : "校验失败：");
            foreach (var item in output.Errors) text.AppendLine("  - " + item);
            return new CliCommandResult(output.Valid ? 0 : 1, output, text.ToString().TrimEnd());
        }

        private static CliCommandResult ExecuteDevices(CliArguments args)
        {
            var sdk = InduLinkSdk.CreateDefault();
            string config_path;
            string config_directory;
            var config = LoadConfig(sdk, args, out config_path, out config_directory);
            var output = new CliDevicesOutput { Config = config_path };
            foreach (var device in config.Devices)
            {
                if (device == null || !device.Enabled) continue;
                var tags = LoadDeviceTags(device, config_directory);
                output.Devices.Add(new CliDeviceSummary
                {
                    Name = device.Name,
                    Protocol = device.Protocol,
                    DeviceId = device.EffectiveDeviceId,
                    PointsFile = device.PointsFile,
                    TagCount = tags.Tags.Count(tag => !string.IsNullOrWhiteSpace(tag.Name)),
                });
            }

            var text = new StringBuilder();
            foreach (var item in output.Devices)
            {
                text.AppendLine(item.Name + "\t" + item.Protocol + "\tdeviceId=" + item.DeviceId
                    + "\ttags=" + item.TagCount + "\tpointsFile=" + item.PointsFile);
            }
            if (output.Devices.Count == 0) text.AppendLine("没有已启用的设备。");
            return new CliCommandResult(0, output, text.ToString().TrimEnd());
        }

        private static CliCommandResult ExecuteTags(CliArguments args)
        {
            var sdk = InduLinkSdk.CreateDefault();
            string config_path;
            string config_directory;
            var config = LoadConfig(sdk, args, out config_path, out config_directory);
            var device = FindEnabledDevice(config, args.DeviceName);
            var tags = LoadDeviceTags(device, config_directory);
            var output = new CliTagsOutput { Config = config_path, Device = device.Name };
            foreach (var tag in tags.Tags)
            {
                if (string.IsNullOrWhiteSpace(tag.Name)) continue;
                output.Tags.Add(new CliTagSummary
                {
                    Name = tag.Name,
                    DataType = tag.DataType.ToString(),
                    Length = tag.Length,
                    Writable = tag.Writable,
                    Address = args.ShowAddresses ? tag.Address : null,
                });
            }

            var text = new StringBuilder();
            text.AppendLine("设备：" + device.Name + "（" + output.Tags.Count + " 个命名点位）");
            foreach (var item in output.Tags)
            {
                var line = item.Name + "\t" + item.DataType + "\tlength=" + item.Length
                    + "\twritable=" + (item.Writable ? "true" : "false");
                if (!string.IsNullOrWhiteSpace(item.Address)) line += "\taddress=" + item.Address;
                text.AppendLine(line);
            }
            return new CliCommandResult(0, output, text.ToString().TrimEnd());
        }

        private static Task<CliCommandResult> ExecuteStatusAsync(CliArguments args, TextWriter error, CancellationToken token)
        {
            return RunWithHostAsync(args, error, token, (host, gateway, config_path) =>
            {
                var snapshots = new List<CliStatusSnapshot>();
                IEnumerable<InduLinkHostedDevice> devices = host.Devices.Values;
                if (!string.IsNullOrWhiteSpace(args.DeviceName))
                {
                    try
                    {
                        devices = new[] { host.Get(args.DeviceName) };
                    }
                    catch (KeyNotFoundException)
                    {
                        throw new CliCommandException("找不到已启用的设备：" + args.DeviceName);
                    }
                }

                foreach (var device in devices.OrderBy(item => item.Device.DeviceName, StringComparer.OrdinalIgnoreCase))
                {
                    var monitoring = device.GetMonitoringSnapshot();
                    var health = device.Health;
                    var last_error = device.LastError ?? health.LastError;
                    if (!args.ShowAddresses && !string.IsNullOrWhiteSpace(last_error))
                        last_error = "设备通信错误（使用 --show-addresses 查看详情）。";
                    snapshots.Add(new CliStatusSnapshot
                    {
                        Name = device.Device.DeviceName,
                        Protocol = device.Config.Protocol,
                        State = monitoring.State.ToString(),
                        IsConnected = monitoring.IsConnected,
                        HasSubscription = monitoring.HasSubscription,
                        LastError = last_error,
                        LastSuccessUtc = health.LastSuccessUtc,
                        ConsecutiveFailures = health.ConsecutiveFailures,
                        ReconnectAttempts = monitoring.ReconnectAttempts,
                        LastReceivedUtc = monitoring.LastReceivedUtc,
                        TagCount = device.Device.Tags.Tags.Count(tag => !string.IsNullOrWhiteSpace(tag.Name)),
                    });
                }

                var output = new CliStatusOutput { Config = config_path, Devices = snapshots };
                var text = new StringBuilder();
                foreach (var item in snapshots)
                {
                    var line = item.Name + "\t" + item.State + "\tconnected=" + (item.IsConnected ? "true" : "false");
                    if (!string.IsNullOrWhiteSpace(item.LastError)) line += "\terror=" + item.LastError;
                    text.AppendLine(line);
                }
                if (snapshots.Count == 0) text.AppendLine("没有已启用的设备。");
                return Task.FromResult(new CliCommandResult(0, output, text.ToString().TrimEnd()));
            });
        }

        private static Task<CliCommandResult> ExecuteReadAsync(CliArguments args, TextWriter error, CancellationToken token)
        {
            return RunWithHostAsync(args, error, token, async (host, gateway, config_path) =>
            {
                InduLinkHostedDevice device;
                try
                {
                    device = host.Get(args.DeviceName);
                }
                catch (KeyNotFoundException)
                {
                    throw new CliCommandException("找不到已启用的设备：" + args.DeviceName);
                }

                var tag_names = args.ReadAllTags
                    ? device.Device.Tags.Tags.Where(tag => !string.IsNullOrWhiteSpace(tag.Name)).Select(tag => tag.Name).ToList()
                    : args.TagNames.ToList();
                if (tag_names.Count == 0) throw new CliCommandException("设备 '" + device.Device.DeviceName + "' 没有可读取的命名点位。");

                var items = tag_names.Select(name => new TagGatewayReadItem(device.Device.DeviceName, name)).ToList();
                var values = await gateway.ReadAsync(items, token).ConfigureAwait(false);
                var output = new CliReadOutput { Device = device.Device.DeviceName };
                var text = new StringBuilder();
                var has_bad = false;
                foreach (var value in values)
                {
                    if (value.Quality != QualityStatus.Good) has_bad = true;
                    output.Results.Add(new CliReadValue
                    {
                        Device = value.DeviceName,
                        Tag = value.TagName,
                        DataType = value.DataType?.ToString(),
                        Value = value.Value,
                        Quality = value.Quality.ToString(),
                        Timestamp = value.Timestamp,
                        ErrorMessage = value.ErrorMessage,
                        Address = value.Address,
                    });
                    var line = value.TagName + " = " + CliJson.FormatValue(value.Value)
                        + " [" + value.Quality + ", " + (value.DataType?.ToString() ?? "-") + "]";
                    if (!string.IsNullOrWhiteSpace(value.ErrorMessage)) line += " error=" + value.ErrorMessage;
                    text.AppendLine(line);
                }
                // 只要有一个点位不是 Good，就用退出码 2 提醒调用方不能把全部值当成有效数据。
                return new CliCommandResult(has_bad ? 2 : 0, output, text.ToString().TrimEnd());
            });
        }

        private static Task<CliCommandResult> ExecuteWriteAsync(CliArguments args, TextWriter error, CancellationToken token)
        {
            if (!args.EnableWrites)
                throw new CliCommandException("写入未启用：只有用户明确要求写入并确认点位与数值后，才可加 --enable-writes 重试。");
            var tag_name = args.TagNames[0];
            return RunWithHostAsync(args, error, token, async (host, gateway, config_path) =>
            {
                try
                {
                    host.Get(args.DeviceName);
                }
                catch (KeyNotFoundException)
                {
                    throw new CliCommandException("找不到已启用的设备：" + args.DeviceName);
                }

                var results = await gateway.WriteAsync(
                    new[] { new TagGatewayWriteItem(args.DeviceName, tag_name, args.WriteValue) }, token).ConfigureAwait(false);
                var result = results[0];
                var output = new CliWriteOutput
                {
                    Device = result.DeviceName,
                    Tag = result.TagName,
                    Status = result.Status.ToString(),
                    Succeeded = result.Succeeded,
                    ErrorMessage = result.ErrorMessage,
                    Timestamp = result.Timestamp,
                };
                var exit_code = result.Succeeded ? 0 : (result.Status == TagGatewayWriteStatus.Uncertain ? 3 : 1);
                var text = "设备 " + result.DeviceName + " 点位 " + result.TagName + " 写入结果：" + result.Status;
                if (!string.IsNullOrWhiteSpace(result.ErrorMessage)) text += "，" + result.ErrorMessage;
                if (result.Status == TagGatewayWriteStatus.Uncertain)
                    text += Environment.NewLine + "写入结果不确定，禁止自动重试；请先核对设备实际值。";
                return new CliCommandResult(exit_code, output, text);
            });
        }

        private static async Task<CliCommandResult> RunWithHostAsync(
            CliArguments args, TextWriter error, CancellationToken token,
            Func<InduLinkDeviceHost, IInduLinkTagGateway, string, Task<CliCommandResult>> action)
        {
            var sdk = InduLinkSdk.CreateDefault();
            string config_path;
            string config_directory;
            var config = LoadConfig(sdk, args, out config_path, out config_directory);
            EnsureValid(sdk, config, config_directory);
            await using var host = sdk.CreateDeviceHost(config, config_directory);
            using var gateway = new InduLinkTagGateway(host, new InduLinkTagGatewayOptions
            {
                EnableRemoteWrites = args.EnableWrites,
                ExposeRawAddresses = args.ShowAddresses,
            });
            try
            {
                await host.StartAsync(token).ConfigureAwait(false);
                return await action(host, gateway, config_path).ConfigureAwait(false);
            }
            finally
            {
                // 停止宿主使用独立令牌，避免命令超时或取消后无法释放连接。
                try
                {
                    await host.StopAsync(CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception stop_error)
                {
                    await error.WriteLineAsync("警告：停止设备宿主时出错：" + stop_error.Message).ConfigureAwait(false);
                }
            }
        }

        private static string ResolveConfigPath(CliArguments args)
        {
            string candidate;
            if (!string.IsNullOrWhiteSpace(args.ConfigPath))
                candidate = args.ConfigPath;
            else if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("INDULINK_CONFIG")))
                candidate = Environment.GetEnvironmentVariable("INDULINK_CONFIG");
            else
                candidate = Path.Combine("Config", "devices.json");

            var full_path = Path.GetFullPath(candidate);
            if (!File.Exists(full_path))
                throw new CliCommandException("配置文件不存在：" + full_path + "。请用 --config 指定 devices.json，或设置环境变量 INDULINK_CONFIG。");
            return full_path;
        }

        private static InduLinkSdkConfig LoadConfig(InduLinkSdk sdk, CliArguments args, out string config_path, out string config_directory)
        {
            config_path = ResolveConfigPath(args);
            config_directory = Path.GetDirectoryName(config_path) ?? throw new CliCommandException("无法确定配置文件目录：" + config_path);
            try
            {
                return sdk.LoadConfiguration(config_path);
            }
            catch (Exception ex)
            {
                throw new CliCommandException("读取配置失败：" + ex.Message);
            }
        }

        private static void EnsureValid(InduLinkSdk sdk, InduLinkSdkConfig config, string config_directory)
        {
            var validation = config.Validate(config_directory, sdk.Protocols);
            if (!validation.IsValid)
                throw new CliCommandException("配置校验失败：" + string.Join("；", validation.Errors));
        }

        private static InduLinkDeviceConfig FindEnabledDevice(InduLinkSdkConfig config, string device_name)
        {
            InduLinkDeviceConfig device;
            try
            {
                device = config.FindDevice(device_name);
            }
            catch (KeyNotFoundException)
            {
                throw new CliCommandException("找不到设备：" + device_name);
            }
            if (!device.Enabled) throw new CliCommandException("设备未启用：" + device_name);
            return device;
        }

        private static TagTable LoadDeviceTags(InduLinkDeviceConfig device, string config_directory)
        {
            try
            {
                return TagTable.Load(device.ResolvePointsFile(config_directory), ProtocolAddressComparer.ForProtocol(device.Protocol));
            }
            catch (Exception ex)
            {
                throw new CliCommandException("设备 '" + device.Name + "' 的点位表加载失败：" + ex.Message);
            }
        }
    }
}
