using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Cli;
using InduLink.Simulation;
using NUnit.Framework;

namespace InduLink.Tests
{
    [TestFixture, NonParallelizable, Category("Cli")]
    public sealed class InduLinkCliTests
    {
        [Test]
        public async Task HelpVersionAndUsageErrors_AreReportedClearly()
        {
            var help = await RunCliAsync("--help");
            Assert.That(help.ExitCode, Is.EqualTo(0));
            StringAssert.Contains("InduLink 命令行工具", help.Stdout);
            StringAssert.Contains("--enable-writes", help.Stdout);

            var version = await RunCliAsync("--version");
            Assert.That(version.ExitCode, Is.EqualTo(0));
            StringAssert.StartsWith("indulink ", version.Stdout);

            var unknown = await RunCliAsync("unknown", "--json");
            Assert.That(unknown.ExitCode, Is.EqualTo(1));
            using (var document = JsonDocument.Parse(unknown.Stdout))
                StringAssert.Contains("未知命令", document.RootElement.GetProperty("error").GetString());

            var missing_tags = await RunCliAsync("read", "--device", "plc1", "--json");
            Assert.That(missing_tags.ExitCode, Is.EqualTo(1));
            using (var document = JsonDocument.Parse(missing_tags.Stdout))
                StringAssert.Contains("--tags", document.RootElement.GetProperty("error").GetString());

            var missing_value = await RunCliAsync("write", "--device", "plc1", "--tag", "Speed", "--value", "--json");
            Assert.That(missing_value.ExitCode, Is.EqualTo(1));
            using (var document = JsonDocument.Parse(missing_value.Stdout))
                StringAssert.Contains("--value", document.RootElement.GetProperty("error").GetString());
        }

        [Test]
        public async Task ValidateDevicesAndTags_WorkOffline()
        {
            var directory = CreateDirectory();
            try
            {
                var config_path = WriteConfig(directory, FreePort());
                var validate = await RunCliAsync("validate", "--config", config_path, "--json");
                Assert.That(validate.ExitCode, Is.EqualTo(0));
                using (var document = JsonDocument.Parse(validate.Stdout))
                {
                    Assert.That(document.RootElement.GetProperty("valid").GetBoolean(), Is.True);
                    Assert.That(document.RootElement.GetProperty("errors").GetArrayLength(), Is.EqualTo(0));
                }

                var devices = await RunCliAsync("devices", "--config", config_path, "--json");
                Assert.That(devices.ExitCode, Is.EqualTo(0));
                using (var document = JsonDocument.Parse(devices.Stdout))
                {
                    var device = document.RootElement.GetProperty("devices")[0];
                    Assert.AreEqual("plc1", device.GetProperty("name").GetString());
                    Assert.AreEqual("modbus-tcp", device.GetProperty("protocol").GetString());
                    Assert.AreEqual(3, device.GetProperty("tagCount").GetInt32());
                }

                var tags = await RunCliAsync("tags", "--config", config_path, "--device", "plc1", "--json");
                Assert.That(tags.ExitCode, Is.EqualTo(0));
                using (var document = JsonDocument.Parse(tags.Stdout))
                {
                    var items = document.RootElement.GetProperty("tags").EnumerateArray().ToList();
                    Assert.AreEqual(3, items.Count);
                    Assert.AreEqual("Speed", items[0].GetProperty("name").GetString());
                    Assert.IsTrue(items[0].GetProperty("writable").GetBoolean());
                    Assert.IsFalse(items[1].GetProperty("writable").GetBoolean());
                    Assert.IsFalse(items[0].TryGetProperty("address", out _));
                }

                var tags_with_addresses = await RunCliAsync(
                    "tags", "--config", config_path, "--device", "plc1", "--show-addresses", "--json");
                Assert.That(tags_with_addresses.ExitCode, Is.EqualTo(0));
                using (var document = JsonDocument.Parse(tags_with_addresses.Stdout))
                {
                    var items = document.RootElement.GetProperty("tags").EnumerateArray().ToList();
                    Assert.AreEqual("HR0", items[0].GetProperty("address").GetString());
                }

                var missing_device = await RunCliAsync("tags", "--config", config_path, "--device", "nope", "--json");
                Assert.That(missing_device.ExitCode, Is.EqualTo(1));
                using (var document = JsonDocument.Parse(missing_device.Stdout))
                    StringAssert.Contains("找不到设备", document.RootElement.GetProperty("error").GetString());
            }
            finally { Directory.Delete(directory, true); }
        }

        [Test]
        public async Task Validate_ReportsMissingPointsFile()
        {
            var directory = CreateDirectory();
            try
            {
                var config_path = WriteConfig(directory, 1502);
                File.Delete(Path.Combine(directory, "points", "plc1.json"));
                var result = await RunCliAsync("validate", "--config", config_path, "--json");
                Assert.That(result.ExitCode, Is.EqualTo(1));
                using var document = JsonDocument.Parse(result.Stdout);
                Assert.IsFalse(document.RootElement.GetProperty("valid").GetBoolean());
                Assert.That(document.RootElement.GetProperty("errors").GetArrayLength(), Is.GreaterThan(0));
            }
            finally { Directory.Delete(directory, true); }
        }

        [Test]
        public async Task ReadAndWrite_AgainstModbusSimulator_EnforceSafetySwitches()
        {
            await using var simulator = new ModbusTcpSimulator(new[]
            {
                new SimulationPoint("HR0", DataType.Int16, "7"),
                new SimulationPoint("HR1", DataType.Int16, "100"),
                new SimulationPoint("C0", DataType.Bool, "true"),
            }, port: 0);
            await simulator.StartAsync();
            var directory = CreateDirectory();
            try
            {
                var config_path = WriteConfig(directory, simulator.Port);

                var status = await RunCliAsync("status", "--config", config_path, "--json");
                Assert.That(status.ExitCode, Is.EqualTo(0));
                using (var document = JsonDocument.Parse(status.Stdout))
                {
                    var device = document.RootElement.GetProperty("devices")[0];
                    Assert.IsTrue(device.GetProperty("isConnected").GetBoolean());
                    Assert.AreEqual("plc1", device.GetProperty("name").GetString());
                }

                var read = await RunCliAsync("read", "--config", config_path, "--device", "plc1", "--tags", "Speed,Running", "--json");
                Assert.That(read.ExitCode, Is.EqualTo(0));
                using (var document = JsonDocument.Parse(read.Stdout))
                {
                    var results = document.RootElement.GetProperty("results");
                    Assert.AreEqual(2, results.GetArrayLength());
                    Assert.AreEqual("Speed", results[0].GetProperty("tag").GetString());
                    Assert.AreEqual((short)7, results[0].GetProperty("value").GetInt16());
                    Assert.AreEqual("Good", results[0].GetProperty("quality").GetString());
                    Assert.AreEqual("Running", results[1].GetProperty("tag").GetString());
                    Assert.IsTrue(results[1].GetProperty("value").GetBoolean());
                    Assert.IsFalse(results[0].TryGetProperty("address", out _));
                }

                var read_all = await RunCliAsync("read", "--config", config_path, "--device", "plc1", "--all", "--json");
                Assert.That(read_all.ExitCode, Is.EqualTo(0));
                using (var document = JsonDocument.Parse(read_all.Stdout))
                    Assert.AreEqual(3, document.RootElement.GetProperty("results").GetArrayLength());

                var read_with_addresses = await RunCliAsync(
                    "read", "--config", config_path, "--device", "plc1", "--tags", "Speed", "--show-addresses", "--json");
                Assert.That(read_with_addresses.ExitCode, Is.EqualTo(0));
                using (var document = JsonDocument.Parse(read_with_addresses.Stdout))
                    Assert.AreEqual("HR0", document.RootElement.GetProperty("results")[0].GetProperty("address").GetString());

                var unknown_tag = await RunCliAsync("read", "--config", config_path, "--device", "plc1", "--tags", "Missing", "--json");
                Assert.That(unknown_tag.ExitCode, Is.EqualTo(2));
                using (var document = JsonDocument.Parse(unknown_tag.Stdout))
                {
                    var result = document.RootElement.GetProperty("results")[0];
                    Assert.AreEqual("Bad", result.GetProperty("quality").GetString());
                    Assert.IsTrue(result.TryGetProperty("errorMessage", out _));
                }

                var denied = await RunCliAsync("write", "--config", config_path, "--device", "plc1", "--tag", "Speed", "--value", "42", "--json");
                Assert.That(denied.ExitCode, Is.EqualTo(1));
                using (var document = JsonDocument.Parse(denied.Stdout))
                    StringAssert.Contains("写入未启用", document.RootElement.GetProperty("error").GetString());
                Assert.AreEqual((short)7, ReadSimulatorInt16(simulator, "HR0"));

                var written = await RunCliAsync(
                    "write", "--config", config_path, "--device", "plc1", "--tag", "Speed", "--value", "42", "--enable-writes", "--json");
                Assert.That(written.ExitCode, Is.EqualTo(0));
                using (var document = JsonDocument.Parse(written.Stdout))
                {
                    Assert.AreEqual("Succeeded", document.RootElement.GetProperty("status").GetString());
                    Assert.IsTrue(document.RootElement.GetProperty("succeeded").GetBoolean());
                }
                Assert.AreEqual((short)42, ReadSimulatorInt16(simulator, "HR0"));

                var negative = await RunCliAsync(
                    "write", "--config", config_path, "--device", "plc1", "--tag", "Speed", "--value", "-5", "--enable-writes", "--json");
                Assert.That(negative.ExitCode, Is.EqualTo(0));
                Assert.AreEqual((short)-5, ReadSimulatorInt16(simulator, "HR0"));

                var read_only = await RunCliAsync(
                    "write", "--config", config_path, "--device", "plc1", "--tag", "Running", "--value", "false", "--enable-writes", "--json");
                Assert.That(read_only.ExitCode, Is.EqualTo(1));
                using (var document = JsonDocument.Parse(read_only.Stdout))
                {
                    Assert.AreEqual("Failed", document.RootElement.GetProperty("status").GetString());
                    Assert.IsFalse(document.RootElement.GetProperty("succeeded").GetBoolean());
                }
                Assert.IsTrue(ReadSimulatorBool(simulator, "C0"));

                var bad_value = await RunCliAsync(
                    "write", "--config", config_path, "--device", "plc1", "--tag", "Speed", "--value", "not-a-number", "--enable-writes", "--json");
                Assert.That(bad_value.ExitCode, Is.EqualTo(1));
                Assert.AreEqual((short)-5, ReadSimulatorInt16(simulator, "HR0"));
            }
            finally { Directory.Delete(directory, true); }
        }

        [Test]
        public async Task CliProcessAndSkillWrapper_OutputPureJson()
        {
            await using var simulator = new ModbusTcpSimulator(new[] { new SimulationPoint("HR0", DataType.Int16, "7") }, port: 0);
            await simulator.StartAsync();
            var directory = CreateDirectory();
            try
            {
                var config_path = WriteConfig(directory, simulator.Port);
                var cli_dll = typeof(InduLinkCli).Assembly.Location;
                var runtime_config = Path.ChangeExtension(cli_dll, ".runtimeconfig.json");
                Assert.That(File.Exists(runtime_config), Is.True, "CLI runtimeconfig 应随测试输出复制。");

                var process_result = await RunProcessAsync("dotnet", cli_dll,
                    "read", "--config", config_path, "--device", "plc1", "--tags", "Speed", "--json");
                Assert.That(process_result.ExitCode, Is.EqualTo(0), process_result.Stderr);
                using (var document = JsonDocument.Parse(process_result.Stdout))
                {
                    var result = document.RootElement.GetProperty("results")[0];
                    Assert.AreEqual((short)7, result.GetProperty("value").GetInt16());
                    Assert.AreEqual("Good", result.GetProperty("quality").GetString());
                }

                var repo_root = FindRepoRoot();
                Assert.That(repo_root, Is.Not.Null, "找不到包含 Total.sln 的仓库根目录。");
                var wrapper = Path.Combine(repo_root, ".dsh", "skills", "indulink", "scripts", "indulink.ps1");
                Assert.That(File.Exists(wrapper), Is.True, "缺少 skill 包装脚本：" + wrapper);
                var wrapper_result = await RunProcessAsync("pwsh", "-NoProfile", "-File", wrapper,
                    "read", "--config", config_path, "--device", "plc1", "--tags", "Speed", "--json");
                Assert.That(wrapper_result.ExitCode, Is.EqualTo(0), wrapper_result.Stderr);
                using (var document = JsonDocument.Parse(wrapper_result.Stdout))
                {
                    var result = document.RootElement.GetProperty("results")[0];
                    Assert.AreEqual((short)7, result.GetProperty("value").GetInt16());
                    Assert.AreEqual("Good", result.GetProperty("quality").GetString());
                }
            }
            finally { Directory.Delete(directory, true); }
        }

        [Test]
        public async Task Read_OfflineDevice_ReturnsBadQualityAndMaskedError()
        {
            var directory = CreateDirectory();
            try
            {
                var config_path = WriteConfig(directory, FreePort());
                var read = await RunCliAsync("read", "--config", config_path, "--device", "plc1", "--tags", "Speed", "--json");
                Assert.That(read.ExitCode, Is.EqualTo(2));
                using (var document = JsonDocument.Parse(read.Stdout))
                {
                    var result = document.RootElement.GetProperty("results")[0];
                    Assert.AreEqual("Bad", result.GetProperty("quality").GetString());
                    Assert.IsTrue(result.TryGetProperty("errorMessage", out _));
                }

                var status = await RunCliAsync("status", "--config", config_path, "--json");
                Assert.That(status.ExitCode, Is.EqualTo(0));
                using (var document = JsonDocument.Parse(status.Stdout))
                {
                    var device = document.RootElement.GetProperty("devices")[0];
                    Assert.IsFalse(device.GetProperty("isConnected").GetBoolean());
                }
            }
            finally { Directory.Delete(directory, true); }
        }

        private static async Task<(int ExitCode, string Stdout, string Stderr)> RunCliAsync(params string[] args)
        {
            using var stdout = new StringWriter();
            using var stderr = new StringWriter();
            var exit_code = await InduLinkCli.RunAsync(args, stdout, stderr, CancellationToken.None);
            return (exit_code, stdout.ToString(), stderr.ToString());
        }

        private static string WriteConfig(string directory, int port)
        {
            Directory.CreateDirectory(Path.Combine(directory, "points"));
            File.WriteAllText(Path.Combine(directory, "points", "plc1.json"),
                "{\"tags\":[" +
                "{\"name\":\"Speed\",\"address\":\"HR0\",\"type\":\"Int16\",\"writable\":true}," +
                "{\"name\":\"Running\",\"address\":\"C0\",\"type\":\"Bool\"}," +
                "{\"name\":\"Limit\",\"address\":\"HR1\",\"type\":\"Int16\"}" +
                "]}");
            var config = "{\"devices\":[{\"name\":\"plc1\",\"protocol\":\"modbus-tcp\",\"deviceId\":\"plc1\"," +
                "\"pointsFile\":\"points/plc1.json\",\"enabled\":true," +
                "\"runtime\":{\"pollingIntervalMilliseconds\":200,\"reconnectDelayMilliseconds\":500," +
                "\"operationTimeoutMilliseconds\":1500,\"reportOnChangeOnly\":false}," +
                "\"settings\":{\"host\":\"127.0.0.1\",\"port\":" + port + ",\"slaveId\":1," +
                "\"deviceProfile\":\"generic-modbus\",\"connectTimeoutMilliseconds\":500}}]}";
            var config_path = Path.Combine(directory, "devices.json");
            File.WriteAllText(config_path, config);
            return config_path;
        }

        private static string CreateDirectory()
        {
            var path = Path.Combine(Path.GetTempPath(), "indulink-cli-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        private static int FreePort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        private static async Task<(int ExitCode, string Stdout, string Stderr)> RunProcessAsync(string file_name, params string[] args)
        {
            var start_info = new ProcessStartInfo(file_name)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            foreach (var argument in args) start_info.ArgumentList.Add(argument);
            using var process = Process.Start(start_info) ?? throw new InvalidOperationException("无法启动进程：" + file_name);
            var stdout_task = process.StandardOutput.ReadToEndAsync();
            var stderr_task = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(60));
            return (process.ExitCode, await stdout_task, await stderr_task);
        }

        private static string FindRepoRoot()
        {
            var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "Total.sln"))) return directory.FullName;
                directory = directory.Parent;
            }
            return null;
        }

        private static short ReadSimulatorInt16(ModbusTcpSimulator simulator, string address)
        {
            return (short)simulator.ReadValues().Single(value => value.Address == address).Value;
        }

        private static bool ReadSimulatorBool(ModbusTcpSimulator simulator, string address)
        {
            return (bool)simulator.ReadValues().Single(value => value.Address == address).Value;
        }
    }
}
