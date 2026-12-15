namespace S7WinForms;

partial class MainForm
{
    // 布局由设计器维护，通信逻辑集中在 MainForm.cs。
    private void InitializeComponent()
    {
        title_label = new Label();
        cpu_label = new Label();
        cpu_box = new ComboBox();
        host_label = new Label();
        host_box = new TextBox();
        address_label = new Label();
        address_box = new TextBox();
        start_button = new Button();
        stop_button = new Button();
        value_label = new Label();
        status_label = new Label();
        retry_box = new CheckBox();
        SuspendLayout();

        retry_box.AutoSize = true;
        retry_box.Location = new Point(298, 25);
        retry_box.Name = "retry_box";
        retry_box.TabIndex = 11;
        retry_box.Text = "断线后自动重连";


        title_label.Location = new Point(24, 16);
        title_label.Name = "title_label";
        title_label.Size = new Size(256, 40);
        title_label.TabIndex = 0;
        title_label.Text = "S7  单点采集";
        title_label.Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold);
        title_label.TextAlign = ContentAlignment.MiddleLeft;

        cpu_label.Location = new Point(24, 78);
        cpu_label.Name = "cpu_label";
        cpu_label.Size = new Size(106, 30);
        cpu_label.TabIndex = 1;
        cpu_label.Text = "PLC 型号";
        cpu_label.TextAlign = ContentAlignment.MiddleLeft;

        cpu_box.Location = new Point(140, 78);
        cpu_box.Name = "cpu_box";
        cpu_box.Size = new Size(343, 30);
        cpu_box.TabIndex = 2;

        host_label.Location = new Point(24, 126);
        host_label.Name = "host_label";
        host_label.Size = new Size(106, 30);
        host_label.TabIndex = 3;
        host_label.Text = "PLC 地址";
        host_label.TextAlign = ContentAlignment.MiddleLeft;

        host_box.Location = new Point(140, 126);
        host_box.Name = "host_box";
        host_box.Size = new Size(343, 30);
        host_box.TabIndex = 4;

        address_label.Location = new Point(24, 174);
        address_label.Name = "address_label";
        address_label.Size = new Size(106, 30);
        address_label.TabIndex = 5;
        address_label.Text = "REAL 点位";
        address_label.TextAlign = ContentAlignment.MiddleLeft;

        address_box.Location = new Point(140, 174);
        address_box.Name = "address_box";
        address_box.Size = new Size(343, 30);
        address_box.TabIndex = 6;
        address_box.Text = "DB1.DBD8";

        start_button.Location = new Point(24, 232);
        start_button.Name = "start_button";
        start_button.Size = new Size(222, 43);
        start_button.TabIndex = 7;
        start_button.Text = "连接并采集";

        stop_button.Location = new Point(261, 232);
        stop_button.Name = "stop_button";
        stop_button.Size = new Size(222, 43);
        stop_button.TabIndex = 8;
        stop_button.Text = "停止并断开";

        value_label.Location = new Point(24, 302);
        value_label.Name = "value_label";
        value_label.Size = new Size(459, 67);
        value_label.TabIndex = 9;
        value_label.Text = "—";
        value_label.Font = new Font("Microsoft YaHei UI", 24F, FontStyle.Bold);
        value_label.TextAlign = ContentAlignment.MiddleCenter;

        status_label.Location = new Point(24, 381);
        status_label.Name = "status_label";
        status_label.Size = new Size(459, 75);
        status_label.TabIndex = 10;
        status_label.Text = "只读模式，每次读取后等待 1 秒。";
        status_label.TextAlign = ContentAlignment.MiddleLeft;
        cpu_box.DropDownStyle = ComboBoxStyle.DropDownList;
        cpu_box.Items.AddRange(new object[] { "S7-1200", "S7-1500" });
        host_box.PlaceholderText = "请输入 IP 地址";
        start_button.BackColor = Color.Teal;
        start_button.ForeColor = Color.White;
        start_button.FlatStyle = FlatStyle.Flat;
        start_button.Click += StartReading;
        stop_button.Enabled = false;
        stop_button.Click += StopReading;
        value_label.BackColor = Color.WhiteSmoke;
        value_label.ForeColor = Color.Teal;
        status_label.AutoEllipsis = true;

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(508, 474);
        Font = new Font("Microsoft YaHei UI", 10F);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "InduLink  ·  S7 只读示例";
        FormClosing += RequestClose;
        Controls.Add(retry_box);
        Controls.Add(title_label);
        Controls.Add(cpu_label);
        Controls.Add(cpu_box);
        Controls.Add(host_label);
        Controls.Add(host_box);
        Controls.Add(address_label);
        Controls.Add(address_box);
        Controls.Add(start_button);
        Controls.Add(stop_button);
        Controls.Add(value_label);
        Controls.Add(status_label);
        ResumeLayout(false);
        PerformLayout();
    }

    private CheckBox retry_box;
    private Label title_label;
    private Label cpu_label;
    private ComboBox cpu_box;
    private Label host_label;
    private TextBox host_box;
    private Label address_label;
    private TextBox address_box;
    private Button start_button;
    private Button stop_button;
    private Label value_label;
    private Label status_label;
}
