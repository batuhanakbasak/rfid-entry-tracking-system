using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RfidEntryTracking
{
    internal static class Program
    {
        /// <summary>
        /// Uygulamanın ana girdi noktası.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using (var login = new LoginForm())
            {
                if (login.ShowDialog() != DialogResult.OK)
                {
                    return;
                }
            }

            RfidEntryTracking.Services.AppCoordinator.Instance.Start();
            Application.Run(new DashboardForm());
            RfidEntryTracking.Services.SerialDeviceService.Instance.Dispose();
        }
    }
}
