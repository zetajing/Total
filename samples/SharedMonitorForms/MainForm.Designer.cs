namespace DeviceSample;

partial class MainForm
{
    private TextBox endpoint = new();
    private TextBox address = new();
    private TextBox payload = new();
    private ComboBox target = new();
    private Button start = new();
    private Button stop = new();
    private Button send = new();
    private Button alternate = new();
    private ListBox history = new();
    private Label hint = new();

    private void InitializeComponent()
    {
        SuspendLayout();
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(800, 500);
        MinimumSize = new Size(804, 450);
        hint.SetBounds(16, 12, 760, 32);
        endpoint.SetBounds(16, 48, 310, 28);
        address.SetBounds(338, 48, 210, 28);
        start.SetBounds(560, 44, 100, 32);
        start.Text = "启动";
        stop.SetBounds(670, 44, 100, 32);
        stop.Text = "停止";
        payload.SetBounds(16, 92, 310, 28);
        payload.Text = "TEST-001";
        target.SetBounds(338, 92, 210, 28);
        target.DropDownStyle = ComboBoxStyle.DropDownList;
        send.SetBounds(560, 88, 100, 32);
        send.Text = "发送";
        alternate.SetBounds(670, 88, 100, 32);
        alternate.Text = "广播";
        history.SetBounds(16, 138, 760, 340);
        history.HorizontalScrollbar = true;
        history.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        Controls.AddRange(new Control[] { hint, endpoint, address, start, stop, payload, target, send, alternate, history });
        ResumeLayout(false);
        PerformLayout();
    }
}
