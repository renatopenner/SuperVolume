using System;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace SuperVolume
{
    public partial class MainWindow : Window
    {
        private readonly AudioDeviceManager _audioManager = new();
        private readonly BoosterEngine _booster = new();
        private readonly HotkeyManager _hotkeys = new();
        private AppSettings _settings = new();

        private Forms.NotifyIcon? _notifyIcon;
        private DispatcherTimer? _vuTimer;
        private Border[] _vuSegments = Array.Empty<Border>();

        private static readonly SolidColorBrush BrushGreen = new(System.Windows.Media.Color.FromRgb(0x00, 0xE6, 0x76));
        private static readonly SolidColorBrush BrushYellow = new(System.Windows.Media.Color.FromRgb(0xFF, 0xD6, 0x00));
        private static readonly SolidColorBrush BrushRed = new(System.Windows.Media.Color.FromRgb(0xFF, 0x17, 0x44));
        private static readonly SolidColorBrush BrushOff = new(System.Windows.Media.Color.FromRgb(0x1C, 0x24, 0x34));

        private readonly bool _startMinimized;
        private bool _isInitializing = true;

        public MainWindow(bool startMinimized = false)
        {
            _startMinimized = startMinimized;
            InitializeComponent();
            Closing += MainWindow_Closing;

            InitializeApp();
        }

        private void InitializeApp()
        {
            try
            {
                App.Log("InitializeApp: Step 1 - CoreAudio Initialize");
                _audioManager.Initialize();
                TxtDeviceName.Text = _audioManager.DeviceName;
                App.Log($"InitializeApp: Step 2 - Device: {_audioManager.DeviceName}");

                // Load Settings
                App.Log("Loaded: Step 3 - SettingsManager.Load");
                _settings = SettingsManager.Load();

                App.Log("Loaded: Step 4 - Set Checkboxes");
                ChkAntiClipping.IsChecked = _settings.AntiClippingEnabled;
                ChkLoudness.IsChecked = _settings.LoudnessEnabled;

                bool isRegistered = SettingsManager.IsStartWithWindowsEnabled();
                ChkStartup.IsChecked = isRegistered || _settings.StartWithWindows;
                if (ChkStartup.IsChecked == true && !isRegistered)
                {
                    SettingsManager.SetStartWithWindows(true);
                }

                App.Log("Loaded: Step 5 - Booster Engine settings");
                _booster.IsAntiClippingEnabled = _settings.AntiClippingEnabled;
                _booster.IsLoudnessEqualizationEnabled = _settings.LoudnessEnabled;

                App.Log("Loaded: Step 6 - VU Segments array");
                _vuSegments = new[] { Seg0, Seg1, Seg2, Seg3, Seg4, Seg5, Seg6, Seg7, Seg8, Seg9, Seg10, Seg11 };

                App.Log("Loaded: Step 7 - Slider Value");
                SliderBoost.Value = _settings.BoostPercentage;
                UpdateUi(_settings.BoostPercentage, _booster.GainDecibels);

                App.Log("Loaded: Step 8 - SetupNotifyIcon");
                SetupNotifyIcon();

                App.Log("Loaded: Step 9 - Hotkeys");
                var helper = new WindowInteropHelper(this);
                IntPtr hWnd = helper.EnsureHandle();
                _hotkeys.Initialize(hWnd);
                _hotkeys.VolumeUpRequested += () => Dispatcher.Invoke(() => SliderBoost.Value = Math.Min(SliderBoost.Maximum, SliderBoost.Value + 10));
                _hotkeys.VolumeDownRequested += () => Dispatcher.Invoke(() => SliderBoost.Value = Math.Max(SliderBoost.Minimum, SliderBoost.Value - 10));
                _hotkeys.VolumeResetRequested += () => Dispatcher.Invoke(() => SliderBoost.Value = 100);

                App.Log("Loaded: Step 10 - VuTimer");
                _vuTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                _vuTimer.Tick += VuTimer_Tick;
                _vuTimer.Start();

                _isInitializing = false;
                App.Log("InitializeApp: All components initialized successfully!");
            }
            catch (Exception ex)
            {
                App.Log($"EXCEPTION in InitializeApp: {ex}");
            }
        }

        private void SetupNotifyIcon()
        {
            try
            {
                _notifyIcon = new Forms.NotifyIcon
                {
                    Text = "SuperVolume - 100%",
                    Visible = true
                };

                // Load custom icon
                string iconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "SuperVolume.ico");
                if (File.Exists(iconPath))
                {
                    _notifyIcon.Icon = new Icon(iconPath);
                }
                else
                {
                    _notifyIcon.Icon = SystemIcons.Application;
                }

                _notifyIcon.DoubleClick += (s, e) => RestoreWindow();

                var contextMenu = new Forms.ContextMenuStrip();
                contextMenu.Items.Add("Abrir SuperVolume", null, (s, e) => RestoreWindow());
                contextMenu.Items.Add(new Forms.ToolStripSeparator());
                contextMenu.Items.Add("100% (Padrão)", null, (s, e) => SetBoostValue(100));
                contextMenu.Items.Add("150% (Voz)", null, (s, e) => SetBoostValue(150));
                contextMenu.Items.Add("200% (Cinema)", null, (s, e) => SetBoostValue(200));
                contextMenu.Items.Add("300% (Super Boost)", null, (s, e) => SetBoostValue(300));
                contextMenu.Items.Add(new Forms.ToolStripSeparator());
                contextMenu.Items.Add("Sair", null, (s, e) =>
                {
                    if (_notifyIcon != null)
                    {
                        _notifyIcon.Visible = false;
                        _notifyIcon.Dispose();
                    }
                    System.Windows.Application.Current.Shutdown();
                });

                _notifyIcon.ContextMenuStrip = contextMenu;
            }
            catch (Exception ex)
            {
                App.Log($"Error setting up notify icon: {ex.Message}");
            }
        }

        public void RestoreWindow()
        {
            Dispatcher.Invoke(() =>
            {
                Show();
                WindowState = WindowState.Normal;
                Activate();
            });
        }

        private void VuTimer_Tick(object? sender, EventArgs e)
        {
            float rawPeak = _audioManager.GetPeakLevel();
            float processed = _booster.ProcessPeakMeter(rawPeak);

            int percent = (int)(processed * 100);
            TxtPeakPct.Text = $"{percent}%";

            int litCount = (int)Math.Round(processed * 12.0f);
            litCount = Math.Clamp(litCount, 0, 12);

            for (int i = 0; i < 12; i++)
            {
                if (i < litCount)
                {
                    if (i < 8)
                        _vuSegments[i].Background = BrushGreen;
                    else if (i < 10)
                        _vuSegments[i].Background = BrushYellow;
                    else
                        _vuSegments[i].Background = BrushRed;
                }
                else
                {
                    _vuSegments[i].Background = BrushOff;
                }
            }
        }

        private void SliderBoost_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (TxtPercent == null) return;

            int pct = (int)Math.Round(SliderBoost.Value);

            // Bind directly to Windows Master Volume
            if (pct <= 100)
            {
                _audioManager.SetMasterVolume(pct / 100.0f);
            }
            else
            {
                _audioManager.SetMasterVolume(1.0f);
            }

            _booster.SetBoost(pct);

            UpdateUi(pct, _booster.GainDecibels);

            if (!_isInitializing)
            {
                _settings.BoostPercentage = pct;
                SettingsManager.Save(_settings);
            }
        }

        private void SetBoostValue(int pct)
        {
            Dispatcher.Invoke(() => SliderBoost.Value = pct);
        }

        private void UpdateUi(int pct, double gainDb)
        {
            TxtPercent.Text = pct.ToString();

            if (pct <= 100)
            {
                TxtGainDb.Text = "Padrão do Windows: 0.0 dB";
                TxtBoostStatus.Text = "Sem Amplificação";
                TxtBoostStatus.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x8B, 0x94, 0x9E));
            }
            else if (pct <= 200)
            {
                TxtGainDb.Text = $"Ganho: +{gainDb:F1} dB";
                TxtBoostStatus.Text = "Volume Amplificado";
                TxtBoostStatus.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x00, 0xE6, 0x76));
            }
            else
            {
                TxtGainDb.Text = $"Ganho: +{gainDb:F1} dB";
                TxtBoostStatus.Text = "⚡ SUPER BOOST ATIVO";
                TxtBoostStatus.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xFF, 0x00, 0x7F));
            }

            if (_notifyIcon != null)
            {
                _notifyIcon.Text = $"SuperVolume - {pct}% (+{gainDb:F1} dB)";
            }
        }

        private void Preset_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Button btn && btn.Tag is string tagStr && int.TryParse(tagStr, out int target))
            {
                SliderBoost.Value = target;
            }
        }

        private void Option_Changed(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            if (ChkAntiClipping == null || ChkLoudness == null || ChkStartup == null) return;

            _settings.AntiClippingEnabled = ChkAntiClipping.IsChecked == true;
            _settings.LoudnessEnabled = ChkLoudness.IsChecked == true;
            _settings.StartWithWindows = ChkStartup.IsChecked == true;

            _booster.IsAntiClippingEnabled = _settings.AntiClippingEnabled;
            _booster.IsLoudnessEqualizationEnabled = _settings.LoudnessEnabled;

            SettingsManager.Save(_settings);
        }

        private void ChkTurbo_Checked(object sender, RoutedEventArgs e)
        {
            SliderBoost.Maximum = 500;
        }

        private void ChkTurbo_Unchecked(object sender, RoutedEventArgs e)
        {
            SliderBoost.Maximum = 300;
            if (SliderBoost.Value > 300)
            {
                SliderBoost.Value = 300;
            }
        }

        private void Header_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            if (_settings.MinimizeToTray)
            {
                Hide();
                if (_notifyIcon != null)
                {
                    _notifyIcon.ShowBalloonTip(2000, "SuperVolume em Segundo Plano",
                        $"O SuperVolume continua ativo a {SliderBoost.Value}% de volume.", Forms.ToolTipIcon.Info);
                }
            }
            else
            {
                _notifyIcon?.Dispose();
                System.Windows.Application.Current.Shutdown();
            }
        }

        private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            App.Log($"MainWindow_Closing called. MinimizeToTray={_settings.MinimizeToTray}");
            if (_settings.MinimizeToTray)
            {
                e.Cancel = true;
                Hide();
                App.Log("MainWindow_Closing cancelled (hidden to tray)");
                return;
            }

            _vuTimer?.Stop();
            _hotkeys.Dispose();
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
            }
        }
    }
}
