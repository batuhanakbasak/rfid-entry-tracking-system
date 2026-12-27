using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using RfidEntryTracking.Auth;
using RfidEntryTracking.Data;
using RfidEntryTracking.Services;

namespace RfidEntryTracking
{
    public partial class DashboardForm : Form
    {
        private const int MaxLogLines = 200;
        private const int ClockRefreshMs = 15 * 1000;

        private static readonly Color SuccessBack = Color.FromArgb(209, 250, 229);
        private static readonly Color SuccessFore = Color.FromArgb(22, 101, 52);
        private static readonly Color InfoBack = Color.FromArgb(219, 234, 254);
        private static readonly Color InfoFore = Color.FromArgb(30, 64, 175);
        private static readonly Color WarnBack = Color.FromArgb(254, 243, 199);
        private static readonly Color WarnFore = Color.FromArgb(146, 64, 14);
        private static readonly Color ErrorBack = Color.FromArgb(254, 226, 226);
        private static readonly Color ErrorFore = Color.FromArgb(153, 27, 27);

        private readonly SerialDeviceService _serial = SerialDeviceService.Instance;
        private readonly VisitRepository _visits = new VisitRepository();
        private readonly AuthSession _session;
        private readonly Timer _clockTimer = new Timer { Interval = ClockRefreshMs };
        private readonly ToolTip _toolTip = new ToolTip();
        private bool _connecting;

        // True when the user pressed Exit (go back to Login) instead of closing the window.
        public bool LoggedOut { get; private set; }

        public DashboardForm() : this(null)
        {
        }

        public DashboardForm(AuthSession session)
        {
            _session = session;
            InitializeComponent();
            if (session != null) { Text = "Dashboard - " + session.Username; }
            ConfigureInsideGrid();
            BuildTabs();
            _toolTip.SetToolTip(btnExit, "Sign out and return to the Login screen. The application stays open.");
            Theme.Apply(this);
            _clockTimer.Tick += (s, e) => gridInside.Invalidate(); // repaint: elapsed times are computed on read
        }

        private void DashboardForm_Load(object sender, EventArgs e)
        {
            _serial.ConnectionStateChanged += Serial_ConnectionStateChanged;
            _serial.SerialError += Serial_SerialError;
            AppCoordinator.Instance.ScanProcessed += Coordinator_ScanProcessed;
            AppCoordinator.Instance.AttendanceChanged += Coordinator_AttendanceChanged;
            RefreshPorts();
            RefreshInside();
            UpdateConnectionUi();
            _clockTimer.Start();
        }

        // The connection belongs to the service, so it survives this form closing.
        private void DashboardForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            _clockTimer.Stop();
            _clockTimer.Dispose();
            _toolTip.Dispose();
            _serial.ConnectionStateChanged -= Serial_ConnectionStateChanged;
            _serial.SerialError -= Serial_SerialError;
            AppCoordinator.Instance.ScanProcessed -= Coordinator_ScanProcessed;
            AppCoordinator.Instance.AttendanceChanged -= Coordinator_AttendanceChanged;
        }

        // ---- Serial connection --------------------------------------------------

        private void RefreshPorts()
        {
            var selected = _serial.IsConnected ? _serial.ConnectedPort : cmbSerialPorts.Text;
            cmbSerialPorts.Items.Clear();
            cmbSerialPorts.Items.AddRange(_serial.GetAvailablePorts());
            var index = string.IsNullOrEmpty(selected) ? -1 : cmbSerialPorts.Items.IndexOf(selected);
            cmbSerialPorts.SelectedIndex = index >= 0 ? index : (cmbSerialPorts.Items.Count > 0 ? 0 : -1);
        }

        private async void btnConnect_Click(object sender, EventArgs e)
        {
            var port = cmbSerialPorts.SelectedItem as string;
            if (port == null)
            {
                MessageBox.Show(this, "Select a COM port first.", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _connecting = true;
            UpdateConnectionUi();
            try
            {
                await _serial.ConnectAsync(port); // failures arrive through SerialError
            }
            finally
            {
                _connecting = false;
                if (!IsDisposed) { UpdateConnectionUi(); }
            }
        }

        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            _serial.Disconnect();
        }

        private void btnRefreshPorts_Click(object sender, EventArgs e)
        {
            RefreshPorts();
        }

        private void Serial_ConnectionStateChanged(object sender, bool connected)
        {
            RunOnUi(() =>
            {
                if (!connected)
                {
                    RefreshPorts();
                    ShowScanStatus("Reader disconnected. Press Connect to continue.", WarnBack, WarnFore);
                }
                UpdateConnectionUi();
            });
        }

        private void Serial_SerialError(object sender, string message)
        {
            RunOnUi(() => lblConnectionStatus.Text = "Error: " + message);
        }

        private void UpdateConnectionUi()
        {
            var connected = _serial.IsConnected;
            cmbSerialPorts.Enabled = !connected && !_connecting;
            btnRefreshPorts.Enabled = !connected && !_connecting;
            btnConnect.Enabled = !connected && !_connecting;
            btnDisconnect.Enabled = connected;
            if (connected) { lblConnectionStatus.Text = "Connected: " + _serial.ConnectedPort; }
            else if (_connecting) { lblConnectionStatus.Text = "Connecting..."; }
            else if (!lblConnectionStatus.Text.StartsWith("Error")) { lblConnectionStatus.Text = "Not connected"; }
        }

        // ---- Navigation -----------------------------------------------------------

        private void btnOpenManagement_Click(object sender, EventArgs e)
        {
            using (var form = new ManagementForm(_session)) { form.ShowDialog(this); }
            RefreshInside(); // staff or visits may have changed there
            RefreshHistoryIfVisible();
        }

        private void btnOpenStatistics_Click(object sender, EventArgs e)
        {
            using (var form = new StatisticsForm()) { form.ShowDialog(this); }
        }

        // Exit = back to the Login screen (Program.Main shows it again).
        private void btnExit_Click(object sender, EventArgs e)
        {
            LoggedOut = true;
            Close();
        }

        // ---- Scan feedback ----------------------------------------------------------

        private void Coordinator_ScanProcessed(object sender, ScanResultEventArgs e)
        {
            RunOnUi(() =>
            {
                string text;
                Color back, fore;
                switch (e.Result)
                {
                    case CardVerification.Known:
                        text = KnownText(e, out back, out fore);
                        break;
                    case CardVerification.Unknown:
                        text = "UNKNOWN CARD " + e.Uid + " - not registered (device: blue LED)";
                        back = InfoBack; fore = InfoFore;
                        break;
                    case CardVerification.Inactive:
                        text = "REJECTED: " + e.StaffName + " - card or staff is inactive. Nothing was recorded.";
                        back = WarnBack; fore = WarnFore;
                        break;
                    default:
                        text = "DATABASE ERROR - the scan of card " + e.Uid + " was NOT recorded (see the log file).";
                        back = ErrorBack; fore = ErrorFore;
                        break;
                }

                ShowScanStatus(text, back, fore);
                AddLogLine(e.TimeLocal.ToString("HH:mm:ss") + "  " + e.Uid + "  " + text);
            });
        }

        private static string KnownText(ScanResultEventArgs e, out Color back, out Color fore)
        {
            back = SuccessBack;
            fore = SuccessFore;
            var a = e.Attendance;
            var prefix = a != null && a.ClosedExpiredVisit ? "[previous visit was auto-closed after 24 h (AUTO_OUT)] " : "";
            switch (a == null ? AttendanceOutcome.Duplicate : a.Outcome)
            {
                case AttendanceOutcome.In: return prefix + e.StaffName + " - ENTRY recorded";
                case AttendanceOutcome.Out: return prefix + e.StaffName + " - EXIT recorded";
                default:
                    back = WarnBack; fore = WarnFore;
                    return e.StaffName + " - scanned again too quickly, nothing recorded";
            }
        }

        private void ShowScanStatus(string text, Color back, Color fore)
        {
            lblScanStatus.Text = text;
            lblScanStatus.BackColor = back;
            lblScanStatus.ForeColor = fore;
        }

        private void AddLogLine(string line)
        {
            lstScanLog.Items.Insert(0, line);
            while (lstScanLog.Items.Count > MaxLogLines)
            {
                lstScanLog.Items.RemoveAt(lstScanLog.Items.Count - 1);
            }
        }

        // ---- Currently inside -----------------------------------------------------------

        private void ConfigureInsideGrid()
        {
            gridInside.AutoGenerateColumns = false;
            gridInside.ReadOnly = true;
            gridInside.AllowUserToAddRows = false;
            gridInside.AllowUserToDeleteRows = false;
            gridInside.MultiSelect = false;
            gridInside.RowHeadersVisible = false;
            gridInside.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridInside.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            AddInsideColumn("Staff ID", "StaffId", 45);
            AddInsideColumn("Name", "FullName", 120);
            AddInsideColumn("Office", "OfficeName", 90);
            AddInsideColumn("Entered", "EnteredLocal", 90);
            AddInsideColumn("Time inside (h:mm)", "TimeInside", 70);
            gridInside.SelectionChanged += (s, e) => btnCloseVisit.Enabled = GetSelectedInside() != null;
        }

        private void AddInsideColumn(string header, string property, float weight)
        {
            gridInside.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = header, DataPropertyName = property, FillWeight = weight
            });
        }

        private InsideVisit GetSelectedInside()
        {
            return gridInside.SelectedRows.Count == 0 ? null : (InsideVisit)gridInside.SelectedRows[0].DataBoundItem;
        }

        private void Coordinator_AttendanceChanged(object sender, EventArgs e)
        {
            RefreshInside();
            RunOnUi(RefreshHistoryIfVisible);
        }

        // SQL runs off the UI thread; only binding the result comes back.
        private void RefreshInside()
        {
            System.Threading.Tasks.Task.Run(() =>
            {
                List<InsideVisit> list = null;
                DbCall.Run(() => list = _visits.GetInside(), "Could not load the people inside: ");
                RunOnUi(() => ShowInside(list));
            });
        }

        private void ShowInside(List<InsideVisit> list)
        {
            if (list == null)
            {
                lblInsideCount.Text = "Inside: ?";
                return;
            }

            var selected = GetSelectedInside();
            gridInside.DataSource = list;
            gridInside.ClearSelection();
            if (selected != null)
            {
                foreach (DataGridViewRow row in gridInside.Rows)
                {
                    if (((InsideVisit)row.DataBoundItem).AttendanceId == selected.AttendanceId) { row.Selected = true; break; }
                }
            }
            lblInsideCount.Text = "Inside: " + list.Count;
            btnCloseVisit.Enabled = GetSelectedInside() != null;
        }

        private void btnCloseVisit_Click(object sender, EventArgs e)
        {
            var visit = GetSelectedInside();
            if (visit == null) { return; }
            if (_session == null)
            {
                MessageBox.Show(this, "No signed-in administrator. Log in again.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DateTime exitUtc;
            string note;
            if (!ManualExitDialog.Ask(this, "Close visit", visit.FullName + " (" + visit.OfficeName + ")",
                    visit.EnteredAtUtc, DateTime.UtcNow, out exitUtc, out note))
            {
                return;
            }

            var error = DbCall.Run(() => _visits.CloseManually(visit.AttendanceId, exitUtc, note, _session.AccountId),
                "Could not close the visit: ");
            if (error != null)
            {
                MessageBox.Show(this, error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                RefreshInside();
                return;
            }

            Logger.Info("Dashboard", "Visit " + visit.AttendanceId + " closed manually by admin " + _session.AccountId);
            ShowScanStatus(visit.FullName + " - visit closed manually", SuccessBack, SuccessFore);
            AddLogLine(DateTime.Now.ToString("HH:mm:ss") + "  (admin)  " + visit.FullName + " - MANUAL exit"
                       + (string.IsNullOrEmpty(note) ? "" : " (" + note + ")"));
            RefreshInside();
            RefreshHistoryIfVisible();
        }

        private void RunOnUi(Action action)
        {
            if (IsDisposed || !IsHandleCreated) { return; }
            try { BeginInvoke(action); }
            catch (InvalidOperationException) { /* form closing */ }
        }
    }
}
