using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using RfidEntryTracking.Data;
using RfidEntryTracking.Statistics;

namespace RfidEntryTracking
{
    public partial class StatisticsForm : Form
    {
        private readonly StatisticsService _statisticsService;
        private readonly ExportService _exportService;
        private readonly OfficeRepository _offices = new OfficeRepository();

        private static readonly Color[] PieColors =
        {
            Color.FromArgb(255, 152, 0), Color.FromArgb(30, 144, 255), Color.FromArgb(186, 85, 211),
            Color.FromArgb(50, 180, 70), Color.FromArgb(240, 190, 0), Color.FromArgb(225, 50, 50)
        };

        private StatisticsResult _lastResult;
        private StatisticsFilter _lastFilter;

        public StatisticsForm()
            : this(new StatisticsService(), new ExportService())
        {
        }

        public StatisticsForm(StatisticsService statisticsService, ExportService exportService)
        {
            _statisticsService = statisticsService;
            _exportService = exportService;
            InitializeComponent();
            ConfigureChart();
            SetDefaultRange();
        }

        private async void StatisticsForm_Load(object sender, EventArgs e)
        {
            await LoadFilterOptionsAsync();
            await RefreshStatisticsAsync();
        }

        private void ConfigureChart()
        {
            var area = chartHours.ChartAreas[0];
            area.AxisX.Interval = 1;
            area.AxisX.MajorGrid.Enabled = false;
            area.AxisY.Title = "Saat";

            var series = chartHours.Series[0];
            series.ChartType = SeriesChartType.Column;
            series.IsValueShownAsLabel = true;
            series.LabelFormat = "0.00";
            chartHours.Legends.Clear();

            ConfigurePie();
        }

        private void ConfigurePie()
        {
            var area = chartPie.ChartAreas[0];
            area.Area3DStyle.Enable3D = true;
            area.Area3DStyle.Inclination = 40;
            area.Area3DStyle.Rotation = 20;

            var series = chartPie.Series[0];
            series.ChartType = SeriesChartType.Pie;
            series.IsValueShownAsLabel = true;
            series.Label = "#PERCENT{P0}";
            series["PieLabelStyle"] = "Inside";
            series["PieStartAngle"] = "270";
            chartPie.Titles.Add("Kişi başına saat dağılımı");
        }

        /// <summary>Varsayılan aralık: önceki takvim haftası (Pazartesi - Pazar).</summary>
        private void SetDefaultRange()
        {
            var today = DateTime.Today;
            var daysSinceMonday = ((int)today.DayOfWeek + 6) % 7;
            var thisMonday = today.AddDays(-daysSinceMonday);

            dtpStart.Value = thisMonday.AddDays(-7);
            dtpEnd.Value = thisMonday.AddDays(-1);
        }

        private async System.Threading.Tasks.Task LoadFilterOptionsAsync()
        {
            try
            {
                var offices = await System.Threading.Tasks.Task.Run(() => _offices.GetAll());
                var staff = await _statisticsService.GetStaffOptionsAsync();

                offices.Insert(0, new Office { OfficeId = 0, Name = "Tüm ofisler" });
                staff.Insert(0, new StaffOption { StaffId = 0, DisplayName = "Tüm kişiler" });

                cboOffice.DisplayMember = "Name";
                cboOffice.ValueMember = "OfficeId";
                cboOffice.DataSource = offices;

                cboStaff.DisplayMember = "DisplayName";
                cboStaff.ValueMember = "StaffId";
                cboStaff.DataSource = staff;
            }
            catch (Exception ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await RefreshStatisticsAsync();
        }

        private async System.Threading.Tasks.Task RefreshStatisticsAsync()
        {
            var filter = BuildFilter();
            if (filter == null)
            {
                return;
            }

            SetBusy(true);
            try
            {
                var result = await _statisticsService.GetSummaryAsync(filter);
                _lastResult = result;
                _lastFilter = filter;
                ShowResult(result);
            }
            catch (Exception ex)
            {
                _lastResult = null;
                _lastFilter = null;
                ShowResult(new StatisticsResult(new List<StatisticsRow>(), new List<VisitDetail>()));
                ShowDatabaseError(ex);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private StatisticsFilter BuildFilter()
        {
            var startLocal = dtpStart.Value.Date;
            var endLocal = dtpEnd.Value.Date;

            if (endLocal < startLocal)
            {
                lblStatus.Text = "Bitiş tarihi başlangıç tarihinden önce olamaz.";
                return null;
            }

            int officeId = cboOffice.SelectedValue is int ? (int)cboOffice.SelectedValue : 0;
            int staffId = cboStaff.SelectedValue is int ? (int)cboStaff.SelectedValue : 0;

            return new StatisticsFilter
            {
                OfficeId = officeId == 0 ? (int?)null : officeId,
                StaffId = staffId == 0 ? (int?)null : staffId,
                StartUtc = startLocal.ToUniversalTime(),
                EndUtc = endLocal.AddDays(1).ToUniversalTime()
            };
        }

        private void ShowResult(StatisticsResult result)
        {
            gridSummary.DataSource = result.Rows
                .Select(r => new
                {
                    Kişi = r.DisplayName,
                    Ofis = r.OfficeName,
                    KapalıZiyaret = r.ClosedVisitCount,
                    ToplamSaat = r.TotalHours.ToString("0.00", CultureInfo.CurrentCulture),
                    AçıkZiyaret = r.OpenVisitCount
                })
                .ToList();

            gridDetails.DataSource = result.Details
                .Select(d => new
                {
                    Kişi = d.DisplayName,
                    Ofis = d.OfficeName,
                    Giriş = d.EnteredAtUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture),
                    Çıkış = d.LeftAtUtc.HasValue
                        ? d.LeftAtUtc.Value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)
                        : "İçeride",
                    KatkıSaat = (d.ContributionSeconds / 3600.0).ToString("0.00", CultureInfo.CurrentCulture)
                })
                .ToList();

            SetHeaders(gridSummary, "Kişi", "Ofis", "Kapalı Ziyaret", "Toplam Saat", "Açık Ziyaret");
            SetHeaders(gridDetails, "Kişi", "Ofis", "Giriş", "Çıkış", "Katkı (Saat)");

            var perStaff = result.Rows
                .GroupBy(r => r.DisplayName)
                .Select(g => new { Name = g.Key, Hours = g.Sum(r => r.TotalHours) })
                .ToList();

            chartHours.Series[0].Points.Clear();
            foreach (var item in perStaff)
            {
                chartHours.Series[0].Points.AddXY(item.Name, Math.Round(item.Hours, 2));
            }

            var totalHours = perStaff.Sum(p => p.Hours);
            chartPie.Series[0].Points.Clear();
            foreach (var item in perStaff.Where(p => p.Hours > 0))
            {
                var hours = Math.Round(item.Hours, 2);
                var index = chartPie.Series[0].Points.AddXY(item.Name, hours);
                var point = chartPie.Series[0].Points[index];
                point.Color = PieColors[index % PieColors.Length];
                point.LegendText = item.Name + " (" + hours.ToString("0.00", CultureInfo.CurrentCulture) + " sa)";
                point.Label = "%" + (item.Hours / totalHours * 100).ToString("0", CultureInfo.CurrentCulture);
                point.LabelForeColor = Color.White;
                point.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
                point["Exploded"] = "true";
            }

            btnExport.Enabled = result.Rows.Count > 0;
            lblStatus.Text = result.Rows.Count == 0
                ? "Seçilen aralıkta kayıt bulunamadı."
                : result.Rows.Count + " satır listelendi.";
        }

        private static void SetHeaders(DataGridView grid, params string[] headers)
        {
            for (var i = 0; i < headers.Length && i < grid.Columns.Count; i++)
            {
                grid.Columns[i].HeaderText = headers[i];
            }
        }

        /// <summary>Önceki ekrana (Dashboard) döner: istatistik penceresi kapanır, sahibi öne gelir.</summary>
        private void btnBack_Click(object sender, EventArgs e)
        {
            var previous = Owner;
            Close();
            if (previous != null)
            {
                previous.Activate();
            }
        }

        private void btnExport_Click(object sender, EventArgs e)
        {
            ExportAsync();
        }

        private async void ExportAsync()
        {
            if (_lastResult == null || _lastResult.Rows.Count == 0)
            {
                return;
            }

            using (var dialog = new SaveFileDialog())
            {
                dialog.Filter = "CSV (*.csv)|*.csv";
                dialog.FileName = "istatistik_" + DateTime.Today.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".csv";

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    // Ekrandaki sonuçla aynı veri yazılır; yeniden sorgu veya yeniden hesap yapılmaz.
                    await _exportService.WriteCsvAsync(_lastResult.Rows, _lastFilter, dialog.FileName);
                    lblStatus.Text = "CSV kaydedildi: " + dialog.FileName;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "CSV yazılamadı: " + ex.Message, "Hata",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void SetBusy(bool busy)
        {
            btnRefresh.Enabled = !busy;
            btnExport.Enabled = !busy && _lastResult != null && _lastResult.Rows.Count > 0;
            UseWaitCursor = busy;
        }

        private void ShowDatabaseError(Exception ex)
        {
            lblStatus.Text = "Veritabanı hatası: " + ex.Message;
        }
    }
}
