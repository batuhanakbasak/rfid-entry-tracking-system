using System;
using System.Drawing;
using System.Windows.Forms;
using RfidEntryTracking.Auth;

namespace RfidEntryTracking
{
    // Lets the signed-in administrator change their own password. Built in code, no designer.
    public class ChangePasswordDialog : Form
    {
        private readonly AuthService _auth;
        private readonly int _adminId;
        private readonly TextBox _current = NewBox(), _new = NewBox(), _confirm = NewBox();
        private readonly Label _message = new Label();
        private readonly Button _save = new Button();
        private readonly Button _cancel = new Button();

        public ChangePasswordDialog(AuthService auth, int adminId)
        {
            _auth = auth;
            _adminId = adminId;
            Text = "Change Password";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(400, 235);

            AddRow("Current password", _current, 20);
            AddRow("New password", _new, 56);
            AddRow("Confirm new password", _confirm, 92);
            Controls.Add(new Label
            {
                Text = "At least " + AuthService.MinPasswordLength + " characters.",
                Location = new Point(150, 120), AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139)
            });

            _message.Location = new Point(15, 144);
            _message.Size = new Size(370, 36);
            Controls.Add(_message);

            _save.Text = "Change";
            _save.Location = new Point(185, 190);
            _save.Size = new Size(95, 30);
            _save.Click += Save_Click;
            _cancel.Text = "Cancel";
            _cancel.Location = new Point(290, 190);
            _cancel.Size = new Size(95, 30);
            _cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(_save);
            Controls.Add(_cancel);
            AcceptButton = _save;
            CancelButton = _cancel;
            Theme.Apply(this);
        }

        private static TextBox NewBox()
        {
            return new TextBox { UseSystemPasswordChar = true, MaxLength = AuthService.MaxPasswordLength };
        }

        private void AddRow(string label, TextBox box, int y)
        {
            Controls.Add(new Label { Text = label, Location = new Point(15, y + 4), AutoSize = true });
            box.Location = new Point(150, y);
            box.Width = 235;
            Controls.Add(box);
        }

        private async void Save_Click(object sender, EventArgs e)
        {
            _save.Enabled = false;
            _message.Text = "";
            ChangePasswordResult result;
            try
            {
                result = await _auth.ChangePasswordAsync(_adminId, _current.Text, _new.Text, _confirm.Text);
            }
            catch (Exception)
            {
                result = ChangePasswordResult.DatabaseUnavailable;
            }
            if (IsDisposed) { return; }

            if (result == ChangePasswordResult.Success)
            {
                MessageBox.Show(this, ChangePasswordMessages.For(result), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                return;
            }

            _message.ForeColor = Color.FromArgb(153, 27, 27);
            _message.Text = ChangePasswordMessages.For(result);
            _save.Enabled = true;
            if (result == ChangePasswordResult.WrongCurrent) { _current.SelectAll(); _current.Focus(); }
            else if (result == ChangePasswordResult.Mismatch || result == ChangePasswordResult.TooShort) { _new.SelectAll(); _new.Focus(); }
        }

        // The fields are wiped when the dialog goes away.
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _current.Clear(); _new.Clear(); _confirm.Clear();
            base.OnFormClosed(e);
        }
    }
}
