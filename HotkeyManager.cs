using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace SuperVolume
{
    public class HotkeyManager : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint MOD_NOREPEAT = 0x4000;

        private const uint VK_UP = 0x26;
        private const uint VK_DOWN = 0x28;
        private const uint VK_0 = 0x30;

        private const int HOTKEY_UP = 9001;
        private const int HOTKEY_DOWN = 9002;
        private const int HOTKEY_RESET = 9003;

        private const int WM_HOTKEY = 0x0312;

        private IntPtr _hWnd;
        private HwndSource? _source;

        public event Action? VolumeUpRequested;
        public event Action? VolumeDownRequested;
        public event Action? VolumeResetRequested;

        public void Initialize(IntPtr hWnd)
        {
            _hWnd = hWnd;
            _source = HwndSource.FromHwnd(_hWnd);
            _source?.AddHook(HwndHook);

            // Register Hotkeys: Ctrl + Shift + Up / Down / 0
            RegisterHotKey(_hWnd, HOTKEY_UP, MOD_CONTROL | MOD_SHIFT | MOD_NOREPEAT, VK_UP);
            RegisterHotKey(_hWnd, HOTKEY_DOWN, MOD_CONTROL | MOD_SHIFT | MOD_NOREPEAT, VK_DOWN);
            RegisterHotKey(_hWnd, HOTKEY_RESET, MOD_CONTROL | MOD_SHIFT | MOD_NOREPEAT, VK_0);
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == HOTKEY_UP)
                {
                    VolumeUpRequested?.Invoke();
                    handled = true;
                }
                else if (id == HOTKEY_DOWN)
                {
                    VolumeDownRequested?.Invoke();
                    handled = true;
                }
                else if (id == HOTKEY_RESET)
                {
                    VolumeResetRequested?.Invoke();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            if (_hWnd != IntPtr.Zero)
            {
                UnregisterHotKey(_hWnd, HOTKEY_UP);
                UnregisterHotKey(_hWnd, HOTKEY_DOWN);
                UnregisterHotKey(_hWnd, HOTKEY_RESET);
                _source?.RemoveHook(HwndHook);
            }
        }
    }
}
