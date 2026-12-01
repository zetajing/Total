using IndustrialCommSdk.Abstractions;
using IndustrialCommSdk.Protocols.S7;
using S7.Net;
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using SdkDataType = IndustrialCommSdk.Abstractions.DataType;

namespace S7time
{
    public partial class Form1 : Form
    {
        private readonly CancellationTokenSource _formClosed = new CancellationTokenSource();
        private SiemensS7Client _client;
        private bool _operationInProgress;

        public Form1()
        {
            InitializeComponent();
        }

        private async void connect_Click(object sender, EventArgs e)
        {
            if (_operationInProgress) return;

            var cancellationToken = _formClosed.Token;
            SetOperationInProgress(true);
            try
            {
                _client?.Dispose();

                _client = new SiemensS7Client(
                    new SiemensS7ClientOptions
                    {
                        DeviceId = "s7time",
                        Host = ip.Text.Trim(),
                        CpuType = CpuType.S71200,
                        Rack = 0,
                        Slot = 1,
                        ConnectTimeoutMilliseconds = 5000,
                        OperationTimeoutMilliseconds = 5000
                    });

                await _client.ConnectAsync(cancellationToken);

                if (!cancellationToken.IsCancellationRequested)
                    logview.AppendText("连接成功\r\n");
            }
            catch (Exception ex)
            {
                if (cancellationToken.IsCancellationRequested) return;

                _client?.Dispose();
                _client = null;
                logview.AppendText("连接失败：" + ex.Message + "\r\n");
            }
            finally
            {
                if (!cancellationToken.IsCancellationRequested)
                    SetOperationInProgress(false);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _formClosed.Cancel();
            _client?.Dispose();
            _formClosed.Dispose();
            base.OnFormClosed(e);
        }

        private async void read_Click(object sender, EventArgs e)
        {
            if (_operationInProgress) return;

            var client = _client;
            if (client == null || !client.IsConnected)
            {
                MessageBox.Show("请先连接 PLC");
                return;
            }

            var cancellationToken = _formClosed.Token;
            SetOperationInProgress(true);
            try
            {
                SdkDataType dataType;
                ushort length = 1;

                switch (type.Text.Trim().ToLowerInvariant())
                {
                    case "bool":
                        dataType = SdkDataType.Bool;
                        break;

                    case "string":
                        dataType = SdkDataType.S7String;
                        length = 60;
                        break;

                    case "int":
                        dataType = SdkDataType.Int16;
                        break;

                    default:
                        MessageBox.Show("不支持的数据类型：" + type.Text);
                        return;
                }

                var readRequest = new ReadRequest(client.DeviceId, read_address.Text.Trim(), dataType, length);
                var writeRequest = new WriteRequest(client.DeviceId, write_address.Text.Trim(), SdkDataType.Bool, true);

                var totalWatch = Stopwatch.StartNew();
                var readWatch = Stopwatch.StartNew();
                var readResult = await client.ReadAsync(readRequest, cancellationToken);
                readWatch.Stop();

                if (cancellationToken.IsCancellationRequested) return;

                if (readResult.Quality != QualityStatus.Good)
                {
                    MessageBox.Show("读取失败：" + readResult.ErrorMessage);
                    return;
                }

                var delayWatch = Stopwatch.StartNew();
                await Task.Delay(50, cancellationToken);
                delayWatch.Stop();

                if (cancellationToken.IsCancellationRequested) return;

                var writeWatch = Stopwatch.StartNew();
                await client.WriteAsync(writeRequest, cancellationToken);
                writeWatch.Stop();

                if (cancellationToken.IsCancellationRequested) return;

                totalWatch.Stop();

                logview.AppendText(
                    string.Format(
                        "[{0:HH:mm:ss.fff}] 读取值={1}，读取耗时={2:F3}ms，等待={3:F3}ms，写入耗时={4:F3}ms，通信耗时={5:F3}ms，总耗时={6:F3}ms{7}",
                        DateTime.Now,
                        readResult.Value,
                        readWatch.Elapsed.TotalMilliseconds,
                        delayWatch.Elapsed.TotalMilliseconds,
                        writeWatch.Elapsed.TotalMilliseconds,
                        readWatch.Elapsed.TotalMilliseconds + writeWatch.Elapsed.TotalMilliseconds,
                        totalWatch.Elapsed.TotalMilliseconds,
                        Environment.NewLine));
            }
            catch (Exception ex)
            {
                if (!cancellationToken.IsCancellationRequested)
                    logview.AppendText("错误：" + ex.Message + Environment.NewLine);
            }
            finally
            {
                if (!cancellationToken.IsCancellationRequested)
                    SetOperationInProgress(false);
            }
        }

        private void SetOperationInProgress(bool value)
        {
            _operationInProgress = value;
            connect.Enabled = !value;
            read.Enabled = !value;
        }
    }
}
