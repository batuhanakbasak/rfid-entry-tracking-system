using System;
using System.Drawing;
using System.Windows.Forms;
using RfidEntryTracking.Data;
using RfidEntryTracking.Services;

namespace RfidEntryTracking
{
    // "Review" tab: visits the system closed by itself after 24 h (AUTO_OUT). Their time is not
    // verified, so the admin can set the real exit time. The old value stays in the audit trail.
    public partial class ManagementForm
    {
        private const int DefaultShiftHours = 8;

        private readonly VisitRepository _visitRepository = new VisitRepository();

        private DataGridView dgvReview;
        private Button btnReviewCorrect;
        private Label lblReviewInfo;

        private void InitializeReviewTab()
        {
            dgvReview = CreateGrid();
            AddColumn(dgvReview, "Visit ID", "AttendanceId", 35);
            AddColumn(dgvReview, "Staff", "FullName", 110);
            AddColumn(dgvReview, "Office", "OfficeName", 80);
            AddColumn(dgvReview, "Entered", "EnteredLocal", 90);
            AddColumn(dgvReview, "Auto exit (AUTO_OUT)", "AutoExitLocal", 90);

            var group = CreateGroup("Visits to review");
            group.Controls.Add(new Label
            {
                Text = "These visits were closed by the system 24 hours after entry because the person did not tap out. "
                       + "Their time is NOT counted as verified work time.\n\n"
                       + "Select a visit and set the real exit time. The change is recorded as a MANUAL exit and the "
                       + "previous value is kept in the audit trail.",
                Location = new Point(15, 25), Size = new Size(325, 150)
            });
            btnReviewCorrect = CreateButton("Correct exit...", 15, 185, false);
            lblReviewInfo = new Label { Location = new Point(15, 225), Size = new Size(325, 60) };
            group.Controls.Add(btnReviewCorrect);
            group.Controls.Add(lblReviewInfo);
            var page = AddTab("Review", dgvReview, group);

            dgvReview.SelectionChanged += (s, e) => btnReviewCorrect.Enabled = GetSelectedReview() != null;
            btnReviewCorrect.Click += btnReviewCorrect_Click;
            tabManagement.SelectedIndexChanged += (s, e) =>
            {
                if (tabManagement.SelectedTab == page) { LoadReview(); }
            };
        }

        private ReviewVisit GetSelectedReview()
        {
            return dgvReview.SelectedRows.Count == 0 ? null : (ReviewVisit)dgvReview.SelectedRows[0].DataBoundItem;
        }

        private void LoadReview()
        {
            var error = RunDb(() => dgvReview.DataSource = _visitRepository.GetNeedingReview(), "Could not load visits.\n\n");
            if (error != null)
            {
                ShowError(error);
                return;
            }

            ClearGridSelection(dgvReview);
            lblReviewInfo.Text = dgvReview.Rows.Count == 0 ? "Nothing to review." : dgvReview.Rows.Count + " visit(s) to review.";
            btnReviewCorrect.Enabled = false;
        }

        private void btnReviewCorrect_Click(object sender, EventArgs e)
        {
            var visit = GetSelectedReview();
            if (visit == null) { return; }
            if (_session == null)
            {
                lblReviewInfo.Text = "No signed-in administrator. Log in again.";
                return;
            }

            // Suggest a normal shift length, never later than the automatic exit.
            var suggested = visit.EnteredAtUtc.AddHours(DefaultShiftHours);
            if (suggested > visit.LeftAtUtc) { suggested = visit.LeftAtUtc; }

            DateTime exitUtc;
            string note;
            if (!ManualExitDialog.Ask(this, "Correct exit", visit.FullName + " (" + visit.OfficeName + ")",
                    visit.EnteredAtUtc, suggested, out exitUtc, out note))
            {
                return;
            }

            var error = RunDb(() => _visitRepository.CloseManually(visit.AttendanceId, exitUtc, note, _session.AccountId),
                "Could not correct the visit: ");
            if (error != null)
            {
                lblReviewInfo.Text = error;
                return;
            }

            Logger.Info("ManagementForm", "AUTO_OUT visit " + visit.AttendanceId + " corrected by admin " + _session.AccountId);
            LoadReview();
            lblReviewInfo.Text = "Corrected: " + visit.FullName;
        }
    }
}
