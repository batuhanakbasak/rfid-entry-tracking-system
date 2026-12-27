using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using RfidEntryTracking.Data;
using RfidEntryTracking.Services;
using RfidEntryTracking.Statistics;

namespace RfidEntryTracking
{
    // Dashboard > History: read-only list of attendance records, grouped by day, newest first.
    // It reads dbo.Attendance directly and is independent of the in-memory scan log.
    // Corrections are not made here; they stay in Management > Review.
    public class HistoryPanel : UserControl
    {
        private class OfficeItem
        {
            public int? Id;
            public string Name;
            public override string ToString() { return Name; }
        }

        private class ExitItem
        {
            public HistoryExit Value;
            public string Name;
            public override string ToString() { return Name; }
        }

        private static readonly Color DayBack = Color.FromArgb(219, 226, 240);
        private static readonly Color DayFore = Color.FromArgb(24, 32, 48);
        private static readonly Color InsideBack = Color.FromArgb(219, 234, 254);
        private static readonly Color UnverifiedBack = Color.FromArgb(254, 243, 199);
        private static readonly Color UnverifiedFore = Color.FromArgb(146, 64, 14);

        private readonly HistoryRepository _repository = new HistoryRepository();
        private readonly OfficeRepository _offices = new OfficeRepository();
        private readonly DateTimePicker _from = new DateTimePicker();
        private readonly DateTimePicker _to = new DateTimePicker();
        private readonly TextBox _name = new TextBox();
        private readonly ComboBox _office = new ComboBox();
        private readonly ComboBox _exit = new ComboBox();
        private readonly Button _refresh = new Button();
        private readonly Button _clear = new Button();
        private readonly Label _status = new Label();
        private readonly DataGridView _grid = new DataGridView();
        private readonly Font _dayFont;
        private bool _suppress;
        private bool _officesLoaded;
        private int _request;

        public HistoryPanel()
        {
            _dayFont = new Font(Font, FontStyle.Bold);
            BuildLayout();
            ResetFilters();
        }

        // Loads (or reloads) the list with the current filters.
        public void RefreshData()
        {
            if (!_officesLoaded) { LoadOffices(); }

            var from = _from.Value.Date;
            var to = _to.Value.Date;
            if (from > to)
            {
                SetStatus("The start date is after the end date.", true);
                return;
            }

            var filter = new HistoryFilter
            {
                FromDay = from,
                ToDay = to,
                NameContains = _name.Text,
                OfficeId = (_office.SelectedItem as OfficeItem) == null ? null : ((OfficeItem)_office.SelectedItem).Id,
                Exit = (_exit.SelectedItem as ExitItem) == null ? HistoryExit.Any : ((ExitItem)_exit.SelectedItem).Value
            };

            var request = ++_request;
            SetStatus("Loading...", false);
            System.Threading.Tasks.Task.Run(() =>
            {
                HistoryResult result = null;
                var error = DbCall.Run(() => result = _repository.Search(filter), "Could not load the history: ");
                RunOnUi(() => { if (request == _request) { Show(result, error); } });
            });
        }

        private void Show(HistoryResult result, string error)
        {
            if (result == null)
            {
                _grid.Rows.Clear();
                SetStatus(error ?? "Could not load the history.", true);
                return;
            }

            var rows = HistoryGrouping.Build(result.Records, DateTime.Now);
            _grid.SuspendLayout();
            _grid.Rows.Clear();
            var now = DateTime.UtcNow;
            foreach (var row in rows)
            {
                if (row.IsHeader) { AddHeaderRow(row); } else { AddVisitRow(row.Record, now); }
            }
            _grid.ClearSelection();
            _grid.ResumeLayout();

            var text = result.Records.Count + (result.Records.Count == 1 ? " visit" : " visits");
            if (result.Truncated) { text = "Showing the newest " + HistoryRepository.MaxRows + " visits - narrow the filters to see older ones."; }
            else if (result.Records.Count == 0) { text = "No records for these filters."; }
            SetStatus(text, result.Truncated);
        }

        private void AddHeaderRow(HistoryRow row)
        {
            var index = _grid.Rows.Add();
            var r = _grid.Rows[index];
            r.Tag = row;
            r.DefaultCellStyle.BackColor = DayBack;
            r.DefaultCellStyle.ForeColor = DayFore;
            r.DefaultCellStyle.SelectionBackColor = DayBack;
            r.DefaultCellStyle.SelectionForeColor = DayFore;
        }

        private void AddVisitRow(HistoryRecord rec, DateTime nowUtc)
        {
            var left = rec.LeftLocal.HasValue ? rec.LeftLocal.Value.ToString("yyyy-MM-dd HH:mm") : "";
            var index = _grid.Rows.Add(
                rec.StaffId, rec.FullName, rec.OfficeName,
                rec.EnteredLocal.ToString("yyyy-MM-dd HH:mm"), left,
                DurationFormat.HoursMinutesPadded(rec.Seconds(nowUtc)),
                rec.Status, rec.EntryType, rec.ExitType);
            var r = _grid.Rows[index];
            r.Tag = rec;
            if (rec.IsInside)
            {
                r.DefaultCellStyle.BackColor = InsideBack;
            }
            else if (rec.IsAutoOut)
            {
                r.DefaultCellStyle.BackColor = UnverifiedBack;
                r.DefaultCellStyle.ForeColor = UnverifiedFore;
                r.Cells[6].Value = "Unverified (not corrected)";
            }
        }

        // ---- layout ----------------------------------------------------------------

        private void BuildLayout()
        {
            _from.Format = DateTimePickerFormat.Custom; _from.CustomFormat = "yyyy-MM-dd";
            _to.Format = DateTimePickerFormat.Custom; _to.CustomFormat = "yyyy-MM-dd";
            _office.DropDownStyle = ComboBoxStyle.DropDownList;
            _exit.DropDownStyle = ComboBoxStyle.DropDownList;
            _name.MaxLength = 100;

            AddLabel("From", 6, 12);
            Place(_from, 50, 8, 105);
            AddLabel("To", 168, 12);
            Place(_to, 190, 8, 105);
            AddLabel("Name", 310, 12);
            Place(_name, 352, 8, 170);

            AddLabel("Office", 6, 44);
            Place(_office, 50, 40, 150);
            AddLabel("Exit type", 214, 44);
            Place(_exit, 275, 40, 130);

            _refresh.Text = "Refresh"; _refresh.Size = new Size(90, 26); _refresh.Location = new Point(420, 38);
            _clear.Text = "Clear filters"; _clear.Size = new Size(100, 26); _clear.Location = new Point(516, 38);
            Controls.Add(_refresh);
            Controls.Add(_clear);

            _status.AutoSize = false;
            _status.Location = new Point(6, 74);
            _status.Size = new Size(Width - 12, 20);
            _status.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_status);

            _grid.Location = new Point(6, 98);
            _grid.Size = new Size(Width - 12, Height - 104);
            _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            AddColumn("Staff ID", 40);
            AddColumn("Name", 110);
            AddColumn("Office", 80);
            AddColumn("Entered", 90);
            AddColumn("Left", 90);
            AddColumn("Time (HH:mm)", 60);
            AddColumn("Status", 100);
            AddColumn("Entry type", 60);
            AddColumn("Exit type", 65);
            _grid.CellPainting += Grid_CellPainting;
            Controls.Add(_grid);

            _exit.Items.Add(new ExitItem { Value = HistoryExit.Any, Name = "All" });
            _exit.Items.Add(new ExitItem { Value = HistoryExit.Rfid, Name = "RFID" });
            _exit.Items.Add(new ExitItem { Value = HistoryExit.Manual, Name = "MANUAL" });
            _exit.Items.Add(new ExitItem { Value = HistoryExit.AutoOut, Name = "AUTO_OUT" });
            _exit.Items.Add(new ExitItem { Value = HistoryExit.Inside, Name = "Inside now" });

            _refresh.Click += (s, e) => RefreshData();
            _clear.Click += (s, e) => { ResetFilters(); RefreshData(); };
            _name.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; RefreshData(); }
            };
            EventHandler changed = (s, e) => { if (!_suppress && IsHandleCreated) { RefreshData(); } };
            _from.ValueChanged += changed;
            _to.ValueChanged += changed;
            _office.SelectedIndexChanged += changed;
            _exit.SelectedIndexChanged += changed;
        }

        private void AddLabel(string text, int x, int y)
        {
            Controls.Add(new Label { Text = text, AutoSize = true, Location = new Point(x, y) });
        }

        private void Place(Control control, int x, int y, int width)
        {
            control.Location = new Point(x, y);
            control.Width = width;
            Controls.Add(control);
        }

        private void AddColumn(string header, float weight)
        {
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = header, FillWeight = weight, MinimumWidth = 50, SortMode = DataGridViewColumnSortMode.NotSortable
            });
        }

        public void ResetFilters()
        {
            _suppress = true;
            try
            {
                _from.Value = DateTime.Today;
                _to.Value = DateTime.Today;
                _name.Text = "";
                if (_office.Items.Count > 0) { _office.SelectedIndex = 0; }
                _exit.SelectedIndex = 0;
            }
            finally { _suppress = false; }
        }

        private void LoadOffices()
        {
            List<Office> list = null;
            DbCall.Run(() => list = _offices.GetAll(), "Could not load the offices: ");
            if (list == null) { return; }   // retried on the next refresh

            _suppress = true;
            try
            {
                _office.Items.Clear();
                _office.Items.Add(new OfficeItem { Id = null, Name = "All offices" });
                foreach (var o in list) { _office.Items.Add(new OfficeItem { Id = o.OfficeId, Name = o.Name }); }
                _office.SelectedIndex = 0;
                _officesLoaded = true;
            }
            finally { _suppress = false; }
        }

        private void SetStatus(string text, bool warning)
        {
            _status.Text = text;
            _status.ForeColor = warning ? UnverifiedFore : Color.FromArgb(71, 85, 105);
        }

        // A day heading spans the whole row: the first cell paints the full row once,
        // the other cells paint nothing.
        private void Grid_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) { return; }
            var row = _grid.Rows[e.RowIndex].Tag as HistoryRow;
            if (row == null || !row.IsHeader) { return; }

            if (e.ColumnIndex == 0)
            {
                var width = 0;
                foreach (DataGridViewColumn c in _grid.Columns) { if (c.Visible) { width += c.Width; } }
                var full = new Rectangle(e.CellBounds.X, e.CellBounds.Y, width, e.CellBounds.Height);
                using (var back = new SolidBrush(DayBack)) { e.Graphics.FillRectangle(back, full); }
                var text = new Rectangle(full.X + 8, full.Y, full.Width - 8, full.Height);
                TextRenderer.DrawText(e.Graphics, row.HeaderText, _dayFont, text, DayFore,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
            e.Handled = true;
        }

        private void RunOnUi(Action action)
        {
            if (IsDisposed || !IsHandleCreated) { return; }
            try { BeginInvoke(action); }
            catch (InvalidOperationException) { /* closing */ }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _dayFont.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
