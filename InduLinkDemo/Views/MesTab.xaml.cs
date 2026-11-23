using System;
using System.Globalization;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using InduLinkDemo.Helpers;
using InduLinkDemo.Services;
using InduLink.Mes;

namespace InduLinkDemo.Views
{
    /// <summary>使用可编辑 JSON 配置和原始 JSON 报文演示 MES HTTP API。</summary>
    public partial class MesTab : UserControl
    {
        private DemoAppContext _ctx;
        private IMesHttpClient _httpClient;
        private IMesJsonReceiver _receiver;
        private MesDemoClientConfiguration _clientConfiguration;
        private CancellationTokenSource _sendCancellation;
        private bool _initialized;

        public MesTab()
        {
            InitializeComponent();
        }

        public void Initialize(DemoAppContext ctx)
        {
            _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
            ApplySavedState();
            UpdateClientState(false, "配置未应用");
            UpdateReceiverState(false, "未启动");
        }

        private void ConfigJsonTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_initialized || _httpClient == null) return;
            ResetClient();
            UpdateClientState(false, "配置已修改，请重新应用");
        }

        private void LoadStationTemplateButton_Click(object sender, RoutedEventArgs e)
        {
            if (MesStationTemplateBox.SelectedItem is not ComboBoxItem { Tag: string template }) return;

            var (configuration, payload) = MesStationTemplates.Create(template, DateTime.Now);
            ResetClient();
            MesConfigJsonTextBox.Text = configuration;
            MesPayloadJsonTextBox.Text = payload;
            UpdateClientState(false, "模板已载入，请填写地址和报文字段");
        }

        private void FormatConfigButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                MesDemoJson.ParseConfiguration(MesConfigJsonTextBox.Text);
                MesConfigJsonTextBox.Text = MesDemoJson.FormatObject(MesConfigJsonTextBox.Text);
                _ctx.SetHeaderStatus("MES HTTP 配置 JSON 校验通过", Brushes.LightGreen);
            }
            catch (Exception ex) { _ctx.HandleError("MES HTTP 配置 JSON 无效。", ex, true); }
        }

        private void ApplyConfigButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var configuration = MesDemoJson.ParseConfiguration(MesConfigJsonTextBox.Text);
                ResetClient();
                _httpClient = new MesHttpClient(configuration.Options, _ctx.SdkLogger);
                _clientConfiguration = configuration;
                UpdateClientState(true, "HTTP JSON 配置已应用");
                _ctx.SetHeaderStatus("MES HTTP JSON 配置已应用（未发送请求）", Brushes.LightGreen);
            }
            catch (Exception ex)
            {
                ResetClient();
                UpdateClientState(false, "配置应用失败");
                _ctx.HandleError("MES HTTP 配置应用失败。", ex, true);
            }
        }

        private void ResetConfigButton_Click(object sender, RoutedEventArgs e)
        {
            ResetClient();
            MesConfigJsonTextBox.Text = MesDemoJson.CreateDefaultConfiguration();
            UpdateClientState(false, "已恢复默认，等待应用");
            _ctx.SetHeaderStatus("MES HTTP 配置已恢复默认，尚未应用", Brushes.Khaki);
        }

        private void FormatPayloadButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                MesPayloadJsonTextBox.Text = MesDemoJson.FormatObject(MesPayloadJsonTextBox.Text);
                _ctx.SetHeaderStatus("MES 上传报文 JSON 校验通过", Brushes.LightGreen);
            }
            catch (Exception ex) { _ctx.HandleError("MES 上传报文 JSON 无效。", ex, true); }
        }

        private async void ReceiverConfigJsonTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_initialized || _receiver == null) return;
            await StopReceiverAsync();
            UpdateReceiverState(false, "配置已修改，请重新启动");
        }

        private void FormatReceiverConfigButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                MesReceiverConfigJsonTextBox.Text = MesDemoJson.FormatReceiverConfiguration(
                    MesReceiverConfigJsonTextBox.Text);
                _ctx.SetHeaderStatus("MES 接收配置 JSON 校验通过", Brushes.LightGreen);
            }
            catch (Exception ex) { _ctx.HandleError("MES 接收配置 JSON 无效。", ex, true); }
        }

        private async void StartReceiverButton_Click(object sender, RoutedEventArgs e)
        {
            MesJsonReceiver receiver = null;
            try
            {
                var config = MesDemoJson.ParseReceiverConfiguration(MesReceiverConfigJsonTextBox.Text);
                await StopReceiverAsync();
                receiver = new MesJsonReceiver(
                    config.Options,
                    (request, token) =>
                    {
                        Dispatcher.BeginInvoke(new Action(() => DisplayReceivedJson(request)));
                        return Task.FromResult(new MesJsonReceiveResponse
                        {
                            StatusCode = config.ResponseStatusCode,
                            Json = config.ResponseJson,
                        });
                    },
                    _ctx.SdkLogger);
                await receiver.StartAsync(CancellationToken.None);
                _receiver = receiver;
                receiver = null;
                UpdateReceiverState(true, "正在监听 " + config.Options.ListenPrefix);
                _ctx.SetHeaderStatus("MES HTTP JSON 接收器已启动", Brushes.LightGreen);
            }
            catch (Exception ex)
            {
                receiver?.Dispose();
                UpdateReceiverState(false, "启动失败");
                _ctx.HandleError(
                    "MES HTTP JSON 接收器启动失败。监听非本机地址时请检查 Windows URL ACL。",
                    ex,
                    true);
            }
        }

        private async void StopReceiverButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await StopReceiverAsync();
                UpdateReceiverState(false, "已停止");
                _ctx.SetHeaderStatus("MES HTTP JSON 接收器已停止", Brushes.Khaki);
            }
            catch (Exception ex) { _ctx.HandleError("MES HTTP JSON 接收器停止失败。", ex, true); }
        }

        private void DisplayReceivedJson(MesJsonReceiveRequest request)
        {
            MesReceivedEndpointTextBlock.Text = request.Endpoint;
            MesReceivedRemoteTextBlock.Text = request.RemoteEndPoint ?? "（未知）";
            MesReceivedContentTypeTextBlock.Text = request.ContentType ?? "（未提供）";
            MesReceivedAtTextBlock.Text = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture);
            MesReceivedBodyTextBox.Text = request.Body ?? string.Empty;
            _ctx.SetHeaderStatus("收到 MES HTTP JSON: " + request.Endpoint, Brushes.LightGreen);
        }

        private async void SendJsonButton_Click(object sender, RoutedEventArgs e)
        {
            var client = _httpClient;
            var configuration = _clientConfiguration;
            if (client == null || _sendCancellation != null) return;

            using var cancellation = new CancellationTokenSource();
            _sendCancellation = cancellation;
            try
            {
                MesResponseEndpointTextBlock.Text = configuration.Endpoint;
                MesHttpStatusTextBlock.Text = "请求中...";
                MesHttpStatusTextBlock.Foreground = Brushes.DimGray;
                MesBusinessResultTextBlock.Text = "（等待响应）";
                MesBusinessResultTextBlock.Foreground = Brushes.DimGray;
                MesContentTypeTextBlock.Text = "（等待响应）";
                MesReasonPhraseTextBlock.Text = "（等待响应）";
                MesResponseBodyTextBox.Clear();
                MesSendButton.IsEnabled = false;

                var response = await client.SendJsonAsync(
                    configuration.Endpoint,
                    MesPayloadJsonTextBox.Text,
                    cancellation.Token);

                // 配置修改会替换客户端，旧请求的回包不能覆盖新请求的状态。
                if (cancellation.IsCancellationRequested) return;

                MesHttpStatusTextBlock.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} ({1})",
                    response.StatusCode,
                    response.IsSuccessStatusCode ? "成功" : "失败");
                MesHttpStatusTextBlock.Foreground = response.IsSuccessStatusCode
                    ? Brushes.ForestGreen
                    : Brushes.IndianRed;
                MesContentTypeTextBlock.Text = response.ContentType ?? "（未提供）";
                MesReasonPhraseTextBlock.Text = response.ReasonPhrase ?? "（未提供）";
                MesResponseBodyTextBox.Text = response.Body ?? string.Empty;
                DisplayBusinessResult(configuration, response);
            }
            catch (Exception) when (cancellation.IsCancellationRequested) { }
            catch (OperationCanceledException)
            {
                DisplaySendFailure("请求超时", "结果未确认，请核对 MES 记录后再发送");
            }
            catch (HttpRequestException ex)
            {
                DisplaySendFailure("通信失败", "结果未确认，请核对 MES 记录后再发送");
                _ctx.HandleError("MES HTTP 通信失败。", ex, false);
            }
            catch (Exception ex)
            {
                DisplaySendFailure("请求失败", "（未确认）");
                _ctx.HandleError("MES HTTP JSON 发送失败。", ex, true);
            }
            finally
            {
                if (ReferenceEquals(_sendCancellation, cancellation))
                {
                    _sendCancellation = null;
                    MesSendButton.IsEnabled = _httpClient != null;
                }
            }
        }

        private void DisplayBusinessResult(MesDemoClientConfiguration configuration, MesJsonResponse response)
        {
            var (code, message) = response.ReadBusinessResult(configuration.BusinessCodeField);
            bool success = response.IsSuccessStatusCode;
            string status = "（未配置业务码）";
            if (!success)
            {
                status = "HTTP 响应失败，业务结果未确认";
            }
            else if (!string.IsNullOrEmpty(configuration.BusinessCodeField))
            {
                success = string.Equals(code, configuration.BusinessSuccessCode, StringComparison.Ordinal);
                if (code == null)
                    status = "回包缺少有效业务码，结果未确认";
                else
                    status = (success ? "业务成功" : "业务拒绝") + "（" + code + "）";
            }
            if (!string.IsNullOrWhiteSpace(message))
                status += " " + message;
            MesBusinessResultTextBlock.Text = status;
            MesBusinessResultTextBlock.Foreground = success ? Brushes.DimGray : Brushes.IndianRed;
            _ctx.SetHeaderStatus("MES HTTP " + response.StatusCode + " " + status, success ? Brushes.LightGreen : Brushes.Khaki);
        }

        private void DisplaySendFailure(string httpStatus, string businessStatus)
        {
            MesHttpStatusTextBlock.Text = httpStatus;
            MesHttpStatusTextBlock.Foreground = Brushes.IndianRed;
            MesBusinessResultTextBlock.Text = businessStatus;
            MesBusinessResultTextBlock.Foreground = Brushes.IndianRed;
            MesContentTypeTextBlock.Text = "（未取得响应）";
            MesReasonPhraseTextBlock.Text = "（未取得响应）";
            _ctx.SetHeaderStatus("MES " + httpStatus, Brushes.Khaki);
        }

        private void ResetClient()
        {
            var client = _httpClient;
            _httpClient = null;
            _clientConfiguration = null;
            var cancellation = _sendCancellation;
            _sendCancellation = null;
            if (cancellation != null)
            {
                cancellation.Cancel();
                DisplaySendFailure("请求已取消", "结果未确认，请核对 MES 记录后再发送");
            }
            client?.Dispose();
            if (_initialized) UpdateClientState(false, "配置未应用");
        }

        public async Task ResetAllAsync()
        {
            await StopReceiverAsync();
            if (_initialized) UpdateReceiverState(false, "已停止");
            ResetClient();
        }

        private async Task StopReceiverAsync()
        {
            var receiver = _receiver;
            _receiver = null;
            if (receiver == null) return;
            try { await receiver.StopAsync(CancellationToken.None); }
            finally { receiver.Dispose(); }
        }

        public void SaveState()
        {
            if (!_initialized) return;
            var state = _ctx.UiState.Mes ?? (_ctx.UiState.Mes = new MesUiState());
            state.ConfigJson = MesConfigJsonTextBox.Text;
            state.RequestJson = MesPayloadJsonTextBox.Text;
            state.ReceiverConfigJson = MesReceiverConfigJsonTextBox.Text;
        }

        private void ApplySavedState()
        {
            var state = _ctx.UiState.Mes ?? new MesUiState();
            MesConfigJsonTextBox.Text = string.IsNullOrWhiteSpace(state.ConfigJson)
                ? MesDemoJson.CreateDefaultConfiguration()
                : state.ConfigJson;
            MesPayloadJsonTextBox.Text = string.IsNullOrWhiteSpace(state.RequestJson)
                ? MesDemoJson.CreateDefaultRequest()
                : state.RequestJson;
            MesReceiverConfigJsonTextBox.Text = string.IsNullOrWhiteSpace(state.ReceiverConfigJson)
                ? MesDemoJson.CreateDefaultReceiverConfiguration()
                : state.ReceiverConfigJson;
            _initialized = true;
        }

        private void UpdateClientState(bool ready, string text)
        {
            MesStatusTextBlock.Text = text;
            MesStatusTextBlock.Foreground = ready ? Brushes.ForestGreen : Brushes.IndianRed;
            MesSendButton.IsEnabled = ready;
        }

        private void UpdateReceiverState(bool running, string text)
        {
            MesReceiverStatusTextBlock.Text = text;
            MesReceiverStatusTextBlock.Foreground = running ? Brushes.ForestGreen : Brushes.IndianRed;
            MesReceiverStartButton.IsEnabled = !running;
            MesReceiverStopButton.IsEnabled = running;
        }

    }
}
