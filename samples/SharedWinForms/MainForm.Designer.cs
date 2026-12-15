namespace ProtocolSample;

partial class MainForm
{
    // 仅布局和事件绑定由设计器维护，每个协议的参数放在 Protocol.cs。
    private void InitializeComponent()
    {
        title_label = new Label();
        host_label = new Label();
        host_box = new TextBox();
        number_label = new Label();
        number_box = new NumericUpDown();
        address_label = new Label();
        address_box = new TextBox();
        hint_label = new Label();
        start_button = new Button();
        stop_button = new Button();
        result_box = new TextBox();
        status_label = new Label();
        ((System.ComponentModel.ISupportInitialize)number_box).BeginInit();
        SuspendLayout();

        title_label.Location = new Point(24, 14);
        title_label.Name = "title_label";
        title_label.Size = new Size(550, 42);
        title_label.TabIndex = 0;
        title_label.Text = "协议采集";
        title_label.TextAlign = ContentAlignment.MiddleLeft;

        host_label.Location = new Point(24, 75);
        host_label.Name = "host_label";
        host_label.Size = new Size(127, 33);
        host_label.TabIndex = 1;
        host_label.Text = "连接目标";
        host_label.TextAlign = ContentAlignment.MiddleLeft;

        host_box.Location = new Point(154, 75);
        host_box.Name = "host_box";
        host_box.Size = new Size(400, 33);
        host_box.TabIndex = 2;

        number_label.Location = new Point(24, 124);
        number_label.Name = "number_label";
        number_label.Size = new Size(127, 33);
        number_label.TabIndex = 3;
        number_label.Text = "端口";
        number_label.TextAlign = ContentAlignment.MiddleLeft;

        number_box.Location = new Point(154, 124);
        number_box.Name = "number_box";
        number_box.Size = new Size(400, 33);
        number_box.TabIndex = 4;

        address_label.Location = new Point(24, 173);
        address_label.Name = "address_label";
        address_label.Size = new Size(127, 33);
        address_label.TabIndex = 5;
        address_label.Text = "点位地址";
        address_label.TextAlign = ContentAlignment.MiddleLeft;

        address_box.Location = new Point(154, 173);
        address_box.Name = "address_box";
        address_box.Size = new Size(400, 33);
        address_box.TabIndex = 6;

        hint_label.Location = new Point(24, 214);
        hint_label.Name = "hint_label";
        hint_label.Size = new Size(530, 62);
        hint_label.TabIndex = 7;
        hint_label.TextAlign = ContentAlignment.MiddleLeft;

        start_button.Location = new Point(24, 285);
        start_button.Name = "start_button";
        start_button.Size = new Size(256, 44);
        start_button.TabIndex = 8;
        start_button.Text = "连接并读取";

        stop_button.Location = new Point(298, 285);
        stop_button.Name = "stop_button";
        stop_button.Size = new Size(256, 44);
        stop_button.TabIndex = 9;
        stop_button.Text = "停止并断开";

        result_box.Location = new Point(24, 350);
        result_box.Name = "result_box";
        result_box.Size = new Size(530, 92);
        result_box.TabIndex = 10;

        status_label.Location = new Point(24, 450);
        status_label.Name = "status_label";
        status_label.Size = new Size(530, 74);
        status_label.TabIndex = 11;
        status_label.Text = "等待输入连接目标。";
        status_label.TextAlign = ContentAlignment.MiddleLeft;
        title_label.Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold);
        number_box.Maximum = 65535;
        number_box.Minimum = 1;
        start_button.FlatStyle = FlatStyle.Flat;
        start_button.BackColor = Color.Teal;
        start_button.ForeColor = Color.White;
        start_button.Click += StartReading;
        stop_button.Enabled = false;
        stop_button.Click += StopReading;
        result_box.Multiline = true;
        result_box.ReadOnly = true;
        result_box.ScrollBars = ScrollBars.Vertical;
        result_box.BackColor = Color.WhiteSmoke;
        result_box.ForeColor = Color.Teal;
        result_box.Font = new Font("Microsoft YaHei UI", 13F);
        result_box.Size = new Size(530, 92);
        status_label.AutoEllipsis = true;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(578, 536);
        Font = new Font("Microsoft YaHei UI", 10F);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        FormClosing += RequestClose;
        Controls.Add(title_label);
        Controls.Add(host_label);
        Controls.Add(host_box);
        Controls.Add(number_label);
        Controls.Add(number_box);
        Controls.Add(address_label);
        Controls.Add(address_box);
        Controls.Add(hint_label);
        Controls.Add(start_button);
        Controls.Add(stop_button);
        Controls.Add(result_box);
        Controls.Add(status_label);
        ((System.ComponentModel.ISupportInitialize)number_box).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    private Label title_label;
    private Label host_label;
    private TextBox host_box;
    private Label number_label;
    private NumericUpDown number_box;
    private Label address_label;
    private TextBox address_box;
    private Label hint_label;
    private Button start_button;
    private Button stop_button;
    private TextBox result_box;
    private Label status_label;
}
