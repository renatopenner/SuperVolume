using System;
using System.Globalization;
using System.IO;
using System.Security.AccessControl;
using Microsoft.Win32;

namespace SuperVolume
{
    public class BoosterEngine
    {
        private const string EqualizerApoDir = @"C:\Program Files\EqualizerAPO";
        private const string EqualizerApoConfigDir = @"C:\Program Files\EqualizerAPO\config";
        private const string SuperVolumeConfigFile = @"C:\Program Files\EqualizerAPO\config\supervolume.txt";
        private const string MainConfigFile = @"C:\Program Files\EqualizerAPO\config\config.txt";

        public int BoostPercentage { get; private set; } = 100;
        public double GainDecibels { get; private set; } = 0.0;
        public bool IsAntiClippingEnabled { get; set; } = true;
        public bool IsLoudnessEqualizationEnabled { get; set; } = true;
        public bool IsEqualizerApoInstalled { get; private set; } = false;

        public event Action<int, double>? BoostChanged;

        public BoosterEngine()
        {
            CheckEqualizerApo();
        }

        public void CheckEqualizerApo()
        {
            IsEqualizerApoInstalled = Directory.Exists(EqualizerApoDir);
        }

        public void SetBoost(int percentage)
        {
            // Clamp between 0% and 300%
            percentage = Math.Clamp(percentage, 0, 300);
            BoostPercentage = percentage;

            if (percentage <= 100)
            {
                GainDecibels = 0.0;
            }
            else
            {
                // dB = 20 * log10(pct / 100.0)
                GainDecibels = Math.Round(20.0 * Math.Log10(percentage / 100.0), 1);
            }

            ApplyBoost();
            BoostChanged?.Invoke(BoostPercentage, GainDecibels);
        }

        private void ApplyBoost()
        {
            // 1. Equalizer APO sync if present
            if (IsEqualizerApoInstalled)
            {
                try
                {
                    if (!Directory.Exists(EqualizerApoConfigDir))
                    {
                        Directory.CreateDirectory(EqualizerApoConfigDir);
                    }

                    // Format: Preamp: +9.5 dB (Must use InvariantCulture so dot is used, not comma)
                    string dbStr = GainDecibels.ToString("0.0", CultureInfo.InvariantCulture);
                    string content = $"# SuperVolume Engine - Amplificador de Audio Windows\n" +
                                     $"# Renato Penner Soares - Engenheiro da Computacao\n" +
                                     (GainDecibels > 0 ? $"Preamp: +{dbStr} dB\n" : "Preamp: 0.0 dB\n");

                    File.WriteAllText(SuperVolumeConfigFile, content);

                    // Ensure supervolume.txt is included in config.txt
                    if (File.Exists(MainConfigFile))
                    {
                        string mainConfig = File.ReadAllText(MainConfigFile);
                        if (!mainConfig.Contains("supervolume.txt", StringComparison.OrdinalIgnoreCase))
                        {
                            File.WriteAllText(MainConfigFile, "Include: supervolume.txt\n");
                        }
                    }
                    else
                    {
                        File.WriteAllText(MainConfigFile, "Include: supervolume.txt\n");
                    }
                }
                catch
                {
                    // If write fails due to permissions, fallback gracefully
                }
            }

            // 2. Windows Native DSP Enhancements (Loudness Equalization)
            // Loudness Equalization provides a native dynamic makeup gain of ~10 dB to quiet sounds
            if (IsLoudnessEqualizationEnabled)
            {
                ApplyNativeLoudnessEnhancement();
            }
        }

        public void ApplyNativeLoudnessEnhancement()
        {
            try
            {
                // Inspect render endpoints in registry
                using var renderKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render", true);
                if (renderKey == null) return;

                foreach (string subKeyName in renderKey.GetSubKeyNames())
                {
                    using var deviceKey = renderKey.OpenSubKey(subKeyName, true);
                    if (deviceKey == null) continue;

                    using var fxKey = deviceKey.OpenSubKey("FxProperties", true);
                    if (fxKey != null)
                    {
                        // {E0A941C0-F7DD-44F1-AE30-B5C1C9F6B07B},4 is Loudness Equalization
                        fxKey.SetValue("{E0A941C0-F7DD-44F1-AE30-B5C1C9F6B07B},4", 1, RegistryValueKind.DWord);
                    }
                }
            }
            catch
            {
                // Registry elevation might not be active, fail silently
            }
        }

        /// <summary>
        /// Calculates peak with soft-clipping limiter (tanh curve)
        /// </summary>
        public float ProcessPeakMeter(float rawPeak)
        {
            if (BoostPercentage <= 100) return rawPeak;

            float linearMultiplier = BoostPercentage / 100.0f;
            float amplified = rawPeak * linearMultiplier;

            if (!IsAntiClippingEnabled)
            {
                return Math.Clamp(amplified, 0.0f, 1.0f);
            }

            // Soft-knee limiter (tanh compression curve prevents harsh square-wave clipping)
            if (amplified > 0.85f)
            {
                float excess = amplified - 0.85f;
                amplified = 0.85f + (float)Math.Tanh(excess) * 0.14f;
            }

            return Math.Clamp(amplified, 0.0f, 1.0f);
        }
    }
}
