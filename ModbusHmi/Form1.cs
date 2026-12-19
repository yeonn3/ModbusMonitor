using ModbusHmi.Models;
using ModbusHmi.Services;
using OxyPlot;
using OxyPlot.Annotations;
using OxyPlot.Axes;
using OxyPlot.Legends;
using OxyPlot.Series;

namespace ModbusHmi;

public partial class Form1 : Form
{
    private const int MaxPlotPoints = 60;
    private const double TelemetryLogIntervalSeconds = 2.0;

    private readonly AppSettings _settings;
    private readonly ModbusService _modbusService;
    private readonly DatabaseService _databaseService;
    private readonly List<AlarmEntry> _alarms = [];
    private readonly System.Windows.Forms.Timer _dbRetryTimer;
    private readonly ToolTip _toolTip = new();

    private PlotModel _plotModel = null!;
    private LineSeries _tempSeries = null!;
    private LineSeries _rpmSeries = null!;

    private int _activeAlarmKey;
    private DateTime _lastTelemetryLogAt = DateTime.MinValue;
    private int _telemetryWriteInFlight;
    private int _telemetryLoggedCount;
    private int _alarmLoggedCount;
    private int _lastAlarmCode;
    private DateTime? _lastPollTime;
    private string _lastPlcStatusNote = "Ready";
    private string _lastDbStatusNote = "Checking...";
    private bool _isClosing;

    public Form1()
    {
        InitializeComponent();
        DoubleBuffered = true;

        _settings = AppSettings.Load();
        _modbusService = new ModbusService();
        _databaseService = new DatabaseService(_settings.MySql);

        txtHost.Text = _settings.Modbus.Host;
        txtPort.Text = _settings.Modbus.Port.ToString();

        InitializePlot();
        WireEvents();
        UpdateControlButtonsEnabled(false);

        _dbRetryTimer = new System.Windows.Forms.Timer { Interval = 10_000 };
        _dbRetryTimer.Tick += async (_, _) =>
        {
            try
            {
                if (!_databaseService.IsConnected && !_isClosing)
                {
                    bool connected = await _databaseService.TestAndInitializeAsync();
                    if (connected)
                    {
                        await LoadInitialDatabaseSummaryAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                OnMySqlErrorOccurred($"Retry failed: {ex.Message}");
            }
        };
    }

    private void InitializePlot()
    {
        _plotModel = new PlotModel
        {
            Background = OxyColors.White,
            PlotAreaBorderColor = OxyColor.FromRgb(226, 232, 240),
            PlotAreaBorderThickness = new OxyThickness(1),
            TextColor = OxyColor.FromRgb(51, 65, 85),
            Padding = new OxyThickness(6, 4, 10, 4)
        };

        _plotModel.Legends.Add(new Legend
        {
            LegendPosition = LegendPosition.TopLeft,
            LegendOrientation = LegendOrientation.Horizontal,
            LegendBackground = OxyColor.FromAColor(220, OxyColors.White),
            LegendBorder = OxyColor.FromRgb(226, 232, 240),
            LegendBorderThickness = 1,
            LegendFontSize = 11
        });

        _plotModel.Axes.Add(new DateTimeAxis
        {
            Position = AxisPosition.Bottom,
            StringFormat = "HH:mm:ss",
            MajorGridlineStyle = LineStyle.Dot,
            MajorGridlineColor = OxyColor.FromRgb(232, 236, 244),
            MinorGridlineStyle = LineStyle.None,
            TicklineColor = OxyColor.FromRgb(203, 213, 225),
            TextColor = OxyColor.FromRgb(100, 116, 139),
            FontSize = 10,
            IsZoomEnabled = false,
            IsPanEnabled = false
        });

        _plotModel.Axes.Add(new LinearAxis
        {
            Key = "TempAxis",
            Position = AxisPosition.Left,
            Title = "Temp (°C)",
            TitleFontSize = 11,
            Minimum = 0,
            Maximum = 100,
            MajorStep = 20,
            MajorGridlineStyle = LineStyle.Solid,
            MajorGridlineColor = OxyColor.FromRgb(238, 242, 248),
            TicklineColor = OxyColor.FromRgb(203, 213, 225),
            TextColor = OxyColor.FromRgb(190, 24, 93),
            TitleColor = OxyColor.FromRgb(190, 24, 93),
            FontSize = 10,
            IsZoomEnabled = false,
            IsPanEnabled = false
        });

        _plotModel.Axes.Add(new LinearAxis
        {
            Key = "RpmAxis",
            Position = AxisPosition.Right,
            Title = "RPM",
            TitleFontSize = 11,
            Minimum = 0,
            Maximum = 2000,
            MajorStep = 500,
            MajorGridlineStyle = LineStyle.None,
            TicklineColor = OxyColor.FromRgb(203, 213, 225),
            TextColor = OxyColor.FromRgb(59, 130, 246),
            TitleColor = OxyColor.FromRgb(59, 130, 246),
            FontSize = 10,
            IsZoomEnabled = false,
            IsPanEnabled = false
        });

        _plotModel.Annotations.Add(new LineAnnotation
        {
            Type = LineAnnotationType.Horizontal,
            Y = PlcTelemetry.HighTempThreshold,
            YAxisKey = "TempAxis",
            Color = OxyColor.FromRgb(244, 63, 94),
            LineStyle = LineStyle.Dash,
            StrokeThickness = 1.4,
            Text = "75.0 °C Limit",
            TextColor = OxyColor.FromRgb(190, 18, 60),
            TextHorizontalAlignment = OxyPlot.HorizontalAlignment.Right,
            TextVerticalAlignment = VerticalAlignment.Top,
            FontSize = 10
        });

        _tempSeries = new LineSeries
        {
            Title = "Temperature (°C)",
            YAxisKey = "TempAxis",
            Color = OxyColor.FromRgb(236, 72, 118),
            StrokeThickness = 2.4,
            MarkerType = MarkerType.Circle,
            MarkerSize = 2.5,
            MarkerFill = OxyColor.FromRgb(236, 72, 118)
        };

        _rpmSeries = new LineSeries
        {
            Title = "Motor RPM",
            YAxisKey = "RpmAxis",
            Color = OxyColor.FromRgb(79, 125, 243),
            StrokeThickness = 2.2,
            MarkerType = MarkerType.None
        };

        _plotModel.Series.Add(_tempSeries);
        _plotModel.Series.Add(_rpmSeries);
        plotView.Model = _plotModel;
    }

    private void WireEvents()
    {
        Load += Form1_Load;
        FormClosing += Form1_FormClosing;

        btnConnect.Click += BtnConnect_Click;
        btnStart.Click += BtnStart_Click;
        btnStop.Click += BtnStop_Click;
        btnEstop.Click += BtnEstop_Click;
        btnAck.Click += BtnAck_Click;
        lblMySqlStatus.Click += async (_, _) =>
        {
            try
            {
                bool connected = await _databaseService.TestAndInitializeAsync();
                if (connected)
                {
                    await LoadInitialDatabaseSummaryAsync();
                }
            }
            catch (Exception ex)
            {
                OnMySqlErrorOccurred($"Reconnect failed: {ex.Message}");
            }
        };

        _modbusService.ConnectionStateChanged += OnPlcConnectionStateChanged;
        _modbusService.TelemetryReceived += OnTelemetryReceived;
        _modbusService.ErrorOccurred += OnPlcErrorOccurred;
        _databaseService.ConnectionStatusChanged += OnMySqlStatusChanged;
        _databaseService.ErrorOccurred += OnMySqlErrorOccurred;
    }

    private async void Form1_Load(object? sender, EventArgs e)
    {
        try
        {
            bool connected = await _databaseService.TestAndInitializeAsync();
            if (connected)
            {
                await LoadInitialDatabaseSummaryAsync();
            }
            _dbRetryTimer.Start();
        }
        catch (Exception ex)
        {
            OnMySqlErrorOccurred($"Init failed: {ex.Message}");
        }
    }

    private async Task LoadInitialDatabaseSummaryAsync()
    {
        var (telemetryCount, alarmCount, recentAlarms) = await _databaseService.GetSummaryAndRecentAlarmsAsync(50);
        if (_isClosing || IsDisposed)
            return;

        SafeBeginInvoke(() =>
        {
            _telemetryLoggedCount = telemetryCount;
            _alarmLoggedCount = alarmCount;

            if (_alarms.Count == 0 && recentAlarms.Count > 0)
            {
                _alarms.AddRange(recentAlarms);
                RefreshAlarmGrid();
            }

            UpdateControlInfoLabel();
        });
    }

    private async void Form1_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_isClosing)
            return;

        _isClosing = true;
        _dbRetryTimer.Stop();
        _dbRetryTimer.Dispose();

        _modbusService.ConnectionStateChanged -= OnPlcConnectionStateChanged;
        _modbusService.TelemetryReceived -= OnTelemetryReceived;
        _modbusService.ErrorOccurred -= OnPlcErrorOccurred;
        _databaseService.ConnectionStatusChanged -= OnMySqlStatusChanged;
        _databaseService.ErrorOccurred -= OnMySqlErrorOccurred;

        try
        {
            await _modbusService.DisposeAsync();
        }
        catch
        {
            // Ignore shutdown errors
        }
    }

    private async void BtnConnect_Click(object? sender, EventArgs e)
    {
        try
        {
            if (_modbusService.IsRunning)
            {
                btnConnect.Enabled = false;
                await _modbusService.StopAsync();
                txtHost.Enabled = true;
                txtPort.Enabled = true;
                btnConnect.Text = "Connect";
                btnConnect.BackColor = ColorTranslator.FromHtml("#C7D2FE");
                btnConnect.ForeColor = ColorTranslator.FromHtml("#1E3A8A");
                btnConnect.Enabled = true;
                ResetOfflineDisplay();
                return;
            }

            string host = txtHost.Text.Trim();
            if (string.IsNullOrWhiteSpace(host))
            {
                MessageBox.Show("Please enter a valid PLC IP address.", "Invalid IP", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!int.TryParse(txtPort.Text.Trim(), out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("Please enter a valid TCP port (1–65535).", "Invalid Port", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            txtHost.Enabled = false;
            txtPort.Enabled = false;
            btnConnect.Text = "Disconnect";
            btnConnect.BackColor = ColorTranslator.FromHtml("#E2E8F0");
            btnConnect.ForeColor = ColorTranslator.FromHtml("#334155");

            _modbusService.Start(
                host,
                port,
                _settings.Modbus.UnitId,
                _settings.Modbus.PollIntervalMs,
                _settings.Modbus.ReconnectIntervalMs);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Connection error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            btnConnect.Enabled = true;
        }
    }

    private async void BtnStart_Click(object? sender, EventArgs e)
    {
        await SendCoilCommandAsync(cmdRun: true, cmdEstop: false);
    }

    private async void BtnStop_Click(object? sender, EventArgs e)
    {
        await SendCoilCommandAsync(cmdRun: false, cmdEstop: false);
    }

    private async void BtnEstop_Click(object? sender, EventArgs e)
    {
        await SendCoilCommandAsync(cmdRun: false, cmdEstop: true);
    }

    private async Task SendCoilCommandAsync(bool cmdRun, bool cmdEstop)
    {
        try
        {
            if (!_modbusService.IsConnected)
                return;

            await _modbusService.WriteControlCoilsAsync(cmdRun, cmdEstop);
        }
        catch
        {
            // Handled via ModbusService state update
        }
    }

    private async void BtnAck_Click(object? sender, EventArgs e)
    {
        try
        {
            var targets = new List<AlarmEntry>();

            if (dgvAlarms.SelectedRows.Count > 0)
            {
                int rowIndex = dgvAlarms.SelectedRows[0].Index;
                if (rowIndex >= 0 && rowIndex < _alarms.Count && !_alarms[rowIndex].Acknowledged)
                {
                    targets.Add(_alarms[rowIndex]);
                }
            }

            // If no unacknowledged row was specifically selected, acknowledge all active alarms
            if (targets.Count == 0)
            {
                targets.AddRange(_alarms.Where(a => !a.Acknowledged));
            }

            if (targets.Count == 0)
                return;

            var now = DateTime.Now;
            foreach (var alarm in targets)
            {
                alarm.Acknowledged = true;
                alarm.AcknowledgedAt = now;
            }

            RefreshAlarmGrid();

            foreach (var alarm in targets)
            {
                if (alarm.DatabaseId.HasValue)
                {
                    await _databaseService.AcknowledgeAlarmAsync(alarm.DatabaseId.Value, now);
                }
            }
        }
        catch (Exception ex)
        {
            OnMySqlErrorOccurred($"Ack error: {ex.Message}");
        }
    }

    private void OnPlcConnectionStateChanged(PlcConnectionState state, string message)
    {
        SafeBeginInvoke(() =>
        {
            switch (state)
            {
                case PlcConnectionState.Connected:
                    lblPlcStatus.Text = "● PLC: Connected";
                    lblPlcStatus.BackColor = ColorTranslator.FromHtml("#D1FAE5");
                    lblPlcStatus.ForeColor = ColorTranslator.FromHtml("#065F46");
                    UpdateControlButtonsEnabled(true);
                    break;

                case PlcConnectionState.Connecting:
                    lblPlcStatus.Text = "● PLC: Connecting...";
                    lblPlcStatus.BackColor = ColorTranslator.FromHtml("#FEF3C7");
                    lblPlcStatus.ForeColor = ColorTranslator.FromHtml("#92400E");
                    UpdateControlButtonsEnabled(false);
                    break;

                case PlcConnectionState.Reconnecting:
                    lblPlcStatus.Text = "● PLC: Reconnecting...";
                    lblPlcStatus.BackColor = ColorTranslator.FromHtml("#FEF3C7");
                    lblPlcStatus.ForeColor = ColorTranslator.FromHtml("#92400E");
                    UpdateControlButtonsEnabled(false);
                    ResetOfflineDisplay();
                    break;

                default:
                    lblPlcStatus.Text = "● PLC: Disconnected";
                    lblPlcStatus.BackColor = ColorTranslator.FromHtml("#FEE2E2");
                    lblPlcStatus.ForeColor = ColorTranslator.FromHtml("#991B1B");
                    UpdateControlButtonsEnabled(false);
                    break;
            }

            if (state == PlcConnectionState.Connected)
            {
                _lastPlcStatusNote = $"Connected (Unit ID {_settings.Modbus.UnitId})";
                UpdateControlInfoLabel();
            }
            else if (state == PlcConnectionState.Disconnected)
            {
                _lastPlcStatusNote = "Disconnected";
                UpdateControlInfoLabel();
            }

            _toolTip.SetToolTip(lblPlcStatus, message);
        });
    }

    private void OnPlcErrorOccurred(string errorMessage)
    {
        SafeBeginInvoke(() =>
        {
            _lastPlcStatusNote = errorMessage;
            UpdateControlInfoLabel();
            _toolTip.SetToolTip(lblPlcStatus, errorMessage);
        });
    }

    private void OnMySqlStatusChanged(bool connected, string message)
    {
        SafeBeginInvoke(() =>
        {
            if (connected)
            {
                lblMySqlStatus.Text = "● MySQL: Connected";
                lblMySqlStatus.BackColor = ColorTranslator.FromHtml("#D1FAE5");
                lblMySqlStatus.ForeColor = ColorTranslator.FromHtml("#065F46");
                _lastDbStatusNote = "OK";
            }
            else
            {
                lblMySqlStatus.Text = "● MySQL: Disconnected";
                lblMySqlStatus.BackColor = ColorTranslator.FromHtml("#FEE2E2");
                lblMySqlStatus.ForeColor = ColorTranslator.FromHtml("#991B1B");
                _lastDbStatusNote = message;
            }

            _toolTip.SetToolTip(lblMySqlStatus, message);
            UpdateControlInfoLabel();
        });
    }

    private void OnMySqlErrorOccurred(string errorMessage)
    {
        SafeBeginInvoke(() =>
        {
            _lastDbStatusNote = errorMessage;
            _toolTip.SetToolTip(lblMySqlStatus, errorMessage);
            UpdateControlInfoLabel();
        });
    }

    private void OnTelemetryReceived(PlcTelemetry telemetry)
    {
        // Marshal UI updates via BeginInvoke so polling thread never blocks UI
        SafeBeginInvoke(() => ApplyTelemetryToUi(telemetry));

        // Log telemetry to MySQL every 2 seconds while RUNNING
        if (telemetry.State == MachineState.Running &&
            (telemetry.Timestamp - _lastTelemetryLogAt).TotalSeconds >= TelemetryLogIntervalSeconds)
        {
            if (Interlocked.CompareExchange(ref _telemetryWriteInFlight, 1, 0) == 0)
            {
                _lastTelemetryLogAt = telemetry.Timestamp;
                _ = LogTelemetryAsync(telemetry);
            }
        }
    }

    private void ApplyTelemetryToUi(PlcTelemetry telemetry)
    {
        _lastPollTime = telemetry.Timestamp;
        _lastAlarmCode = telemetry.AlarmCode;
        _lastPlcStatusNote = $"OK (Unit ID {_settings.Modbus.UnitId})";

        // 1. Update KPI Cards
        lblStateValue.Text = telemetry.StateLabel;
        switch (telemetry.State)
        {
            case MachineState.Running:
                accentState.BackColor = ColorTranslator.FromHtml("#A8EFCD");
                lblStateValue.ForeColor = ColorTranslator.FromHtml("#047857");
                break;
            case MachineState.Alarm:
                accentState.BackColor = ColorTranslator.FromHtml("#FDE389");
                lblStateValue.ForeColor = ColorTranslator.FromHtml("#B45309");
                break;
            case MachineState.EmergencyStop:
                accentState.BackColor = ColorTranslator.FromHtml("#FDA6A4");
                lblStateValue.ForeColor = ColorTranslator.FromHtml("#B91C1C");
                break;
            default:
                accentState.BackColor = ColorTranslator.FromHtml("#CBD5E1");
                lblStateValue.ForeColor = ColorTranslator.FromHtml("#334155");
                break;
        }

        lblTempValue.Text = $"{telemetry.Temperature:F1} °C";
        if (telemetry.IsHighTemp)
        {
            accentTemp.BackColor = ColorTranslator.FromHtml("#FDA6A4");
            lblTempValue.ForeColor = ColorTranslator.FromHtml("#BE123C");
            lblTempSub.Text = $"⚠ Exceeds {PlcTelemetry.HighTempThreshold:F1} °C limit!";
            lblTempSub.ForeColor = ColorTranslator.FromHtml("#BE123C");
        }
        else
        {
            accentTemp.BackColor = ColorTranslator.FromHtml("#FDBA74");
            lblTempValue.ForeColor = ColorTranslator.FromHtml("#1E293B");
            lblTempSub.Text = $"High Alarm Threshold: {PlcTelemetry.HighTempThreshold:F1} °C";
            lblTempSub.ForeColor = ColorTranslator.FromHtml("#94A3B8");
        }

        lblRpmValue.Text = $"{telemetry.Rpm:N0} RPM";
        lblPartsValue.Text = $"{telemetry.PartCount:N0} pcs";

        // 2. Update Real-Time OxyPlot Chart (keep last 60 points)
        double x = DateTimeAxis.ToDouble(telemetry.Timestamp);
        _tempSeries.Points.Add(new DataPoint(x, telemetry.Temperature));
        _rpmSeries.Points.Add(new DataPoint(x, telemetry.Rpm));

        while (_tempSeries.Points.Count > MaxPlotPoints)
            _tempSeries.Points.RemoveAt(0);
        while (_rpmSeries.Points.Count > MaxPlotPoints)
            _rpmSeries.Points.RemoveAt(0);

        _plotModel.InvalidatePlot(true);

        // 3. Evaluate Alarms (ALARM_CODE > 0 OR Temp > 75.0°C)
        EvaluateAlarm(telemetry);

        // 4. Update Info Panel
        UpdateControlInfoLabel();
    }

    private void EvaluateAlarm(PlcTelemetry telemetry)
    {
        int effectiveCode = telemetry.AlarmCode > 0
            ? telemetry.AlarmCode
            : (telemetry.IsHighTemp ? 101 : 0);

        if (effectiveCode == 0)
        {
            _activeAlarmKey = 0;
            return;
        }

        // Only log when a new alarm condition appears
        if (effectiveCode == _activeAlarmKey)
            return;

        _activeAlarmKey = effectiveCode;

        var entry = new AlarmEntry
        {
            OccurredAt = telemetry.Timestamp,
            AlarmCode = effectiveCode,
            Severity = telemetry.AlarmCode > 0 ? "CRITICAL" : "WARNING",
            Message = PlcTelemetry.GetAlarmMessage(telemetry.AlarmCode, telemetry.Temperature),
            Temperature = telemetry.Temperature,
            Acknowledged = false
        };

        _alarms.Insert(0, entry);
        if (_alarms.Count > 200)
        {
            _alarms.RemoveAt(_alarms.Count - 1);
        }

        RefreshAlarmGrid();
        _ = LogAlarmAsync(entry);
    }

    private void RefreshAlarmGrid()
    {
        int selectedIndex = dgvAlarms.SelectedRows.Count > 0 ? dgvAlarms.SelectedRows[0].Index : -1;

        dgvAlarms.SuspendLayout();
        dgvAlarms.Rows.Clear();

        foreach (var alarm in _alarms)
        {
            int idx = dgvAlarms.Rows.Add(
                alarm.TimeText,
                alarm.AlarmCode,
                alarm.Severity,
                alarm.Message,
                alarm.StatusText);

            var row = dgvAlarms.Rows[idx];
            if (alarm.Acknowledged)
            {
                row.DefaultCellStyle.BackColor = ColorTranslator.FromHtml("#F0FDF4");
                row.DefaultCellStyle.ForeColor = ColorTranslator.FromHtml("#166534");
            }
            else
            {
                row.DefaultCellStyle.BackColor = ColorTranslator.FromHtml("#FFF1F2");
                row.DefaultCellStyle.ForeColor = ColorTranslator.FromHtml("#9F1239");
            }
        }

        if (selectedIndex >= 0 && selectedIndex < dgvAlarms.Rows.Count)
        {
            dgvAlarms.Rows[selectedIndex].Selected = true;
        }

        dgvAlarms.ResumeLayout();

        int activeCount = _alarms.Count(a => !a.Acknowledged);
        lblActiveAlarmBadge.Text = $"Active: {activeCount}";
        if (activeCount > 0)
        {
            lblActiveAlarmBadge.BackColor = ColorTranslator.FromHtml("#FDA6A4");
            lblActiveAlarmBadge.ForeColor = ColorTranslator.FromHtml("#7F1D1D");
        }
        else
        {
            lblActiveAlarmBadge.BackColor = ColorTranslator.FromHtml("#E2E8F0");
            lblActiveAlarmBadge.ForeColor = ColorTranslator.FromHtml("#334155");
        }
    }

    private async Task LogTelemetryAsync(PlcTelemetry telemetry)
    {
        try
        {
            bool saved = await _databaseService.InsertTelemetryAsync(telemetry);
            if (saved)
            {
                Interlocked.Increment(ref _telemetryLoggedCount);
                SafeBeginInvoke(UpdateControlInfoLabel);
            }
        }
        catch (Exception ex)
        {
            OnMySqlErrorOccurred($"Telemetry log error: {ex.Message}");
        }
        finally
        {
            Interlocked.Exchange(ref _telemetryWriteInFlight, 0);
        }
    }

    private async Task LogAlarmAsync(AlarmEntry entry)
    {
        try
        {
            long? insertedId = await _databaseService.InsertAlarmAsync(entry);
            if (insertedId.HasValue)
            {
                entry.DatabaseId = insertedId.Value;
                Interlocked.Increment(ref _alarmLoggedCount);
                SafeBeginInvoke(UpdateControlInfoLabel);
            }
        }
        catch (Exception ex)
        {
            OnMySqlErrorOccurred($"Alarm log error: {ex.Message}");
        }
    }

    private void UpdateControlInfoLabel()
    {
        string pollText = _lastPollTime.HasValue ? _lastPollTime.Value.ToString("HH:mm:ss") : "--:--:--";
        string alarmDesc = _lastAlarmCode switch
        {
            0 => "0 (Normal)",
            1 => "1 (Overtemp)",
            2 => "2 (Overspeed)",
            3 => "3 (Jam)",
            4 => "4 (E-STOP)",
            _ => $"{_lastAlarmCode} (Alarm)"
        };

        lblControlInfo.Text =
            $"Last Poll: {pollText} | Alarm: {alarmDesc}\n" +
            $"MySQL Telemetry: {_telemetryLoggedCount} | Alarms: {_alarmLoggedCount}\n" +
            $"PLC: {_lastPlcStatusNote}\n" +
            $"MySQL: {_lastDbStatusNote}";
    }

    private void UpdateControlButtonsEnabled(bool enabled)
    {
        btnStart.Enabled = enabled;
        btnStop.Enabled = enabled;
        btnEstop.Enabled = enabled;
    }

    private void ResetOfflineDisplay()
    {
        lblStateValue.Text = "OFFLINE";
        lblStateValue.ForeColor = ColorTranslator.FromHtml("#64748B");
        accentState.BackColor = ColorTranslator.FromHtml("#CBD5E1");
        lblRpmValue.Text = "0 RPM";
    }

    private void SafeBeginInvoke(Action action)
    {
        if (_isClosing || IsDisposed || !IsHandleCreated)
            return;

        try
        {
            BeginInvoke(() =>
            {
                if (!_isClosing && !IsDisposed)
                {
                    action();
                }
            });
        }
        catch (ObjectDisposedException)
        {
            // Form closing
        }
        catch (InvalidOperationException)
        {
            // Handle not ready
        }
    }
}
