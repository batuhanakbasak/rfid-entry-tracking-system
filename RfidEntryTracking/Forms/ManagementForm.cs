using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using RfidEntryTracking.Auth;
using RfidEntryTracking.Data;
using RfidEntryTracking.Services;

namespace RfidEntryTracking
{
    public partial class ManagementForm : Form
    {
        private const int SqlErrorUniqueConstraint = 2627;
        private const int SqlErrorUniqueIndex = 2601;
        private const int SqlErrorForeignKey = 547;

        private readonly OfficeRepository _officeRepository = new OfficeRepository();
        private List<Office> _allOffices = new List<Office>();
        private int? _selectedOfficeId;
        private readonly AuthSession _session;
        private Font _statusFont;   // one bold font for the status cells, disposed with the form

        public ManagementForm() : this(null)
        {
        }

        public ManagementForm(AuthSession session)
        {
            _session = session;
            InitializeComponent();
            dgvOffices.AutoGenerateColumns = false;
            InitializeStaffTab();
            InitializeCardsTab();
            InitializeReviewTab();
            // Leaving a tab always ends a pending "Read Card": a tap must never be swallowed silently.
            tabManagement.SelectedIndexChanged += (s, e) => AppCoordinator.Instance.EndEnrollment();
            Disposed += (s, e) => { if (_statusFont != null) { _statusFont.Dispose(); } };
            Theme.Apply(this);
        }

        private void ManagementForm_Load(object sender, EventArgs e)
        {
            LoadOffices(null);
        }

        // Reads every office from the database, then shows the ones that match the search box.
        private void LoadOffices(int? officeIdToSelect)
        {
            var error = RunDb(() => _allOffices = _officeRepository.GetAll(), "Could not load offices.\n\n");
            if (error != null)
            {
                ShowError(error);
                return;
            }

            // A just-saved office hidden by the search would look lost, so drop the search.
            if (officeIdToSelect != null
                && !_allOffices.Any(o => o.OfficeId == officeIdToSelect.Value && MatchesSearch(o)))
            {
                txtOfficeSearch.TextChanged -= txtOfficeSearch_TextChanged;
                txtOfficeSearch.Clear();
                txtOfficeSearch.TextChanged += txtOfficeSearch_TextChanged;
            }

            ShowOffices(officeIdToSelect);
        }

        private void ShowOffices(int? officeIdToSelect)
        {
            dgvOffices.DataSource = _allOffices.Where(MatchesSearch).ToList();
            dgvOffices.ClearSelection();
            ClearOfficeFields();

            if (officeIdToSelect == null)
            {
                return;
            }

            foreach (DataGridViewRow row in dgvOffices.Rows)
            {
                var office = (Office)row.DataBoundItem;
                if (office.OfficeId == officeIdToSelect.Value)
                {
                    dgvOffices.CurrentCell = row.Cells[colOfficeName.Index];
                    break;
                }
            }
        }

        private bool MatchesSearch(Office office)
        {
            string search = txtOfficeSearch.Text.Trim();
            if (search.Length == 0)
            {
                return true;
            }

            bool nameMatches = CultureInfo.CurrentCulture.CompareInfo
                .IndexOf(office.Name, search, CompareOptions.IgnoreCase) >= 0;
            bool idMatches = office.OfficeId.ToString(CultureInfo.InvariantCulture) == search;
            return nameMatches || idMatches;
        }

        private void txtOfficeSearch_TextChanged(object sender, EventArgs e)
        {
            ShowOffices(_selectedOfficeId);
        }

        private Office GetSelectedOffice()
        {
            if (dgvOffices.SelectedRows.Count == 0)
            {
                return null;
            }

            return (Office)dgvOffices.SelectedRows[0].DataBoundItem;
        }

        private void ClearOfficeFields()
        {
            _selectedOfficeId = null;
            btnOfficeSave.Enabled = false;
            btnOfficeDelete.Enabled = false;
            txtOfficeName.Clear();
            chkOfficeActive.Checked = true;
        }

        private void dgvOffices_SelectionChanged(object sender, EventArgs e)
        {
            var office = GetSelectedOffice();
            if (office == null)
            {
                ClearOfficeFields();
                return;
            }

            _selectedOfficeId = office.OfficeId;
            btnOfficeSave.Enabled = true;
            btnOfficeDelete.Enabled = true;
            txtOfficeName.Text = office.Name;
            chkOfficeActive.Checked = office.IsActive;
        }

        private void dgvOffices_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex == colOfficeStatus.Index && e.Value != null)
            {
                e.Value = RecordStatus.ToText((string)e.Value);
                e.FormattingApplied = true;
            }
        }

        // Right click does not change the selection; the menu acts on the left-click selection.
        private void cmsOffices_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            var office = GetSelectedOffice();
            bool hasSelection = office != null;

            mnuOfficeSave.Enabled = hasSelection;
            mnuOfficeDelete.Enabled = hasSelection;
            mnuOfficeToggleActive.Enabled = hasSelection;
            mnuOfficeToggleActive.Text = hasSelection && !office.IsActive ? "Set active" : "Set inactive";
        }

        private void btnOfficeAdd_Click(object sender, EventArgs e)
        {
            string name = ReadOfficeName();
            if (name == null)
            {
                return;
            }

            bool isActive = chkOfficeActive.Checked;
            SaveOffice(() => _officeRepository.Insert(name, isActive));
        }

        private void btnOfficeSave_Click(object sender, EventArgs e)
        {
            string name = ReadOfficeName();
            if (name == null || _selectedOfficeId == null)
            {
                return;
            }

            int officeId = _selectedOfficeId.Value;
            bool isActive = chkOfficeActive.Checked;
            var current = GetSelectedOffice();
            if (!isActive && current != null && current.IsActive
                && !ConfirmDeactivate("Office \"" + current.Name + "\"", () => _visitRepository.CountOpenForOffice(officeId)))
            {
                return;
            }
            SaveOffice(() =>
            {
                _officeRepository.Update(officeId, name, isActive);
                return officeId;
            });
        }

        // Uses the saved name, not the text box, so unsaved edits are not written by accident.
        private void mnuOfficeToggleActive_Click(object sender, EventArgs e)
        {
            var office = GetSelectedOffice();
            if (office == null)
            {
                return;
            }

            if (office.IsActive
                && !ConfirmDeactivate("Office \"" + office.Name + "\"", () => _visitRepository.CountOpenForOffice(office.OfficeId)))
            {
                return;
            }

            SaveOffice(() =>
            {
                _officeRepository.Update(office.OfficeId, office.Name, !office.IsActive);
                return office.OfficeId;
            });
        }

        private void btnOfficeDelete_Click(object sender, EventArgs e)
        {
            var office = GetSelectedOffice();
            if (office == null)
            {
                return;
            }

            var answer = MessageBox.Show(
                this,
                "\"" + office.Name + "\" (Id: " + office.OfficeId + ") will be deleted.\n\nThis cannot be undone.",
                "Delete Office",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                return;
            }

            var error = RunDb(() => _officeRepository.Delete(office.OfficeId), "Could not delete the office.\n\n",
                IsForeignKey, "This office has staff, devices or visit records and cannot be deleted.\n\nSet it inactive instead.");
            if (error != null) { ShowError(error); }
            LoadOffices(null);
        }

        private string ReadOfficeName()
        {
            string name = txtOfficeName.Text.Trim();
            if (name.Length == 0)
            {
                ShowError("Office name cannot be empty.");
                txtOfficeName.Focus();
                return null;
            }

            return name;
        }

        private void SaveOffice(Func<int> save)
        {
            var officeId = 0;
            var error = RunDb(() => officeId = save(), "Could not save the office.\n\n",
                IsDuplicate, "An office with this name already exists.");
            if (error == null)
            {
                LoadOffices(officeId);
                return;
            }

            ShowError(error);
            txtOfficeName.Focus();
        }

        private void ShowError(string message)
        {
            MessageBox.Show(this, message, "Management", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // ---- Helpers shared by the Offices, Staff and Cards tabs ----

        private static bool IsDuplicate(SqlException ex)
        {
            return ex.Number == SqlErrorUniqueConstraint || ex.Number == SqlErrorUniqueIndex;
        }

        private static bool IsForeignKey(SqlException ex)
        {
            return ex.Number == SqlErrorForeignKey;
        }

        // Runs a database action. Returns null on success, otherwise the text to show the user.
        // A SqlException matching isSpecial gets specialMessage instead of the generic text.
        private static string RunDb(Action action, string failPrefix,
            Func<SqlException, bool> isSpecial = null, string specialMessage = null)
        {
            return DbCall.Run(action, failPrefix, isSpecial, specialMessage);
        }

        private static DataGridView CreateGrid()
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
                RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
        }

        private static void AddColumn(DataGridView grid, string header, string property, float weight, string name = null)
        {
            var column = new DataGridViewTextBoxColumn { HeaderText = header, DataPropertyName = property, FillWeight = weight };
            if (name != null) { column.Name = name; }
            grid.Columns.Add(column);
        }

        private static GroupBox CreateGroup(string title)
        {
            return new GroupBox { Text = title, Location = new Point(6, 12), Size = new Size(350, 330) };
        }

        private static void AddLabel(GroupBox group, string text, int y)
        {
            group.Controls.Add(new Label { Text = text, Location = new Point(15, y), AutoSize = true });
        }

        private static Button CreateButton(string text, int x, int y, bool enabled = true)
        {
            return new Button { Text = text, Location = new Point(x, y), Width = 100, Enabled = enabled };
        }

        // Grid on the left (Fill is added first), details panel on the right.
        private TabPage AddTab(string title, DataGridView grid, GroupBox group)
        {
            var page = new TabPage(title) { UseVisualStyleBackColor = true };
            var side = new Panel { Dock = DockStyle.Right, Width = 362 };
            side.Controls.Add(group);
            page.Controls.Add(grid);
            page.Controls.Add(side);
            tabManagement.TabPages.Add(page);
            return page;
        }

        // Add is only for a new record; Update/Toggle/Delete only for a selected one.
        private static void SetEditMode(bool editing, Button add, params Button[] editButtons)
        {
            add.Enabled = !editing;
            foreach (var button in editButtons) { button.Enabled = editing; }
        }

        private static void ClearGridSelection(DataGridView grid)
        {
            grid.ClearSelection();
            grid.CurrentCell = null;
        }

        private static void SelectRow<T>(DataGridView grid, Func<T, bool> match) where T : class
        {
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (match((T)row.DataBoundItem))
                {
                    grid.CurrentCell = row.Cells[1];
                    row.Selected = true;
                    return;
                }
            }
        }

        private void ColorStatusCell(DataGridView grid, string column, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex == grid.Columns[column].Index && e.Value != null)
            {
                if (_statusFont == null) { _statusFont = new Font(grid.Font, FontStyle.Bold); }
                e.CellStyle.ForeColor = (string)e.Value == RecordStatus.ToText(RecordStatus.Active)
                    ? Color.ForestGreen : Color.Firebrick;
                e.CellStyle.Font = _statusFont;
            }
        }

        // Deactivating a person or office that still has people inside: warn first.
        // True = go on. Open visits keep running; the admin can close them from the Dashboard.
        private bool ConfirmDeactivate(string what, Func<int> countOpenVisits)
        {
            var open = 0;
            var error = RunDb(() => open = countOpenVisits(), "Could not check the open visits.\n\n");
            if (error != null)
            {
                ShowError(error);
                return false;
            }
            if (open == 0) { return true; }

            return MessageBox.Show(this,
                what + " has " + open + " open visit(s): someone is inside right now.\n\n" +
                "Once inactive, their card is rejected and they cannot check out by tapping. " +
                "Close the visit from the Dashboard (Close Visit) afterwards.\n\nDeactivate anyway?",
                "Open visits", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        private bool ConfirmDelete(string question, string title)
        {
            return MessageBox.Show(this, question, title, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
        }
    }
}
