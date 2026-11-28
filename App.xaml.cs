using System;
using System.IO;
using System.Windows;

namespace SuperVolume
{
    public partial class App : System.Windows.Application
    {
        private static readonly string LogFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SuperVolume", "lifecycle.log");

        public static void Log(string msg)
        {
            try
            {
                string dir = Path.GetDirectoryName(LogFile)!;
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.AppendAllText(LogFile, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {msg}\n");
            }
            catch { }
        }

        protected override void OnStartup(System.Windows.StartupEventArgs e)
        {
            base.OnStartup(e);
            Log("App.OnStartup called");

            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            bool startMinimized = false;
            foreach (var arg in e.Args)
            {
                Log($"Arg: {arg}");
                if (arg.Equals("--minimized", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("-minimized", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("/minimized", StringComparison.OrdinalIgnoreCase))
                {
                    startMinimized = true;
                }
            }

            Log($"startMinimized = {startMinimized}");

            var mainWindow = new MainWindow(startMinimized);
            MainWindow = mainWindow;

            if (!startMinimized)
            {
                Log("Showing MainWindow");
                mainWindow.Show();
            }
            else
            {
                Log("Starting minimized to tray: window remains hidden");
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Log($"App.OnExit called with ApplicationCode = {e.ApplicationExitCode}");
            base.OnExit(e);
        }
    }
}
