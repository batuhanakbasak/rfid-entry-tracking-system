using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using RfidEntryTracking.Auth;
using RfidEntryTracking.Data;
using RfidEntryTracking.Services;

namespace RfidEntryTracking
{
    internal static class Program
    {
        /// <summary>
        /// Application entry point.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // A bug or a lost database must never close the program with a crash dialog:
            // log it, tell the user, keep running.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => ReportUnexpected(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Logger.Error("Program", "Unhandled exception", e.ExceptionObject as Exception);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var serial = RfidEntryTracking.Services.SerialDeviceService.Instance;

            // Checks in the background that the database has every migration; the result is shown once, after sign-in.
            var schemaCheck = Task.Run(() => SchemaCheck.Run());
            var schemaChecked = false;

            // Login -> Dashboard. "Exit" on the Dashboard returns here and shows Login again;
            // closing the window (X) or cancelling Login ends the program.
            while (true)
            {
                AuthSession session;
                using (var login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK)
                    {
                        break;
                    }
                    session = login.Session;
                }
                Logger.Info("Program", "Admin '" + session.Username + "' signed in");

                if (!schemaChecked)
                {
                    schemaChecked = true;
                    if (schemaCheck.Wait(8000) && schemaCheck.Result != null)
                    {
                        MessageBox.Show(schemaCheck.Result, "RFID Entry Tracking - database",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }

                RfidEntryTracking.Services.AppCoordinator.Instance.Start();
                var dashboard = new DashboardForm(session);
                Application.Run(dashboard);
                if (!dashboard.LoggedOut)
                {
                    break;
                }
                serial.Disconnect(); // the next person logs in with a clean connection
            }

            serial.Dispose();
        }

        private static void ReportUnexpected(Exception ex)
        {
            Logger.Error("Program", "Unexpected error on the UI thread", ex);
            var detail = ex == null ? string.Empty : ex.Message;
            MessageBox.Show("Something went wrong, but the application is still running." + Environment.NewLine + Environment.NewLine +
                detail + Environment.NewLine + Environment.NewLine + "Details were written to the log file.",
                "RFID Entry Tracking", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
