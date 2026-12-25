using System;
using System.Windows.Forms;
using RfidEntryTracking.Data;
using RfidEntryTracking.Services;

namespace RfidEntryTracking
{
    public partial class DashboardForm : Form
    {
        private readonly SerialDeviceService _serial = SerialDeviceService.Instance;
        private bool _connecting;

        public DashboardForm()
        {
            InitializeComponent();
        }

        private void DashboardForm_Load(object sender, EventArgs e)
        {
            _serial.ConnectionStateChanged += Serial_ConnectionStateChanged;
            _serial.SerialError += Serial_SerialError;
            AppCoordinator.Instance.ScanProcessed += Coordinator_ScanProcessed;
            AppCoordinator.Instance.AttendanceChanged += Coordinator_AttendanceChanged;
            RefreshPorts();
            RefreshInsideCount();
            UpdateConnectionUi();
        }

        // The connection belongs to the service, so it survives this form closing.
        private void DashboardForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            _serial.ConnectionStateChanged -= Serial_ConnectionStateChanged;
            _serial.SerialError -= Serial_SerialError;
            AppCoordinator.Instance.ScanProcessed -= Coordinator_ScanProcessed;
            AppCoordinator.Instance.AttendanceChanged -= Coordinator_AttendanceChanged;
        }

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
                MessageBox.Show(this, "Önce bir COM port seçin.", Text,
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
                if (!connected) { RefreshPorts(); }
                UpdateConnectionUi();
            });
        }

        private void Serial_SerialError(object sender, string message)
        {
            RunOnUi(() => lblConnectionStatus.Text = "Hata: " + message);
        }

        private void UpdateConnectionUi()
        {
            var connected = _serial.IsConnected;
            cmbSerialPorts.Enabled = !connected && !_connecting;
            btnRefreshPorts.Enabled = !connected && !_connecting;
            btnConnect.Enabled = !connected && !_connecting;
            btnDisconnect.Enabled = connected;
            if (connected) { lblConnectionStatus.Text = "Bağlı: " + _serial.ConnectedPort; }
            else if (_connecting) { lblConnectionStatus.Text = "Bağlanıyor..."; }
            else if (!lblConnectionStatus.Text.StartsWith("Hata")) { lblConnectionStatus.Text = "Bağlı değil"; }
        }

        private void btnOpenManagement_Click(object sender, EventArgs e)
        {
            using (var form = new ManagementForm()) { form.ShowDialog(this); }
        }

        private void btnOpenStatistics_Click(object sender, EventArgs e)
        {
            using (var form = new StatisticsForm()) { form.ShowDialog(this); }
        }

        private void Coordinator_ScanProcessed(object sender, ScanResultEventArgs e)
        {
            RunOnUi(() =>
            {
                string text;
                switch (e.Result)
                {
                    case CardVerification.Known: text = KnownText(e); break;
                    case CardVerification.Unknown: text = "BİLİNMEYEN kart (UNKNOWN_CARD gönderildi)"; break;
                    case CardVerification.Inactive: text = "PASİF kart: " + e.StaffName + " (cihaza yanıt yok)"; break;
                    default: text = "VERİTABANI HATASI (cihaza yanıt yok)"; break;
                }
                lstScanLog.Items.Insert(0, e.TimeLocal.ToString("HH:mm:ss") + "  " + e.Uid + "  " + text);
            });
        }

        private static string KnownText(ScanResultEventArgs e)
        {
            var a = e.Attendance;
            var prefix = a != null && a.ClosedExpiredVisit ? "[24 saat doldu, otomatik çıkış yapıldı] " : "";
            switch (a == null ? AttendanceOutcome.Duplicate : a.Outcome)
            {
                case AttendanceOutcome.In: return prefix + e.StaffName + " GİRİŞ (KNOWN gönderildi)";
                case AttendanceOutcome.Out: return prefix + e.StaffName + " ÇIKIŞ (KNOWN gönderildi)";
                default: return e.StaffName + " tekrar okutma, kayıt yapılmadı (KNOWN gönderildi)";
            }
        }

        private void Coordinator_AttendanceChanged(object sender, EventArgs e)
        {
            RefreshInsideCount();
        }

        // SQL runs off the UI thread; only the label update comes back.
        private void RefreshInsideCount()
        {
            System.Threading.Tasks.Task.Run(() =>
            {
                string text;
                try { text = "İçeride: " + AppCoordinator.Instance.CountInside(); }
                catch (Exception) { text = "İçeride: ?"; }
                RunOnUi(() => lblInsideCount.Text = text);
            });
        }

        private void RunOnUi(Action action)
        {
            if (IsDisposed || !IsHandleCreated) { return; }
            try { BeginInvoke(action); }
            catch (InvalidOperationException) { /* form closing */ }
        }
    }
}
