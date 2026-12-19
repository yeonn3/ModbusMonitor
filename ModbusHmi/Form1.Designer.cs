#nullable enable
using ModbusHmi.Controls;
using OxyPlot.WindowsForms;

namespace ModbusHmi;

partial class Form1
{
    private System.ComponentModel.IContainer? components = null;

    // Layout containers
    private TableLayoutPanel tlpRoot = null!;
    private PastelCardPanel pnlTopBar = null!;
    private TableLayoutPanel tlpKpiRow = null!;
    private TableLayoutPanel tlpMainRow = null!;
    private PastelCardPanel pnlAlarmCard = null!;

    // Top bar controls
    private Label lblTitle = null!;
    private Label lblHost = null!;
    private TextBox txtHost = null!;
    private Label lblPort = null!;
    private TextBox txtPort = null!;
    private Button btnConnect = null!;
    private Label lblPlcStatus = null!;
    private Label lblMySqlStatus = null!;

    // KPI Cards
    private PastelCardPanel cardState = null!;
    private Panel accentState = null!;
    private Label lblStateTitle = null!;
    private Label lblStateValue = null!;
    private Label lblStateSub = null!;

    private PastelCardPanel cardTemp = null!;
    private Panel accentTemp = null!;
    private Label lblTempTitle = null!;
    private Label lblTempValue = null!;
    private Label lblTempSub = null!;

    private PastelCardPanel cardRpm = null!;
    private Panel accentRpm = null!;
    private Label lblRpmTitle = null!;
    private Label lblRpmValue = null!;
    private Label lblRpmSub = null!;

    private PastelCardPanel cardParts = null!;
    private Panel accentParts = null!;
    private Label lblPartsTitle = null!;
    private Label lblPartsValue = null!;
    private Label lblPartsSub = null!;

    // Real-time chart card
    private PastelCardPanel pnlChartCard = null!;
    private Label lblChartTitle = null!;
    private PlotView plotView = null!;

    // Machine control card
    private PastelCardPanel pnlControlCard = null!;
    private Label lblControlTitle = null!;
    private Button btnStart = null!;
    private Button btnStop = null!;
    private Button btnEstop = null!;
    private Label lblControlInfo = null!;

    // Alarm Log card
    private Label lblAlarmHeader = null!;
    private Label lblActiveAlarmBadge = null!;
    private Button btnAck = null!;
    private DataGridView dgvAlarms = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();

        var bgPastel = ColorTranslator.FromHtml("#F5F6FA");
        var surfaceWhite = Color.White;
        var textPrimary = ColorTranslator.FromHtml("#1E293B");
        var textMuted = ColorTranslator.FromHtml("#64748B");
        var btnStartColor = ColorTranslator.FromHtml("#A8EFCD");
        var btnStopColor = ColorTranslator.FromHtml("#FDE389");
        var btnEstopColor = ColorTranslator.FromHtml("#FDA6A4");

        SuspendLayout();

        // Form1 settings
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = bgPastel;
        ClientSize = new Size(1240, 800);
        MinimumSize = new Size(1080, 700);
        Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        ForeColor = textPrimary;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Modbus TCP HMI Monitor — PLC Telemetry & Alarm Dashboard";

        // Root 4-row layout
        tlpRoot = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            BackColor = bgPastel,
            ColumnCount = 1,
            RowCount = 4
        };
        tlpRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tlpRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 74F));   // Top connection bar
        tlpRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 122F));  // KPI cards
        tlpRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));   // Chart + Control
        tlpRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 210F));  // Alarm Log

        // ================= ROW 0: TOP BAR =================
        pnlTopBar = new PastelCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 10),
            Padding = new Padding(14, 8, 14, 8),
            BackColor = surfaceWhite
        };

        var tlpTop = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = surfaceWhite
        };
        tlpTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));       // Left: Title + IP/Port + Connect
        tlpTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));  // Flexible gap preventing overlap
        tlpTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));       // Right: PLC & MySQL status pills
        tlpTop.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var flpLeft = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Anchor = AnchorStyles.Left,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = surfaceWhite,
            Margin = new Padding(0),
            Padding = new Padding(0, 4, 12, 0)
        };

        lblTitle = new Label
        {
            Text = "Modbus HMI",
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            ForeColor = textPrimary,
            AutoSize = true,
            Margin = new Padding(0, 5, 14, 0)
        };

        lblHost = new Label
        {
            Text = "IP:",
            ForeColor = textMuted,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 7, 4, 0)
        };

        txtHost = new TextBox
        {
            Text = "127.0.0.1",
            Width = 108,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = bgPastel,
            Font = new Font("Segoe UI", 9.5F),
            Margin = new Padding(0, 4, 8, 0)
        };

        lblPort = new Label
        {
            Text = "Port:",
            ForeColor = textMuted,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 7, 4, 0)
        };

        txtPort = new TextBox
        {
            Text = "5020",
            Width = 58,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = bgPastel,
            Font = new Font("Segoe UI", 9.5F),
            Margin = new Padding(0, 4, 10, 0)
        };

        btnConnect = new Button
        {
            Text = "Connect",
            Width = 104,
            Height = 30,
            FlatStyle = FlatStyle.Flat,
            BackColor = ColorTranslator.FromHtml("#C7D2FE"),
            ForeColor = ColorTranslator.FromHtml("#1E3A8A"),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 2, 0, 0)
        };
        btnConnect.FlatAppearance.BorderSize = 0;

        flpLeft.Controls.AddRange([lblTitle, lblHost, txtHost, lblPort, txtPort, btnConnect]);

        var flpRight = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Anchor = AnchorStyles.Right,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = surfaceWhite,
            Margin = new Padding(0),
            Padding = new Padding(8, 5, 0, 0)
        };

        lblPlcStatus = new Label
        {
            Text = "● PLC: Disconnected",
            AutoSize = true,
            Padding = new Padding(9, 4, 9, 4),
            BackColor = ColorTranslator.FromHtml("#FEE2E2"),
            ForeColor = ColorTranslator.FromHtml("#991B1B"),
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            Margin = new Padding(0, 2, 8, 0)
        };

        lblMySqlStatus = new Label
        {
            Text = "● MySQL: Checking...",
            AutoSize = true,
            Padding = new Padding(9, 4, 9, 4),
            BackColor = ColorTranslator.FromHtml("#FEF3C7"),
            ForeColor = ColorTranslator.FromHtml("#92400E"),
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            Margin = new Padding(0, 2, 0, 0),
            Cursor = Cursors.Hand
        };

        flpRight.Controls.AddRange([lblPlcStatus, lblMySqlStatus]);

        tlpTop.Controls.Add(flpLeft, 0, 0);
        tlpTop.Controls.Add(flpRight, 2, 0);
        pnlTopBar.Controls.Add(tlpTop);

        // ================= ROW 1: KPI CARDS =================
        tlpKpiRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = bgPastel,
            Margin = new Padding(0, 0, 0, 10)
        };
        for (int i = 0; i < 4; i++)
            tlpKpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        tlpKpiRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        (cardState, accentState, lblStateTitle, lblStateValue, lblStateSub) = CreateKpiCard(
            "MACHINE STATE", "OFFLINE", "Holding Reg 0 • Unit ID 1",
            ColorTranslator.FromHtml("#CBD5E1"), new Padding(0, 0, 10, 0));

        (cardTemp, accentTemp, lblTempTitle, lblTempValue, lblTempSub) = CreateKpiCard(
            "TEMPERATURE", "0.0 °C", "High Alarm Threshold: 75.0 °C",
            ColorTranslator.FromHtml("#FDBA74"), new Padding(0, 0, 10, 0));

        (cardRpm, accentRpm, lblRpmTitle, lblRpmValue, lblRpmSub) = CreateKpiCard(
            "MOTOR RPM", "0 RPM", "Holding Reg 2 • Spindle Speed",
            ColorTranslator.FromHtml("#93C5FD"), new Padding(0, 0, 10, 0));

        (cardParts, accentParts, lblPartsTitle, lblPartsValue, lblPartsSub) = CreateKpiCard(
            "PART COUNT", "0 pcs", "Holding Reg 3 • Production Counter",
            ColorTranslator.FromHtml("#C4B5FD"), new Padding(0));

        tlpKpiRow.Controls.Add(cardState, 0, 0);
        tlpKpiRow.Controls.Add(cardTemp, 1, 0);
        tlpKpiRow.Controls.Add(cardRpm, 2, 0);
        tlpKpiRow.Controls.Add(cardParts, 3, 0);

        // ================= ROW 2: CHART + CONTROLS =================
        tlpMainRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = bgPastel,
            Margin = new Padding(0, 0, 0, 10)
        };
        tlpMainRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72F));
        tlpMainRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
        tlpMainRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        // Left: OxyPlot Chart Card
        pnlChartCard = new PastelCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 10, 0),
            Padding = new Padding(14, 10, 14, 10),
            BackColor = surfaceWhite
        };

        lblChartTitle = new Label
        {
            Text = "Real-Time Trend — Temperature (°C) & Motor RPM (Last 60 Points)",
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            ForeColor = textPrimary,
            Dock = DockStyle.Top,
            Height = 26
        };

        plotView = new PlotView
        {
            Dock = DockStyle.Fill,
            BackColor = surfaceWhite
        };

        pnlChartCard.Controls.Add(plotView);
        pnlChartCard.Controls.Add(lblChartTitle);

        // Right: Machine Control Card
        pnlControlCard = new PastelCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            Padding = new Padding(16, 12, 16, 12),
            BackColor = surfaceWhite
        };

        var tlpCtrl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = surfaceWhite
        };
        tlpCtrl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tlpCtrl.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
        tlpCtrl.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        tlpCtrl.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        tlpCtrl.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
        tlpCtrl.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        lblControlTitle = new Label
        {
            Text = "Machine Control (Coils 0 & 1)",
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            ForeColor = textPrimary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        btnStart = CreateControlButton("▶   START", btnStartColor, ColorTranslator.FromHtml("#14532D"));
        btnStop = CreateControlButton("■   STOP", btnStopColor, ColorTranslator.FromHtml("#713F12"));
        btnEstop = CreateControlButton("⚠   E-STOP", btnEstopColor, ColorTranslator.FromHtml("#7F1D1D"));

        lblControlInfo = new Label
        {
            Text = "Last Poll: --:--:-- | Alarm: 0 (Normal)\nMySQL Telemetry: 0 | Alarms: 0\nPLC: Ready\nMySQL: Checking...",
            Dock = DockStyle.Fill,
            BackColor = bgPastel,
            ForeColor = textMuted,
            Font = new Font("Segoe UI", 8.3F),
            Padding = new Padding(10, 6, 10, 6),
            Margin = new Padding(0, 6, 0, 0)
        };

        tlpCtrl.Controls.Add(lblControlTitle, 0, 0);
        tlpCtrl.Controls.Add(btnStart, 0, 1);
        tlpCtrl.Controls.Add(btnStop, 0, 2);
        tlpCtrl.Controls.Add(btnEstop, 0, 3);
        tlpCtrl.Controls.Add(lblControlInfo, 0, 4);
        pnlControlCard.Controls.Add(tlpCtrl);

        tlpMainRow.Controls.Add(pnlChartCard, 0, 0);
        tlpMainRow.Controls.Add(pnlControlCard, 1, 0);

        // ================= ROW 3: ALARM LOG CARD =================
        pnlAlarmCard = new PastelCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            Padding = new Padding(14, 10, 14, 12),
            BackColor = surfaceWhite
        };

        var pnlAlarmHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            BackColor = surfaceWhite
        };

        var flpAlarmLeft = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = surfaceWhite,
            Padding = new Padding(0, 3, 0, 0)
        };

        lblAlarmHeader = new Label
        {
            Text = "Alarm Log (ALARM_CODE > 0 or Temp > 75.0 °C)",
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            ForeColor = textPrimary,
            AutoSize = true,
            Margin = new Padding(0, 2, 12, 0)
        };

        lblActiveAlarmBadge = new Label
        {
            Text = "Active: 0",
            AutoSize = true,
            Padding = new Padding(8, 3, 8, 3),
            BackColor = ColorTranslator.FromHtml("#E2E8F0"),
            ForeColor = ColorTranslator.FromHtml("#334155"),
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            Margin = new Padding(0, 1, 0, 0)
        };

        flpAlarmLeft.Controls.AddRange([lblAlarmHeader, lblActiveAlarmBadge]);

        btnAck = new Button
        {
            Text = "✓ Ack",
            Width = 96,
            Height = 28,
            Dock = DockStyle.Right,
            FlatStyle = FlatStyle.Flat,
            BackColor = ColorTranslator.FromHtml("#DBEAFE"),
            ForeColor = ColorTranslator.FromHtml("#1E40AF"),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnAck.FlatAppearance.BorderSize = 0;

        pnlAlarmHeader.Controls.Add(flpAlarmLeft);
        pnlAlarmHeader.Controls.Add(btnAck);

        dgvAlarms = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = surfaceWhite,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = ColorTranslator.FromHtml("#EEF2F7"),
            RowHeadersVisible = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EnableHeadersVisualStyles = false
        };
        dgvAlarms.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        dgvAlarms.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = ColorTranslator.FromHtml("#F1F5F9"),
            ForeColor = ColorTranslator.FromHtml("#475569"),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Padding = new Padding(6, 4, 6, 4)
        };
        dgvAlarms.ColumnHeadersHeight = 30;
        dgvAlarms.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = surfaceWhite,
            ForeColor = textPrimary,
            SelectionBackColor = ColorTranslator.FromHtml("#E0E7FF"),
            SelectionForeColor = textPrimary,
            Font = new Font("Segoe UI", 9F),
            Padding = new Padding(6, 3, 6, 3)
        };
        dgvAlarms.RowTemplate.Height = 28;

        dgvAlarms.Columns.Add(new DataGridViewTextBoxColumn { Name = "colTime", HeaderText = "Time", FillWeight = 13 });
        dgvAlarms.Columns.Add(new DataGridViewTextBoxColumn { Name = "colCode", HeaderText = "Code", FillWeight = 9 });
        dgvAlarms.Columns.Add(new DataGridViewTextBoxColumn { Name = "colSeverity", HeaderText = "Severity", FillWeight = 13 });
        dgvAlarms.Columns.Add(new DataGridViewTextBoxColumn { Name = "colMessage", HeaderText = "Alarm Message", FillWeight = 50 });
        dgvAlarms.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStatus", HeaderText = "Status", FillWeight = 15 });

        pnlAlarmCard.Controls.Add(dgvAlarms);
        pnlAlarmCard.Controls.Add(pnlAlarmHeader);

        // Assemble root
        tlpRoot.Controls.Add(pnlTopBar, 0, 0);
        tlpRoot.Controls.Add(tlpKpiRow, 0, 1);
        tlpRoot.Controls.Add(tlpMainRow, 0, 2);
        tlpRoot.Controls.Add(pnlAlarmCard, 0, 3);

        Controls.Add(tlpRoot);
        ResumeLayout(false);
    }

    private static (PastelCardPanel card, Panel accent, Label title, Label value, Label sub) CreateKpiCard(
        string titleText, string initialValue, string subText, Color accentColor, Padding margin)
    {
        var card = new PastelCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = margin,
            Padding = new Padding(14, 12, 14, 10),
            BackColor = Color.White
        };

        var accent = new Panel
        {
            Dock = DockStyle.Top,
            Height = 4,
            BackColor = accentColor
        };

        var title = new Label
        {
            Text = titleText,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = ColorTranslator.FromHtml("#64748B"),
            Dock = DockStyle.Top,
            Height = 22,
            TextAlign = ContentAlignment.BottomLeft
        };

        var value = new Label
        {
            Text = initialValue,
            Font = new Font("Segoe UI", 21F, FontStyle.Bold),
            ForeColor = ColorTranslator.FromHtml("#1E293B"),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var sub = new Label
        {
            Text = subText,
            Font = new Font("Segoe UI", 8.2F),
            ForeColor = ColorTranslator.FromHtml("#94A3B8"),
            Dock = DockStyle.Bottom,
            Height = 18,
            TextAlign = ContentAlignment.MiddleLeft
        };

        card.Controls.Add(value);
        card.Controls.Add(sub);
        card.Controls.Add(title);
        card.Controls.Add(accent);

        return (card, accent, title, value, sub);
    }

    private static Button CreateControlButton(string text, Color backColor, Color foreColor)
    {
        var btn = new Button
        {
            Text = text,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 5, 0, 5),
            FlatStyle = FlatStyle.Flat,
            BackColor = backColor,
            ForeColor = foreColor,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    #endregion
}
