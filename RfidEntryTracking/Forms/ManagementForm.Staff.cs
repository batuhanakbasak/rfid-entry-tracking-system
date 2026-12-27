using System;
using System.Drawing;
using System.Windows.Forms;
using RfidEntryTracking.Data;

namespace RfidEntryTracking
{
    // "Staff" tab: list, add, update, activate/deactivate and delete staff.
    // Built in code with the shared helpers in ManagementForm.cs (same layout as the cards tab).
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
        private Button btnStaffToggle;
        private Button btnStaffDelete;
        private Label lblStaffInfo;

        private void InitializeStaffTab()
        {
            dgvStaff = CreateGrid();
            AddColumn(dgvStaff, "Staff ID", "StaffId", 50);
            AddColumn(dgvStaff, "First Name", "FirstName", 80);
            AddColumn(dgvStaff, "Last Name", "LastName", 80);
            AddColumn(dgvStaff, "Office", "OfficeName", 80);
            AddColumn(dgvStaff, "Status", "StatusText", 50, "colStaffStatus");

            var group = CreateGroup("Staff Details");
            txtStaffId = new TextBox { Location = new Point(80, 30), Width = 260, ReadOnly = true, TabStop = false };
            txtStaffFirst = new TextBox { Location = new Point(80, 65), Width = 260, MaxLength = 80 };
            txtStaffLast = new TextBox { Location = new Point(80, 100), Width = 260, MaxLength = 80 };
            cmbStaffOffice = new ComboBox
            {
                Location = new Point(80, 135), Width = 260, DropDownStyle = ComboBoxStyle.DropDownList,
                DisplayMember = "Name", ValueMember = "OfficeId"
            };
            chkStaffActive = new CheckBox { Text = "Active", Location = new Point(80, 170), Checked = true, AutoSize = true };
            btnStaffAdd = CreateButton("Add", 15, 205);
            btnStaffUpdate = CreateButton("Update", 125, 205, false);
            var btnStaffClear = CreateButton("Clear", 235, 205);
            btnStaffToggle = CreateButton("Toggle Status", 15, 242, false);
            btnStaffDelete = CreateButton("Delete", 125, 242, false);
            lblStaffInfo = new Label { Location = new Point(15, 280), Size = new Size(325, 45) };

            AddLabel(group, "Staff ID", 34);
            AddLabel(group, "First Name", 69);
            AddLabel(group, "Last Name", 104);
            AddLabel(group, "Office", 139);
            group.Controls.AddRange(new Control[]
            {
                txtStaffId, txtStaffFirst, txtStaffLast, cmbStaffOffice, chkStaffActive,
                btnStaffAdd, btnStaffUpdate, btnStaffClear, btnStaffToggle, btnStaffDelete, lblStaffInfo
            });
            var page = AddTab("Staff", dgvStaff, group);

            dgvStaff.SelectionChanged += dgvStaff_SelectionChanged;
            dgvStaff.CellFormatting += (s, e) => ColorStatusCell(dgvStaff, "colStaffStatus", e);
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
            var error = RunDb(() =>
            {
                var offices = _staffOfficeRepository.GetAll().FindAll(o => o.IsActive);
                var previousOffice = cmbStaffOffice.SelectedValue;
                cmbStaffOffice.DataSource = offices;
                if (previousOffice != null) { cmbStaffOffice.SelectedValue = previousOffice; }

                dgvStaff.DataSource = _staffRepository.GetAll();
            }, "Could not load staff.\n\n");
            if (error != null)
            {
                ShowError(error);
                return;
            }

            ClearGridSelection(dgvStaff);
            if (staffIdToSelect != null)
            {
                SelectRow<StaffRecord>(dgvStaff, s => s.StaffId == staffIdToSelect.Value);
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
            chkStaffActive.Checked = staff == null || staff.Status == RecordStatus.Active;
            if (staff != null) { cmbStaffOffice.SelectedValue = staff.OfficeId; }
        }

        // ID filled = editing an existing person (Update); empty = new person (Add).
        private void UpdateStaffButtons()
        {
            SetEditMode(txtStaffId.Text.Length > 0, btnStaffAdd, btnStaffUpdate, btnStaffToggle, btnStaffDelete);
        }

        private void ClearStaffFields(string message)
        {
            ClearGridSelection(dgvStaff);
            FillStaffFields(null);
            lblStaffInfo.Text = message;
            UpdateStaffButtons();
        }

        // Returns false (and says why) when the fields are not valid.
        private bool ReadStaffFields(out string first, out string last, out int officeId)
        {
            first = txtStaffFirst.Text.Trim();
            last = txtStaffLast.Text.Trim();
            officeId = 0;
            if (first.Length == 0 || last.Length == 0)
            {
                lblStaffInfo.Text = "First and last name are required.";
                return false;
            }
            if (cmbStaffOffice.SelectedValue == null)
            {
                lblStaffInfo.Text = "Select an active office.";
                return false;
            }
            officeId = (int)cmbStaffOffice.SelectedValue;
            return true;
        }

        private void btnStaffAdd_Click(object sender, EventArgs e)
        {
            string first, last; int officeId;
            if (!ReadStaffFields(out first, out last, out officeId)) { return; }

            var error = RunDb(() => _staffRepository.Insert(first, last, officeId, chkStaffActive.Checked), "Could not add: ");
            if (error != null) { lblStaffInfo.Text = error; return; }

            LoadStaff(null);
            lblStaffInfo.Text = "Staff added: " + first + " " + last;
        }

        private void btnStaffUpdate_Click(object sender, EventArgs e)
        {
            var staff = GetSelectedStaff();
            string first, last; int officeId;
            if (staff == null || !ReadStaffFields(out first, out last, out officeId)) { return; }

            if (!chkStaffActive.Checked && staff.Status == RecordStatus.Active
                && !ConfirmDeactivate(staff.FullName, () => _visitRepository.CountOpenForStaff(staff.StaffId)))
            {
                return;
            }

            var error = RunDb(() => _staffRepository.Update(staff.StaffId, first, last, officeId, chkStaffActive.Checked),
                "Could not update: ");
            if (error != null) { lblStaffInfo.Text = error; return; }

            LoadStaff(staff.StaffId);
            lblStaffInfo.Text = "Staff updated: " + first + " " + last;
        }

        private void btnStaffToggle_Click(object sender, EventArgs e)
        {
            var staff = GetSelectedStaff();
            if (staff == null) { return; }

            var makeActive = staff.Status != RecordStatus.Active;
            if (!makeActive && !ConfirmDeactivate(staff.FullName, () => _visitRepository.CountOpenForStaff(staff.StaffId)))
            {
                return;
            }

            var error = RunDb(() => _staffRepository.SetStatus(staff.StaffId, makeActive), "Could not change status: ");
            if (error != null) { lblStaffInfo.Text = error; return; }

            LoadStaff(staff.StaffId);
            lblStaffInfo.Text = staff.FullName + " set to " + (makeActive ? "active" : "inactive") + ".";
        }

        private void btnStaffDelete_Click(object sender, EventArgs e)
        {
            var staff = GetSelectedStaff();
            if (staff == null || !ConfirmDelete("Delete " + staff.FullName + "?", "Delete staff")) { return; }

            var error = RunDb(() => _staffRepository.Delete(staff.StaffId), "Could not delete: ",
                IsForeignKey, "Staff with cards or visit records cannot be deleted. Set inactive instead.");
            if (error != null) { lblStaffInfo.Text = error; return; }

            LoadStaff(null);
            lblStaffInfo.Text = "Staff deleted: " + staff.FullName;
        }
    }
}
