using System;
using System.Drawing;
using System.Windows.Forms;
using RfidEntryTracking.Auth;
using RfidEntryTracking.Data;
using RfidEntryTracking.Services;

namespace RfidEntryTracking
{
    // Dashboard tabs ("Live" = inside list + scan log, "History") and the Change Password button.
    // Built in code: the existing controls are moved into the first tab, nothing else changes.
    public partial class DashboardForm
    {
        private TabControl _tabs;
        private HistoryPanel _history;
        private Button _btnChangePassword;
        private Button _btnAddEntry;

        private void BuildTabs()
        {
            _tabs = new TabControl
            {
                Location = new Point(12, 132),
                Size = new Size(876, 496),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            var live = new TabPage("Live");
            var history = new TabPage("History");
            _tabs.TabPages.Add(live);
            _tabs.TabPages.Add(history);

            _history = new HistoryPanel { Dock = DockStyle.Fill };
            history.Controls.Add(_history);

            Controls.Remove(lblInsideTitle);
            Controls.Remove(btnCloseVisit);
            Controls.Remove(gridInside);
            Controls.Remove(lblLogTitle);
            Controls.Remove(lstScanLog);
            live.Controls.Add(lblInsideTitle);
            live.Controls.Add(btnCloseVisit);
            _btnAddEntry = new Button { Text = "Add Entry...", Size = new Size(120, 26), Anchor = AnchorStyles.Top | AnchorStyles.Left };
            _btnAddEntry.Click += btnAddEntry_Click;
            live.Controls.Add(_btnAddEntry);
            live.Controls.Add(gridInside);
            live.Controls.Add(lblLogTitle);
            live.Controls.Add(lstScanLog);

            // Positioned from the page size on every resize (anchors would be computed against
            // a page that has not been laid out yet).
            foreach (Control c in new Control[] { lblInsideTitle, btnCloseVisit, gridInside, lblLogTitle, lstScanLog })
            {
                c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            }
            live.Resize += (s, e) => LayoutLive(live);
            LayoutLive(live);

            Controls.Add(_tabs);
            _tabs.SelectedIndexChanged += (s, e) =>
            {
                if (_tabs.SelectedTab == history) { _history.RefreshData(); }
            };

            _btnChangePassword = new Button
            {
                Text = "Change Password",
                Location = new Point(642, 50),
                Size = new Size(120, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _btnChangePassword.Click += btnChangePassword_Click;
            Controls.Add(_btnChangePassword);
        }

        private void LayoutLive(TabPage page)
        {
            var w = page.ClientSize.Width;
            var h = page.ClientSize.Height;
            if (w < 100 || h < 100) { return; }
            lblInsideTitle.Location = new Point(6, 8);
            btnCloseVisit.Location = new Point(w - 126, 4);
            _btnAddEntry.Location = new Point(w - 252, 4);
            gridInside.Bounds = new Rectangle(6, 34, w - 12, 190);
            lblLogTitle.Location = new Point(6, 236);
            lstScanLog.Bounds = new Rectangle(6, 260, w - 12, Math.Max(40, h - 266));
        }

        private void btnAddEntry_Click(object sender, EventArgs e)
        {
            if (_session == null)
            {
                MessageBox.Show(this, "No signed-in administrator. Log in again.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            System.Collections.Generic.List<Data.StaffOption> staff = null;
            var loadError = DbCall.Run(() => staff = _visits.GetStaffForManualEntry(), "Could not load the staff list: ");
            if (loadError != null)
            {
                MessageBox.Show(this, loadError, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (staff.Count == 0)
            {
                MessageBox.Show(this, "There is no active staff member to add an entry for.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int staffId;
            DateTime enteredUtc;
            DateTime? leftUtc;
            string note;
            if (!ManualEntryDialog.Ask(this, staff, out staffId, out enteredUtc, out leftUtc, out note)) { return; }

            var error = DbCall.Run(() => _visits.AddManualEntry(staffId, enteredUtc, leftUtc, note, _session.AccountId),
                "Could not add the entry: ");
            if (error != null)
            {
                MessageBox.Show(this, error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Logger.Info("Dashboard", "Manual entry added for staff " + staffId + " by admin " + _session.AccountId);
            ShowScanStatus("Manual entry added.", SuccessBack, SuccessFore);
            AddLogLine(DateTime.Now.ToString("HH:mm:ss") + "  (admin)  staff #" + staffId + " - MANUAL entry"
                       + (leftUtc.HasValue ? " with exit" : "")
                       + (string.IsNullOrEmpty(note) ? "" : " (" + note + ")"));
            RefreshInside();
            RefreshHistoryIfVisible();
        }

        // History is only reloaded while it is the visible tab.
        private void RefreshHistoryIfVisible()
        {
            if (_tabs != null && _tabs.SelectedIndex == 1) { _history.RefreshData(); }
        }

        private void btnChangePassword_Click(object sender, EventArgs e)
        {
            if (_session == null)
            {
                MessageBox.Show(this, "No signed-in administrator. Log in again.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var dialog = new ChangePasswordDialog(new AuthService(), _session.AccountId))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    ShowScanStatus("Your password was changed.", SuccessBack, SuccessFore);
                }
            }
        }
    }
}
