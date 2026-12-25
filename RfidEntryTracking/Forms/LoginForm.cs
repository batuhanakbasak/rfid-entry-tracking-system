using System;
using System.Runtime.InteropServices;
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
#if DEBUG
            // Dev convenience only (public fake account from database/seeds). Not compiled in Release.
            txtUsername.Text = "test_admin";
            txtPassword.Text = "TestAdmin123!";
#endif
        }

        public AuthSession Session { get; private set; }

        /// <summary>Gives the window focus and puts the cursor in the username box, even when launched from another app.</summary>
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            txtUsername.Focus();
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;

        /// <summary>The window has no title bar, so the card itself can be dragged to move it.</summary>
        private void DragWindow_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
        }

        /// <summary>The password is masked until the box is ticked; the label next to it is not clickable.</summary>
        private void chkShowPassword_CheckedChanged(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = !chkShowPassword.Checked;
            txtPassword.Focus();
            txtPassword.SelectionStart = txtPassword.TextLength;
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

        private void pnlCard_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}
