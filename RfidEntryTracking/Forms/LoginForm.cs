using System;
using System.Windows.Forms;
using RfidEntryTracking.Auth;

namespace RfidEntryTracking
{
    public partial class LoginForm : Form
    {
        private readonly AuthService _authService;

        public LoginForm()
            : this(new AuthService())
        {
        }

        public LoginForm(AuthService authService)
        {
            _authService = authService;
            InitializeComponent();
        }

        public AuthSession Session { get; private set; }

        /// <summary>Keeps the login card centered on the full-screen window.</summary>
        private void LoginForm_Layout(object sender, LayoutEventArgs e)
        {
            pnlCard.Left = (ClientSize.Width - pnlCard.Width) / 2;
            pnlCard.Top = (ClientSize.Height - pnlCard.Height) / 2;
        }

        private void chkShowPassword_CheckedChanged(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = !chkShowPassword.Checked;
        }

        private async void btnLogin_Click(object sender, EventArgs e)
        {
            if (!btnLogin.Enabled)
            {
                return;
            }

            lblError.Text = string.Empty;

            var username = txtUsername.Text.Trim();
            txtUsername.Text = username;

            if (username.Length == 0)
            {
                ShowError("Username cannot be empty.");
                txtUsername.Focus();
                return;
            }

            if (txtPassword.Text.Length == 0)
            {
                ShowError("Password cannot be empty.");
                txtPassword.Focus();
                return;
            }

            SetBusy(true);
            LoginResult result;
            try
            {
                result = await _authService.LoginAsync(username, txtPassword.Text);
            }
            catch (Exception)
            {
                result = LoginResult.Failure(LoginError.DatabaseUnavailable);
            }
            SetBusy(false);

            if (result.Succeeded)
            {
                Session = result.Session;
                txtPassword.Clear();
                DialogResult = DialogResult.OK;
                Close();
                return;
            }

            txtPassword.Clear();
            ShowError(MessageFor(result.Error));
            txtPassword.Focus();
        }

        private void SetBusy(bool busy)
        {
            btnLogin.Enabled = !busy;
            txtUsername.Enabled = !busy;
            txtPassword.Enabled = !busy;
            UseWaitCursor = busy;
        }

        private void ShowError(string message)
        {
            lblError.Text = message;
        }

        private static string MessageFor(LoginError error)
        {
            switch (error)
            {
                case LoginError.DatabaseUnavailable:
                    return "Could not connect to the database. Check that SQL Server is running.";
                case LoginError.InvalidInput:
                    return "Enter your username and password.";
                default:
                    return "Incorrect username or password.";
            }
        }
    }
}
