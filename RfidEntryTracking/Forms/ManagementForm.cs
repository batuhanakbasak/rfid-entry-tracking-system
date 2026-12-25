using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using RfidEntryTracking.Data;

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

        public ManagementForm()
        {
            InitializeComponent();
            dgvOffices.AutoGenerateColumns = false;
            InitializeStaffTab();
            InitializeCardsTab();
        }

        private void ManagementForm_Load(object sender, EventArgs e)
        {
            LoadOffices(null);
        }

        // Reads every office from the database, then shows the ones that match the search box.
        private void LoadOffices(int? officeIdToSelect)
        {
            try
            {
                _allOffices = _officeRepository.GetAll();
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                ShowError("Ofisler yüklenemedi.\n\n" + ex.Message);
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
                e.Value = (string)e.Value == OfficeRepository.StatusActive ? "Aktif" : "Pasif";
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
            mnuOfficeToggleActive.Text = hasSelection && !office.IsActive ? "Aktif yap" : "Pasif yap";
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
                "\"" + office.Name + "\" (Id: " + office.OfficeId + ") silinsin mi?\n\nBu işlem geri alınamaz.",
                "Ofis Sil",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                return;
            }

            try
            {
                _officeRepository.Delete(office.OfficeId);
                LoadOffices(null);
            }
            catch (SqlException ex) when (ex.Number == SqlErrorForeignKey)
            {
                ShowError("Bu ofise bağlı kişi, cihaz veya giriş kaydı olduğu için silinemez.\n\nSilmek yerine pasife alın.");
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                ShowError("Ofis silinemedi.\n\n" + ex.Message);
                LoadOffices(null);
            }
        }

        private string ReadOfficeName()
        {
            string name = txtOfficeName.Text.Trim();
            if (name.Length == 0)
            {
                ShowError("Ofis adı boş bırakılamaz.");
                txtOfficeName.Focus();
                return null;
            }

            return name;
        }

        private void SaveOffice(Func<int> save)
        {
            try
            {
                LoadOffices(save());
            }
            catch (SqlException ex) when (ex.Number == SqlErrorUniqueConstraint || ex.Number == SqlErrorUniqueIndex)
            {
                ShowError("Bu adda bir ofis zaten var.");
                txtOfficeName.Focus();
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                ShowError("Ofis kaydedilemedi.\n\n" + ex.Message);
            }
        }

        private void ShowError(string message)
        {
            MessageBox.Show(this, message, "Yönetim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
