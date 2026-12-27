using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using RfidEntryTracking.Data;

namespace RfidEntryTracking
{
    // Asks the admin who entered when (for someone who forgot to tap in). Built in code, no designer.
    public class ManualEntryDialog : Form
    {
        private readonly ComboBox _staff;
        private readonly DateTimePicker _entered;
        private readonly CheckBox _hasExit;
        private readonly DateTimePicker _exit;
        private readonly TextBox _note;

        private ManualEntryDialog(List<StaffOption> staff)
        {
            Text = "Add Entry";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(470, 300);

            Controls.Add(new Label { Text = "Person", Location = new Point(15, 19), AutoSize = true });
            _staff = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(130, 15), Width = 325,
                DisplayMember = "DisplayName", DataSource = staff
            };
            Controls.Add(_staff);

            Controls.Add(new Label { Text = "Entry time", Location = new Point(15, 59), AutoSize = true });
            _entered = NewPicker(60, DateTime.Now);
            Controls.Add(_entered);

            _hasExit = new CheckBox { Text = "Also record the exit", Location = new Point(130, 92), AutoSize = true };
            Controls.Add(_hasExit);
            Controls.Add(new Label { Text = "Exit time", Location = new Point(15, 126), AutoSize = true });
            _exit = NewPicker(122, DateTime.Now);
            _exit.Enabled = false;
            Controls.Add(_exit);
            _hasExit.CheckedChanged += (s, e) =>
            {
                _exit.Enabled = _hasExit.Checked;
                if (_hasExit.Checked && _exit.Value <= _entered.Value)
                {
                    _exit.Value = Clamp(_entered.Value.AddHours(1) > DateTime.Now ? DateTime.Now : _entered.Value.AddHours(1));
                }
            };

            Controls.Add(new Label { Text = "Reason (optional)", Location = new Point(15, 163), AutoSize = true });
            _note = new TextBox
            {
                Location = new Point(130, 160), Size = new Size(325, 60), Multiline = true,
                MaxLength = VisitRepository.MaxNoteLength
            };
            Controls.Add(_note);

            var ok = new Button { Text = "Add Entry", Location = new Point(245, 250), Size = new Size(100, 30) };
            var cancel = new Button { Text = "Cancel", Location = new Point(355, 250), Size = new Size(100, 30), DialogResult = DialogResult.Cancel };
            ok.Click += (s, e) => { if (Check()) { DialogResult = DialogResult.OK; } };
            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
            Theme.Apply(this);
        }

        private static DateTimePicker NewPicker(int y, DateTime value)
        {
            return new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd  HH:mm",
                Location = new Point(130, y - 4), Width = 180, Value = Clamp(value)
            };
        }

        private static DateTime Clamp(DateTime local)
        {
            return local < DateTimePicker.MinimumDateTime ? DateTimePicker.MinimumDateTime : local;
        }

        private bool Check()
        {
            if (_staff.SelectedItem == null) { return Warn("Select a person."); }
            var entered = _entered.Value.ToUniversalTime();
            if (entered > DateTime.UtcNow.AddMinutes(1)) { return Warn("The entry time cannot be in the future."); }
            if (_hasExit.Checked)
            {
                var left = _exit.Value.ToUniversalTime();
                if (left <= entered) { return Warn("The exit time must be after the entry time."); }
                if (left > DateTime.UtcNow.AddMinutes(1)) { return Warn("The exit time cannot be in the future."); }
            }
            return true;
        }

        private bool Warn(string text)
        {
            MessageBox.Show(this, text, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        // Shows the dialog and the final confirmation. True = the admin confirmed.
        public static bool Ask(IWin32Window owner, List<StaffOption> staff, out int staffId,
            out DateTime enteredUtc, out DateTime? leftUtc, out string note)
        {
            staffId = 0; enteredUtc = DateTime.MinValue; leftUtc = null; note = null;
            using (var dialog = new ManualEntryDialog(staff))
            {
                if (dialog.ShowDialog(owner) != DialogResult.OK) { return false; }

                var person = (StaffOption)dialog._staff.SelectedItem;
                staffId = person.StaffId;
                enteredUtc = dialog._entered.Value.ToUniversalTime();
                leftUtc = dialog._hasExit.Checked ? dialog._exit.Value.ToUniversalTime() : (DateTime?)null;
                note = dialog._note.Text.Trim();

                var question = "Add this entry?\n\n" + person.DisplayName +
                    "\nEntry: " + enteredUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm") +
                    (leftUtc.HasValue ? "\nExit:  " + leftUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "\nThe person will be shown as inside.") +
                    "\n\nIt will be recorded as a MANUAL entry and the change is kept in the audit trail.";
                return MessageBox.Show(owner, question, "Confirm manual entry", MessageBoxButtons.YesNo,
                           MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
            }
        }
    }
}
