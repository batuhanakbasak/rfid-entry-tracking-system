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

        // One shared font for the pie labels; creating one per point would leak GDI handles.
        private static readonly Font PieLabelFont = new Font("Segoe UI", 9F, FontStyle.Bold);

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
            Theme.Apply(this);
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
            area.AxisY.Title = "Verified hours";

            var series = chartHours.Series[0];
            series.ChartType = SeriesChartType.Column;
            series.IsValueShownAsLabel = true;
            series.LabelFormat = "0.00";
            chartHours.Legends.Clear();

            ConfigurePie();
        }

        private void ConfigurePie()
        {
            var series = chartPie.Series[0];
            series.ChartType = SeriesChartType.Pie;
            series.IsValueShownAsLabel = true;
            series.Label = "#PERCENT{P0}";
            series["PieLabelStyle"] = "Inside";
            series["PieStartAngle"] = "270";
            chartPie.Titles.Add("Verified hours per person");
        }

        /// <summary>Default range: the last 7 days, ending today (computer date). Both pickers stay editable.</summary>
        private void SetDefaultRange()
        {
            dtpEnd.Value = DateTime.Today;
            dtpStart.Value = DateTime.Today.AddDays(-7);
        }

        private async System.Threading.Tasks.Task LoadFilterOptionsAsync()
        {
            try
            {
                var offices = await System.Threading.Tasks.Task.Run(() => _offices.GetAll());
                var staff = await _statisticsService.GetStaffOptionsAsync();

                offices.Insert(0, new Office { OfficeId = 0, Name = "All offices" });
                staff.Insert(0, new StaffOption { StaffId = 0, DisplayName = "All people" });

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
                lblStatus.Text = "The end date cannot be before the start date.";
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
                    Person = r.DisplayName,
                    Office = r.OfficeName,
                    VerifiedVisits = r.ClosedVisitCount,
                    VerifiedTime = DurationFormat.HoursMinutes(r.TotalSeconds),
                    Incomplete = r.IncompleteVisitCount,
                    InsideNow = r.OpenVisitCount,
                    InsideSoFar = r.OpenVisitCount == 0 ? "-" : DurationFormat.HoursMinutes(r.OpenSeconds)
                })
                .ToList();

            gridDetails.DataSource = result.Details
                .Select(d => new
                {
                    Person = d.DisplayName,
                    Office = d.OfficeName,
                    Entry = d.EnteredAtUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture),
                    Exit = ExitText(d),
                    Type = KindText(d),
                    Time = d.Kind == VisitKind.Unverified ? "-" : DurationFormat.HoursMinutes(d.Seconds)
                })
                .ToList();

            SetHeaders(gridSummary, "Person", "Office", "Verified visits", "Verified time (h:mm)",
                "Incomplete (AUTO_OUT)", "Inside now", "Inside so far (h:mm)");
            SetHeaders(gridDetails, "Person", "Office", "Entry", "Exit", "Type", "Time in range (h:mm)");

            var perStaff = result.Rows
                .GroupBy(r => r.DisplayName)
                .Select(g => new { Name = g.Key, Seconds = g.Sum(r => r.TotalSeconds) })
                .ToList();

            chartHours.Series[0].Points.Clear();
            foreach (var item in perStaff)
            {
                var index = chartHours.Series[0].Points.AddXY(item.Name, Math.Round(item.Seconds / 3600.0, 2));
                chartHours.Series[0].Points[index].Label = DurationFormat.HoursMinutes(item.Seconds);
            }

            var totalSeconds = perStaff.Sum(p => p.Seconds);
            chartPie.Series[0].Points.Clear();
            foreach (var item in perStaff.Where(p => p.Seconds > 0))
            {
                var index = chartPie.Series[0].Points.AddXY(item.Name, Math.Round(item.Seconds / 3600.0, 2));
                var point = chartPie.Series[0].Points[index];
                point.Color = PieColors[index % PieColors.Length];
                point.LegendText = item.Name + " (" + DurationFormat.HoursMinutes(item.Seconds) + ")";
                point.Label = (100.0 * item.Seconds / totalSeconds).ToString("0", CultureInfo.CurrentCulture) + "%";
                point.LabelForeColor = Color.White;
                point.Font = PieLabelFont;
            }

            btnExport.Enabled = result.Rows.Count > 0;
            var incomplete = result.Rows.Sum(r => r.IncompleteVisitCount);
            var inside = result.Rows.Sum(r => r.OpenVisitCount);
            lblStatus.Text = result.Rows.Count == 0
                ? "No records found in the selected range."
                : result.Rows.Count + " rows. Incomplete AUTO_OUT visits: " + incomplete
                  + " (not counted, correct them in Management > Review). Inside now: " + inside + ".";
        }

        private static string ExitText(VisitDetail d)
        {
            if (!d.LeftAtUtc.HasValue) { return "Inside"; }
            var text = d.LeftAtUtc.Value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
            return text + (d.IsAutoClosed ? " (AUTO_OUT)" : d.IsManual ? " (MANUAL)" : "");
        }

        private static string KindText(VisitDetail d)
        {
            switch (d.Kind)
            {
                case VisitKind.Unverified: return "Unverified (not counted)";
                case VisitKind.Inside: return "Inside now";
                default: return d.IsManual ? "Verified (manual)" : "Verified (card)";
            }
        }

        private static void SetHeaders(DataGridView grid, params string[] headers)
        {
            for (var i = 0; i < headers.Length && i < grid.Columns.Count; i++)
            {
                grid.Columns[i].HeaderText = headers[i];
            }
        }

        /// <summary>Returns to the previous screen (Dashboard): closes this window and activates its owner.</summary>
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
                dialog.FileName = "statistics_" + DateTime.Today.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".csv";

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    // Writes the same data that is on screen; no new query or recalculation.
                    await _exportService.WriteCsvAsync(_lastResult.Rows, _lastFilter, dialog.FileName);
                    lblStatus.Text = "CSV saved: " + dialog.FileName;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Could not write the CSV file: " + ex.Message, "Error",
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
            lblStatus.Text = "Database error: " + ex.Message;
        }
    }
}
