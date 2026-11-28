using System;
using System.Windows;

namespace SuperVolume
{
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(System.Windows.StartupEventArgs e)
        {
            base.OnStartup(e);

            bool startMinimized = false;
            foreach (var arg in e.Args)
            {
                if (arg.Equals("--minimized", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("-minimized", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("/minimized", StringComparison.OrdinalIgnoreCase))
                {
                    startMinimized = true;
                    break;
                }
            }

            var mainWindow = new MainWindow(startMinimized);
            if (!startMinimized)
            {
                mainWindow.Show();
            }
        }
    }
}
