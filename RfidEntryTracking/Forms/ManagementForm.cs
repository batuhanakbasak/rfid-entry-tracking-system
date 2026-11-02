using System;
using System.Data.SqlClient;
using System.Windows.Forms;
using RfidEntryTracking.Data;

namespace RfidEntryTracking
{
    public partial class ManagementForm : Form
    {
        private const int SqlErrorUniqueConstraint = 2627;
        private const int SqlErrorUniqueIndex = 2601;

        private readonly OfficeRepository _officeRepository = new OfficeRepository();
        private int? _selectedOfficeId;

        public ManagementForm()
        {
            InitializeComponent();
            dgvOffices.AutoGenerateColumns = false;
        }

        private void ManagementForm_Load(object sender, EventArgs e)
        {
            LoadOffices(null);
        }

        private void LoadOffices(int? officeIdToSelect)
        {
            try
            {
                dgvOffices.DataSource = _officeRepository.GetAll();
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                ShowError("Ofisler yüklenemedi.\n\n" + ex.Message);
                return;
            }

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

        private void ClearOfficeFields()
        {
            _selectedOfficeId = null;
            btnOfficeSave.Enabled = false;
            txtOfficeName.Clear();
            chkOfficeActive.Checked = true;
        }

        private void dgvOffices_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvOffices.SelectedRows.Count == 0)
            {
                ClearOfficeFields();
                return;
            }

            var office = (Office)dgvOffices.SelectedRows[0].DataBoundItem;
            _selectedOfficeId = office.OfficeId;
            btnOfficeSave.Enabled = true;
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
