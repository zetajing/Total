namespace TcpSample;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null!;
    private Label title = null!;
    private Label status = null!;
    private Label host_label = null!;
    private TextBox host = null!;
    private Label port_label = null!;
    private Label mode_label = null!;
    private Label length_label = null!;
    private NumericUpDown port = null!;
    private ComboBox mode = null!;
    private NumericUpDown length = null!;
    private Button start = null!;
    private Button stop = null!;
    private Label peer_label = null!;
    private ComboBox peers = null!;
    private CheckBox reconnect = null!;
    private Label counters = null!;
    private Label log_label = null!;
    private Button clear = null!;
    private TextBox log = null!;
    private TextBox input = null!;
    private CheckBox hex = null!;
    private Button send = null!;
    private Label hint = null!;
    private System.Windows.Forms.Timer refresh = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        title = new Label();
        status = new Label();
        host_label = new Label();
        host = new TextBox();
        port_label = new Label();
        mode_label = new Label();
        length_label = new Label();
        port = new NumericUpDown();
        mode = new ComboBox();
        length = new NumericUpDown();
        start = new Button();
        stop = new Button();
        peer_label = new Label();
        peers = new ComboBox();
        reconnect = new CheckBox();
        counters = new Label();
        log_label = new Label();
        clear = new Button();
        log = new TextBox();
        input = new TextBox();
        hex = new CheckBox();
        send = new Button();
        hint = new Label();
        refresh = new System.Windows.Forms.Timer(components);
        SuspendLayout();

        title.Location = new Point(20, 15);
        title.Size = new Size(340, 38);
        title.Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold);
        title.Text = "TCP 消息调试";
        status.Location = new Point(365, 15);
        status.Size = new Size(513, 36);
        status.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        status.TextAlign = ContentAlignment.MiddleRight;
        status.ForeColor = Color.FromArgb(0, 103, 102);

        host_label.Location = new Point(22, 60);
        host_label.Size = new Size(216, 22);
        host.Location = new Point(22, 84);
        host.Size = new Size(216, 27);
        host.Text = "127.0.0.1";
        port_label.Location = new Point(250, 60);
        port_label.Size = new Size(94, 22);
        port_label.Text = "端口";
        mode_label.Location = new Point(356, 60);
        mode_label.Size = new Size(179, 22);
        mode_label.Text = "分帧方式";
        length_label.Location = new Point(547, 60);
        length_label.Size = new Size(108, 22);
        length_label.Text = "固定字节数";
        port.Location = new Point(250, 84);
        port.Size = new Size(94, 27);
        port.Minimum = 1;
        port.Maximum = 65535;
        port.Value = 9000;
        mode.Location = new Point(356, 84);
        mode.Size = new Size(179, 27);
        mode.DropDownStyle = ComboBoxStyle.DropDownList;
        mode.Items.AddRange(new object[] { "CRLF 结束", "LF 结束", "固定长度", "2 字节大端长度", "4 字节大端长度", "原始字节块" });
        length.Location = new Point(547, 84);
        length.Size = new Size(108, 27);
        length.Minimum = 1;
        length.Maximum = 65536;
        length.Value = 8;
        start.Location = new Point(676, 80);
        start.Size = new Size(98, 36);
        start.BackColor = Color.FromArgb(0, 102, 127);
        start.ForeColor = Color.White;
        start.FlatStyle = FlatStyle.Flat;
        stop.Location = new Point(784, 80);
        stop.Size = new Size(94, 36);
        stop.Text = "停止";

        peer_label.Location = new Point(22, 133);
        peer_label.Size = new Size(90, 25);
        peer_label.Text = "发送目标";
        peers.Location = new Point(112, 130);
        peers.Size = new Size(232, 28);
        peers.DropDownStyle = ComboBoxStyle.DropDownList;
        reconnect.Location = new Point(22, 130);
        reconnect.Size = new Size(285, 28);
        reconnect.Text = "断线自动重连（间隔 3 秒）";
        counters.Location = new Point(355, 130);
        counters.Size = new Size(523, 27);
        counters.TextAlign = ContentAlignment.MiddleRight;
        counters.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        log_label.Location = new Point(22, 179);
        log_label.Size = new Size(600, 28);
        log_label.Text = "消息记录    /    仅在本窗口显示，最多保留 500 行";
        clear.Location = new Point(784, 170);
        clear.Size = new Size(94, 32);
        clear.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        clear.Text = "清空";
        log.Location = new Point(22, 209);
        log.Size = new Size(856, 246);
        log.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        log.ReadOnly = true;
        log.Multiline = true;
        log.WordWrap = false;
        log.ScrollBars = ScrollBars.Both;
        log.BackColor = Color.FromArgb(24, 39, 57);
        log.ForeColor = Color.FromArgb(214, 240, 241);
        log.Font = new Font("Consolas", 11F);
        input.Location = new Point(22, 475);
        input.Size = new Size(632, 28);
        input.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        input.PlaceholderText = "输入正文，例如 ABC001";
        hex.Location = new Point(667, 474);
        hex.Size = new Size(107, 28);
        hex.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        hex.Text = "HEX 模式";
        send.Location = new Point(784, 470);
        send.Size = new Size(94, 36);
        send.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        send.Text = "发送";
        hint.Location = new Point(22, 520);
        hint.Size = new Size(856, 34);
        hint.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        hint.Text = "UTF-8 文本或 HEX（41 42）。帧头、结束符自动添加，双方须使用相同的分帧方式。";
        refresh.Interval = 150;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(900, 560);
        MinimumSize = new Size(920, 560);
        Font = new Font("Microsoft YaHei UI", 10F);
        ForeColor = Color.FromArgb(24, 47, 66);
        BackColor = Color.FromArgb(242, 246, 250);
        Controls.AddRange(new Control[] { title, status, host_label, host, port_label, port, mode_label, mode, length_label, length,
            start, stop, peer_label, peers, reconnect, counters, log_label, clear, log, input, hex, send, hint });
        StartPosition = FormStartPosition.CenterScreen;
        ResumeLayout(false);
        PerformLayout();
    }
}
