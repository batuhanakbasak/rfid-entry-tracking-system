using System;
using System.Drawing;
using System.Windows.Forms;
using RfidEntryTracking.Data;

namespace RfidEntryTracking
{
    // Asks the admin for the exit time and an optional explanation. Built in code, no designer.
    // Used for "Close Visit" on the Dashboard and "Correct exit" on the Review tab.
    public class ManualExitDialog : Form
    {
        private readonly DateTime _enteredUtc;
        private readonly DateTimePicker _exitPicker;
        private readonly TextBox _note;

        private ManualExitDialog(string title, string personText, DateTime enteredUtc, DateTime defaultExitUtc)
        {
            _enteredUtc = enteredUtc;
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(440, 235);

            Controls.Add(new Label { Text = personText, Location = new Point(15, 15), Size = new Size(410, 20), AutoEllipsis = true });
            Controls.Add(new Label
            {
                Text = "Entered: " + enteredUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                Location = new Point(15, 40), AutoSize = true
            });

            Controls.Add(new Label { Text = "Exit time", Location = new Point(15, 75), AutoSize = true });
            _exitPicker = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd  HH:mm",
                Location = new Point(110, 71), Width = 180,
                Value = ClampToPicker(defaultExitUtc.ToLocalTime())
            };
            Controls.Add(_exitPicker);

            Controls.Add(new Label { Text = "Reason (optional)", Location = new Point(15, 110), AutoSize = true });
            _note = new TextBox
            {
                Location = new Point(110, 107), Size = new Size(315, 60), Multiline = true,
                MaxLength = VisitRepository.MaxNoteLength
            };
            Controls.Add(_note);

            var ok = new Button { Text = "Close Visit", Location = new Point(215, 185), Size = new Size(100, 30), DialogResult = DialogResult.None };
            var cancel = new Button { Text = "Cancel", Location = new Point(325, 185), Size = new Size(100, 30), DialogResult = DialogResult.Cancel };
            ok.Click += (s, e) => { if (CheckExitTime()) { DialogResult = DialogResult.OK; } };
            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
            Theme.Apply(this);
        }

        private static DateTime ClampToPicker(DateTime local)
        {
            return local < DateTimePicker.MinimumDateTime ? DateTimePicker.MinimumDateTime : local;
        }

        private bool CheckExitTime()
        {
            var exitUtc = _exitPicker.Value.ToUniversalTime();
            if (exitUtc < _enteredUtc)
            {
                MessageBox.Show(this, "The exit time cannot be before the entry time.", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (exitUtc > DateTime.UtcNow.AddMinutes(1))
            {
                MessageBox.Show(this, "The exit time cannot be in the future.", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        // Shows the dialog and the final confirmation. True = the admin confirmed.
        public static bool Ask(IWin32Window owner, string title, string personText, DateTime enteredUtc,
            DateTime defaultExitUtc, out DateTime exitUtc, out string note)
        {
            exitUtc = DateTime.MinValue;
            note = null;
            using (var dialog = new ManualExitDialog(title, personText, enteredUtc, defaultExitUtc))
            {
                if (dialog.ShowDialog(owner) != DialogResult.OK) { return false; }

                exitUtc = dialog._exitPicker.Value.ToUniversalTime();
                note = dialog._note.Text.Trim();
                var question = "Close this visit?\n\n" + personText +
                    "\nEntered: " + enteredUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm") +
                    "\nExit:    " + exitUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm") +
                    "\n\nIt will be recorded as a MANUAL exit and the change is kept in the audit trail.";
                return MessageBox.Show(owner, question, "Confirm manual exit", MessageBoxButtons.YesNo,
                           MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
            }
        }
    }
}
