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
                ShowError("Kullanıcı adı boş bırakılamaz.");
                txtUsername.Focus();
                return;
            }

            if (txtPassword.Text.Length == 0)
            {
                ShowError("Şifre boş bırakılamaz.");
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
                    return "Veritabanına bağlanılamadı. SQL Server'ın çalıştığını kontrol edin.";
                case LoginError.InvalidInput:
                    return "Kullanıcı adı ve şifre girin.";
                default:
                    return "Kullanıcı adı veya şifre hatalı.";
            }
        }
    }
}
