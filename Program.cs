using System;
using System.Windows.Forms;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace DropResize
{
    internal static class Program
    {
        /// <summary>
        /// Главная точка входа для приложения.
        /// </summary>
        [STAThread]
        private static void Main()
        {
            var application = Assembly.GetExecutingAssembly();
            Task.Run(() => UpdateWorkspace.CleanupAfterStartupAsync(application.GetName().Version, application.Location));
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // Hold the handle for every installed instance. Portable copies do not block Setup.
            using (var running = Installation.IsInstalled(application.Location)
                ? new Mutex(false, "Weegley.DropResize.Installed") : null)
            {
                // .NET stores user.config per executable path and version, including portable copies.
                var settings = Properties.Settings.Default;
                if (settings.UpgradeRequired)
                {
                    settings.Upgrade();
                    settings.UpgradeRequired = false;
                    settings.Save();
                }
                Application.Run(new Form1());
            }
        }
    }
}
