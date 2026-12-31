using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace InduLink.Cli
{
    public enum CliCommandKind
    {
        Help,
        Version,
        Validate,
        Devices,
        Tags,
        Status,
        Read,
        Write,
    }

    /// <summary>用户输入或配置导致的命令错误，输出为简短错误信息而不是堆栈。</summary>
    public sealed class CliCommandException : Exception
    {
        public CliCommandException(string message) : base(message) { }
    }

    /// <summary>解析后的命令行参数；所有命令共用一套简单选项。</summary>
    public sealed class CliArguments
    {
        public const int DEFAULT_TIMEOUT_SECONDS = 60;

        public CliCommandKind Command { get; private set; } = CliCommandKind.Help;
        public string ConfigPath { get; private set; }
        public string DeviceName { get; private set; }
        public List<string> TagNames { get; } = new List<string>();
        public bool ReadAllTags { get; private set; }
        public string WriteValue { get; private set; }
        public bool HasWriteValue { get; private set; }
        public bool EnableWrites { get; private set; }
        public bool ShowAddresses { get; private set; }
        public bool Json { get; private set; }
        public bool Pretty { get; private set; }
        public int TimeoutSeconds { get; private set; } = DEFAULT_TIMEOUT_SECONDS;

        public static CliArguments Parse(string[] args)
        {
            var result = new CliArguments();
            if (args == null || args.Length == 0) return result;

            var is_help_requested = false;
            var is_version_requested = false;
            var command_set = false;
            for (var index = 0; index < args.Length; index++)
            {
                var argument = args[index] ?? string.Empty;
                if (argument.Length == 0) throw new CliCommandException("参数不能为空。");
                if (!argument.StartsWith("-", StringComparison.Ordinal))
                {
                    if (command_set) throw new CliCommandException("无法识别的参数：" + argument);
                    result.Command = ParseCommand(argument);
                    command_set = true;
                    continue;
                }

                string option_name;
                string inline_value;
                SplitOption(argument, out option_name, out inline_value);
                switch (option_name)
                {
                    case "--help":
                    case "-h":
                        RejectInlineValue(option_name, inline_value);
                        is_help_requested = true;
                        break;
                    case "--version":
                        RejectInlineValue(option_name, inline_value);
                        is_version_requested = true;
                        break;
                    case "--json":
                        RejectInlineValue(option_name, inline_value);
                        result.Json = true;
                        break;
                    case "--pretty":
                        RejectInlineValue(option_name, inline_value);
                        result.Pretty = true;
                        break;
                    case "--all":
                        RejectInlineValue(option_name, inline_value);
                        result.ReadAllTags = true;
                        break;
                    case "--enable-writes":
                        RejectInlineValue(option_name, inline_value);
                        result.EnableWrites = true;
                        break;
                    case "--show-addresses":
                        RejectInlineValue(option_name, inline_value);
                        result.ShowAddresses = true;
                        break;
                    case "--config":
                        result.ConfigPath = RequireOptionValue(args, ref index, option_name, inline_value, false);
                        break;
                    case "--device":
                        result.DeviceName = RequireOptionValue(args, ref index, option_name, inline_value, false);
                        break;
                    case "--tags":
                    case "--tag":
                        AddTagNames(result.TagNames, RequireOptionValue(args, ref index, option_name, inline_value, false), option_name);
                        break;
                    case "--value":
                        result.WriteValue = RequireOptionValue(args, ref index, option_name, inline_value, true);
                        result.HasWriteValue = true;
                        break;
                    case "--timeout-seconds":
                        result.TimeoutSeconds = ParseTimeoutSeconds(RequireOptionValue(args, ref index, option_name, inline_value, false));
                        break;
                    default:
                        throw new CliCommandException("未知选项：" + option_name + "。使用 --help 查看用法。");
                }
            }

            if (is_help_requested) { result.Command = CliCommandKind.Help; return result; }
            if (is_version_requested) { result.Command = CliCommandKind.Version; return result; }
            if (!command_set) { result.Command = CliCommandKind.Help; return result; }
            result.ValidateOptions();
            return result;
        }

        private void ValidateOptions()
        {
            if (ConfigPath != null)
            {
                ConfigPath = ConfigPath.Trim();
                if (ConfigPath.Length == 0) throw new CliCommandException("--config 不能为空。");
            }
            if (DeviceName != null)
            {
                DeviceName = DeviceName.Trim();
                if (DeviceName.Length == 0) throw new CliCommandException("--device 不能为空。");
            }
            if (Command == CliCommandKind.Tags || Command == CliCommandKind.Read || Command == CliCommandKind.Write)
            {
                if (string.IsNullOrWhiteSpace(DeviceName))
                    throw new CliCommandException("命令 " + Command.ToString().ToLowerInvariant() + " 需要 --device <设备名>。");
            }

            if (Command == CliCommandKind.Read)
            {
                if (ReadAllTags && TagNames.Count > 0) throw new CliCommandException("--all 不能和 --tags/--tag 同时使用。");
                if (!ReadAllTags && TagNames.Count == 0) throw new CliCommandException("读取需要 --tags <名称列表> 或 --all。");
            }

            if (Command == CliCommandKind.Write)
            {
                if (ReadAllTags) throw new CliCommandException("写入不支持 --all。");
                if (TagNames.Count != 1) throw new CliCommandException("写入需要且只能指定一个 --tag <点位名>。");
                if (!HasWriteValue) throw new CliCommandException("写入需要 --value <值>。");
            }
        }

        private static CliCommandKind ParseCommand(string text)
        {
            switch (text.Trim().ToLowerInvariant())
            {
                case "help": return CliCommandKind.Help;
                case "version": return CliCommandKind.Version;
                case "validate": return CliCommandKind.Validate;
                case "devices": return CliCommandKind.Devices;
                case "tags": return CliCommandKind.Tags;
                case "status": return CliCommandKind.Status;
                case "read": return CliCommandKind.Read;
                case "write": return CliCommandKind.Write;
                default: throw new CliCommandException("未知命令：" + text + "。可用命令：validate、devices、tags、status、read、write。");
            }
        }

        private static void SplitOption(string argument, out string option_name, out string inline_value)
        {
            var equals_index = argument.IndexOf('=');
            if (equals_index > 0)
            {
                option_name = argument.Substring(0, equals_index);
                inline_value = argument.Substring(equals_index + 1);
                return;
            }
            option_name = argument;
            inline_value = null;
        }

        private static string RequireOptionValue(string[] args, ref int index, string option_name, string inline_value, bool allow_leading_dash)
        {
            if (inline_value != null) return inline_value;
            if (index + 1 >= args.Length) throw new CliCommandException("选项 " + option_name + " 缺少参数值。");
            var next = args[index + 1] ?? string.Empty;
            // 负数值以单个减号开头，允许作为 --value；以 -- 开头的内容按遗漏参数处理，避免吞掉后续选项。
            if (next.StartsWith("--", StringComparison.Ordinal) || (!allow_leading_dash && next.StartsWith("-", StringComparison.Ordinal)))
                throw new CliCommandException("选项 " + option_name + " 缺少参数值。");
            index++;
            return next;
        }

        private static void RejectInlineValue(string option_name, string inline_value)
        {
            if (inline_value != null) throw new CliCommandException("选项 " + option_name + " 不接受参数值。");
        }

        private static void AddTagNames(List<string> target, string raw_value, string option_name)
        {
            if (string.IsNullOrWhiteSpace(raw_value)) throw new CliCommandException("选项 " + option_name + " 缺少点位名。");
            var parts = raw_value.Split(',');
            foreach (var part in parts)
            {
                var name = part.Trim();
                if (name.Length == 0) throw new CliCommandException("选项 " + option_name + " 包含空的点位名。");
                if (!target.Any(existing => string.Equals(existing, name, StringComparison.OrdinalIgnoreCase))) target.Add(name);
            }
        }

        private static int ParseTimeoutSeconds(string text)
        {
            int seconds;
            if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out seconds) || seconds < 1 || seconds > 3600)
                throw new CliCommandException("--timeout-seconds 必须是 1 到 3600 之间的整数。");
            return seconds;
        }

        public static readonly string HelpText = string.Join(Environment.NewLine, new[]
        {
            "InduLink 命令行工具",
            "",
            "用法:",
            "  indulink <命令> [选项]",
            "",
            "命令:",
            "  validate   离线校验 devices.json、协议设置和点位文件",
            "  devices    列出已启用设备及其点位数（不连接设备）",
            "  tags       列出指定设备的点位（不连接设备）",
            "  status     启动设备宿主并查看连接状态（可用 --device 过滤）",
            "  read       按点位名称读取实时值（--tags A,B 或 --all）",
            "  write      按点位名称写入一个值（必须显式加 --enable-writes）",
            "",
            "选项:",
            "  --config <path>         devices.json 路径；默认读取环境变量 INDULINK_CONFIG，",
            "                          再回退到当前目录的 Config/devices.json",
            "  --device <name>         设备名（tags/read/write 必填；status 可选）",
            "  --tags <a,b,c>          读取的点位名称，逗号分隔；也可重复使用 --tag <name>",
            "  --all                   读取该设备点位表中的全部命名点位",
            "  --tag <name>            写入的点位名称（或用于读取单个点位）",
            "  --value <text>          写入值；由点位类型自动转换（Bool/数字/字符串/Base64 等）",
            "  --enable-writes         允许本次写入；点位还必须标记 writable: true",
            "  --show-addresses        在输出中显示原始协议地址和详细通信错误",
            "  --json                  输出 JSON；出错时 stdout 也是 JSON",
            "  --pretty                美化 JSON 输出",
            "  --timeout-seconds <n>   整次命令超时秒数，默认 60",
            "  --help, -h              显示帮助",
            "  --version               显示版本",
            "",
            "退出码:",
            "  0   成功",
            "  1   参数、配置、通信或写入失败",
            "  2   读取完成，但至少一个点位质量不是 Good",
            "  3   写入结果不确定；禁止自动重试，先核对设备",
            "  130 用户取消",
            "",
            "示例:",
            "  indulink validate --config Config/devices.json --json",
            "  indulink devices --config Config/devices.json --json",
            "  indulink tags --config Config/devices.json --device plc1 --json",
            "  indulink status --config Config/devices.json --json",
            "  indulink read --config Config/devices.json --device plc1 --tags Speed,Running --json",
            "  indulink write --config Config/devices.json --device plc1 --tag Speed --value 42 --enable-writes --json",
            "",
            "安全边界:",
            "  默认只读；写入需要显式 --enable-writes 且点位 writable=true。",
            "  写入结果 Uncertain 时不要自动重发；涉及生产动作前必须由用户确认。",
        });
    }
}
