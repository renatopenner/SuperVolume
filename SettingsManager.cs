using System;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace SuperVolume
{
    public class AppSettings
    {
        public int BoostPercentage { get; set; } = 150;
        public bool AntiClippingEnabled { get; set; } = true;
        public bool LoudnessEnabled { get; set; } = true;
        public bool StartWithWindows { get; set; } = true;
        public bool MinimizeToTray { get; set; } = true;
    }

    public static class SettingsManager
    {
        private static readonly string SettingsFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SuperVolume");
        private static readonly string SettingsFile = Path.Combine(SettingsFolder, "settings.json");
        private const string RunRegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "SuperVolume";

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsFile))
                {
                    string json = File.ReadAllText(SettingsFile);
                    var settings = JsonSerializer.Deserialize<AppSettings>(json);
                    if (settings != null) return settings;
                }
            }
            catch { }

            return new AppSettings();
        }

        public static void Save(AppSettings settings)
        {
            try
            {
                if (!Directory.Exists(SettingsFolder))
                {
                    Directory.CreateDirectory(SettingsFolder);
                }

                string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsFile, json);

                SetStartWithWindows(settings.StartWithWindows);
            }
            catch { }
        }

        public static bool IsStartWithWindowsEnabled()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunRegistryKey, false);
                return key?.GetValue(AppName) != null;
            }
            catch
            {
                return false;
            }
        }

        public static void SetStartWithWindows(bool enable)
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunRegistryKey, true);
                if (key == null) return;

                if (enable)
                {
                    // Prefer installed program files path if it exists, otherwise current process path
                    string programFilesExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "SuperVolume", "SuperVolume.exe");
                    string exePath = File.Exists(programFilesExe) ? programFilesExe : (Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "SuperVolume.exe"));

                    key.SetValue(AppName, $"\"{exePath}\" --minimized");
                }
                else
                {
                    key.DeleteValue(AppName, false);
                }
            }
            catch { }
        }
    }
}
