using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using RfidEntryTracking.Data;

namespace RfidEntryTracking
{
    // "Personel" tab: list, add, update, activate/deactivate and delete staff.
    // Built in code, same layout and behavior as the cards tab.
    public partial class ManagementForm
    {
        private readonly StaffRepository _staffRepository = new StaffRepository();
        private readonly OfficeRepository _staffOfficeRepository = new OfficeRepository();

        private DataGridView dgvStaff;
        private TextBox txtStaffId;
        private TextBox txtStaffFirst;
        private TextBox txtStaffLast;
        private ComboBox cmbStaffOffice;
        private CheckBox chkStaffActive;
        private Button btnStaffAdd;
        private Button btnStaffUpdate;
        private Button btnStaffClear;
        private Button btnStaffToggle;
        private Button btnStaffDelete;
        private Label lblStaffInfo;

        private void InitializeStaffTab()
        {
            var page = new TabPage("Personel") { UseVisualStyleBackColor = true };

            dgvStaff = new DataGridView
            {
                Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
                RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            dgvStaff.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Personel ID", DataPropertyName = "StaffId", FillWeight = 50 });
            dgvStaff.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ad", DataPropertyName = "FirstName", FillWeight = 80 });
            dgvStaff.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Soyad", DataPropertyName = "LastName", FillWeight = 80 });
            dgvStaff.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ofis", DataPropertyName = "OfficeName", FillWeight = 80 });
            dgvStaff.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStaffStatus", HeaderText = "Durum", DataPropertyName = "StatusText", FillWeight = 50 });

            var group = new GroupBox { Text = "Personel Bilgileri", Location = new Point(6, 12), Size = new Size(350, 330) };
            txtStaffId = new TextBox { Location = new Point(80, 30), Width = 260, ReadOnly = true, TabStop = false };
            txtStaffFirst = new TextBox { Location = new Point(80, 65), Width = 260, MaxLength = 80 };
            txtStaffLast = new TextBox { Location = new Point(80, 100), Width = 260, MaxLength = 80 };
            cmbStaffOffice = new ComboBox
            {
                Location = new Point(80, 135), Width = 260, DropDownStyle = ComboBoxStyle.DropDownList,
                DisplayMember = "Name", ValueMember = "OfficeId"
            };
            chkStaffActive = new CheckBox { Text = "Aktif", Location = new Point(80, 170), Checked = true, AutoSize = true };
            btnStaffAdd = new Button { Text = "Ekle", Location = new Point(15, 205), Width = 100 };
            btnStaffUpdate = new Button { Text = "Güncelle", Location = new Point(125, 205), Width = 100, Enabled = false };
            btnStaffClear = new Button { Text = "Temizle", Location = new Point(235, 205), Width = 100 };
            btnStaffToggle = new Button { Text = "Durum Değiştir", Location = new Point(15, 242), Width = 100, Enabled = false };
            btnStaffDelete = new Button { Text = "Sil", Location = new Point(125, 242), Width = 100, Enabled = false };
            lblStaffInfo = new Label { Location = new Point(15, 280), Size = new Size(325, 45), Text = "" };

            group.Controls.Add(new Label { Text = "Personel ID", Location = new Point(15, 34), AutoSize = true });
            group.Controls.Add(new Label { Text = "Ad", Location = new Point(15, 69), AutoSize = true });
            group.Controls.Add(new Label { Text = "Soyad", Location = new Point(15, 104), AutoSize = true });
            group.Controls.Add(new Label { Text = "Ofis", Location = new Point(15, 139), AutoSize = true });
            group.Controls.AddRange(new Control[]
            {
                txtStaffId, txtStaffFirst, txtStaffLast, cmbStaffOffice, chkStaffActive,
                btnStaffAdd, btnStaffUpdate, btnStaffClear, btnStaffToggle, btnStaffDelete, lblStaffInfo
            });
            var side = new Panel { Dock = DockStyle.Right, Width = 362 };
            side.Controls.Add(group);

            page.Controls.Add(dgvStaff); // Fill first, edge panel after
            page.Controls.Add(side);
            tabManagement.TabPages.Add(page);

            dgvStaff.SelectionChanged += dgvStaff_SelectionChanged;
            dgvStaff.CellFormatting += dgvStaff_CellFormatting;
            btnStaffAdd.Click += btnStaffAdd_Click;
            btnStaffUpdate.Click += btnStaffUpdate_Click;
            btnStaffClear.Click += (s, e) => ClearStaffFields("");
            btnStaffToggle.Click += btnStaffToggle_Click;
            btnStaffDelete.Click += btnStaffDelete_Click;
            tabManagement.SelectedIndexChanged += (s, e) =>
            {
                if (tabManagement.SelectedTab == page) { LoadStaff(null); }
            };
            UpdateStaffButtons();
        }

        private void LoadStaff(int? staffIdToSelect)
        {
            try
            {
                var offices = _staffOfficeRepository.GetAll().FindAll(o => o.IsActive);
                var previousOffice = cmbStaffOffice.SelectedValue;
                cmbStaffOffice.DataSource = offices;
                if (previousOffice != null) { cmbStaffOffice.SelectedValue = previousOffice; }

                dgvStaff.DataSource = _staffRepository.GetAll();
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                ShowError("Personel yüklenemedi.\n\n" + ex.Message);
                return;
            }

            dgvStaff.ClearSelection();
            dgvStaff.CurrentCell = null;
            if (staffIdToSelect != null)
            {
                foreach (DataGridViewRow row in dgvStaff.Rows)
                {
                    if (((StaffRecord)row.DataBoundItem).StaffId == staffIdToSelect.Value)
                    {
                        dgvStaff.CurrentCell = row.Cells[1];
                        row.Selected = true;
                        break;
                    }
                }
            }
            else
            {
                FillStaffFields(null);
            }
            UpdateStaffButtons();
        }

        private StaffRecord GetSelectedStaff()
        {
            return dgvStaff.SelectedRows.Count == 0 ? null : (StaffRecord)dgvStaff.SelectedRows[0].DataBoundItem;
        }

        private void dgvStaff_SelectionChanged(object sender, EventArgs e)
        {
            var staff = GetSelectedStaff();
            if (staff != null) { FillStaffFields(staff); }
            UpdateStaffButtons();
        }

        private void FillStaffFields(StaffRecord staff)
        {
            txtStaffId.Text = staff == null ? "" : staff.StaffId.ToString();
            txtStaffFirst.Text = staff == null ? "" : staff.FirstName;
            txtStaffLast.Text = staff == null ? "" : staff.LastName;
            chkStaffActive.Checked = staff == null || staff.Status == "active";
            if (staff != null) { cmbStaffOffice.SelectedValue = staff.OfficeId; }
        }

        // ID filled = editing an existing person (Update); empty = new person (Add).
        private void UpdateStaffButtons()
        {
            var hasId = txtStaffId.Text.Length > 0;
            btnStaffAdd.Enabled = !hasId;
            btnStaffUpdate.Enabled = hasId;
            btnStaffToggle.Enabled = hasId;
            btnStaffDelete.Enabled = hasId;
        }

        private void ClearStaffFields(string message)
        {
            dgvStaff.ClearSelection();
            dgvStaff.CurrentCell = null;
            FillStaffFields(null);
            lblStaffInfo.Text = message;
            UpdateStaffButtons();
        }

        private void dgvStaff_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex == dgvStaff.Columns["colStaffStatus"].Index && e.Value != null)
            {
                var active = (string)e.Value == "Aktif";
                e.CellStyle.ForeColor = active ? Color.ForestGreen : Color.Firebrick;
                e.CellStyle.Font = new Font(dgvStaff.Font, FontStyle.Bold);
            }
        }

        // Returns false (and says why) when the fields are not valid.
        private bool ReadStaffFields(out string first, out string last, out int officeId)
        {
            first = txtStaffFirst.Text.Trim();
            last = txtStaffLast.Text.Trim();
            officeId = 0;
            if (first.Length == 0 || last.Length == 0)
            {
                lblStaffInfo.Text = "Ad ve soyad boş olamaz.";
                return false;
            }
            if (cmbStaffOffice.SelectedValue == null)
            {
                lblStaffInfo.Text = "Aktif bir ofis seçin.";
                return false;
            }
            officeId = (int)cmbStaffOffice.SelectedValue;
            return true;
        }

        private void btnStaffAdd_Click(object sender, EventArgs e)
        {
            string first, last; int officeId;
            if (!ReadStaffFields(out first, out last, out officeId)) { return; }
            try
            {
                _staffRepository.Insert(first, last, officeId, chkStaffActive.Checked);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                lblStaffInfo.Text = "Eklenemedi: " + ex.Message;
                return;
            }
            LoadStaff(null);
            lblStaffInfo.Text = "Personel eklendi: " + first + " " + last;
        }

        private void btnStaffUpdate_Click(object sender, EventArgs e)
        {
            var staff = GetSelectedStaff();
            string first, last; int officeId;
            if (staff == null || !ReadStaffFields(out first, out last, out officeId)) { return; }
            try
            {
                _staffRepository.Update(staff.StaffId, first, last, officeId, chkStaffActive.Checked);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                lblStaffInfo.Text = "Güncellenemedi: " + ex.Message;
                return;
            }
            LoadStaff(staff.StaffId);
            lblStaffInfo.Text = "Personel güncellendi: " + first + " " + last;
        }

        private void btnStaffToggle_Click(object sender, EventArgs e)
        {
            var staff = GetSelectedStaff();
            if (staff == null) { return; }
            var makeActive = staff.Status != "active";
            try
            {
                _staffRepository.SetStatus(staff.StaffId, makeActive);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                lblStaffInfo.Text = "Durum değiştirilemedi: " + ex.Message;
                return;
            }
            LoadStaff(staff.StaffId);
            lblStaffInfo.Text = staff.FullName + " " + (makeActive ? "aktif" : "pasif") + " yapıldı.";
        }

        private void btnStaffDelete_Click(object sender, EventArgs e)
        {
            var staff = GetSelectedStaff();
            if (staff == null) { return; }
            if (MessageBox.Show(this, staff.FullName + " silinsin mi?", "Personel sil",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) { return; }
            try
            {
                _staffRepository.Delete(staff.StaffId);
            }
            catch (SqlException ex) when (ex.Number == SqlErrorForeignKey)
            {
                lblStaffInfo.Text = "Kartı veya giriş kaydı olan personel silinemez. Pasif yapın.";
                return;
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                lblStaffInfo.Text = "Silinemedi: " + ex.Message;
                return;
            }
            LoadStaff(null);
            lblStaffInfo.Text = "Personel silindi: " + staff.FullName;
        }
    }
}
