using System;
using System.Runtime.InteropServices;

namespace SuperVolume
{
    public enum EDataFlow
    {
        eRender,
        eCapture,
        eAll,
        EDataFlow_enum_count
    }

    public enum ERole
    {
        eConsole,
        eMultimedia,
        eCommunications,
        ERole_enum_count
    }

    [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    internal class MMDeviceEnumeratorComObject { }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(EDataFlow dataFlow, int dwStateMask, out IntPtr ppDevices);
        [PreserveSig]
        int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice ppDevice);
        int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice ppDevice);
        int RegisterEndpointNotificationCallback(IntPtr pClient);
        int UnregisterEndpointNotificationCallback(IntPtr pClient);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice
    {
        [PreserveSig]
        int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        [PreserveSig]
        int OpenPropertyStore(int stgmAccess, out IPropertyStore ppProperties);
        [PreserveSig]
        int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
        [PreserveSig]
        int GetState(out int pdwState);
    }

    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyStore
    {
        [PreserveSig]
        int GetCount(out int cProps);
        [PreserveSig]
        int GetAt(int iProp, out PropertyKey pkey);
        [PreserveSig]
        int GetValue(ref PropertyKey key, out PropVariant pv);
        [PreserveSig]
        int SetValue(ref PropertyKey key, ref PropVariant pv);
        [PreserveSig]
        int Commit();
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PropertyKey
    {
        public Guid fmtid;
        public int pid;

        public PropertyKey(Guid guid, int id)
        {
            fmtid = guid;
            pid = id;
        }
    }

    [StructLayout(LayoutKind.Explicit)]
    internal struct PropVariant
    {
        [FieldOffset(0)] public short vt;
        [FieldOffset(2)] public short wReserved1;
        [FieldOffset(4)] public short wReserved2;
        [FieldOffset(6)] public short wReserved3;
        [FieldOffset(8)] public IntPtr pwszVal;
        [FieldOffset(8)] public int lVal;
        [FieldOffset(8)] public uint ulVal;

        public const short VT_LPWSTR = 31;
        public const short VT_UI4 = 19;
    }

    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr pNotify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr pNotify);
        [PreserveSig] int GetChannelCount(out int pnChannelCount);
        [PreserveSig] int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
        [PreserveSig] int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
        [PreserveSig] int GetMasterVolumeLevel(out float pfLevelDB);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float pfLevel);
        [PreserveSig] int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);
        [PreserveSig] int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
        [PreserveSig] int GetVolumeStepInfo(out uint pnStep, out uint pnStepCount);
        [PreserveSig] int VolumeStepUp(ref Guid pguidEventContext);
        [PreserveSig] int VolumeStepDown(ref Guid pguidEventContext);
        [PreserveSig] int QueryHardwareSupport(out uint pdwHardwareSupportMask);
        [PreserveSig] int GetVolumeRange(out float pflVolumeMindB, out float pflVolumeMaxdB, out float pflVolumeIncrementdB);
    }

    [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioMeterInformation
    {
        [PreserveSig] int GetPeakValue(out float pfPeak);
        [PreserveSig] int GetMeteringChannelCount(out int pnChannelCount);
        [PreserveSig] int GetChannelsPeakValues(int u32ChannelCount, [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] float[] afPeakValues);
        [PreserveSig] int QueryHardwareSupport(out uint pdwHardwareSupportMask);
    }

    public class AudioDeviceManager
    {
        private static readonly Guid IID_IAudioEndpointVolume = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
        private static readonly Guid IID_IAudioMeterInformation = new Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064");
        private static readonly PropertyKey PKEY_Device_FriendlyName = new PropertyKey(new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), 14);

        private IMMDeviceEnumerator? _enumerator;
        private IMMDevice? _defaultDevice;
        private IAudioEndpointVolume? _endpointVolume;
        private IAudioMeterInformation? _meterInfo;

        public string DeviceName { get; private set; } = "Alto-falantes / Fones";
        public string DeviceId { get; private set; } = string.Empty;

        public bool Initialize()
        {
            try
            {
                var type = Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"));
                if (type == null) return false;

                _enumerator = (IMMDeviceEnumerator?)Activator.CreateInstance(type);
                if (_enumerator == null) return false;

                RefreshDevice();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public void RefreshDevice()
        {
            if (_enumerator == null) return;

            try
            {
                int hr = _enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out IMMDevice? device);
                if (hr != 0 || device == null) return;

                _defaultDevice = device;

                // Friendly Name
                if (_defaultDevice.OpenPropertyStore(0, out IPropertyStore store) == 0)
                {
                    var key = PKEY_Device_FriendlyName;
                    if (store.GetValue(ref key, out PropVariant pv) == 0 && pv.pwszVal != IntPtr.Zero)
                    {
                        DeviceName = Marshal.PtrToStringUni(pv.pwszVal) ?? "Dispositivo de Áudio Padrão";
                    }
                }

                _defaultDevice.GetId(out string id);
                DeviceId = id ?? string.Empty;

                // Endpoint volume
                var iidVolume = IID_IAudioEndpointVolume;
                if (_defaultDevice.Activate(ref iidVolume, 1, IntPtr.Zero, out object volumeObj) == 0)
                {
                    _endpointVolume = (IAudioEndpointVolume)volumeObj;
                }

                // Meter info
                var iidMeter = IID_IAudioMeterInformation;
                if (_defaultDevice.Activate(ref iidMeter, 1, IntPtr.Zero, out object meterObj) == 0)
                {
                    _meterInfo = (IAudioMeterInformation)meterObj;
                }
            }
            catch
            {
                // Fallback gracefully
            }
        }

        public float GetMasterVolume()
        {
            if (_endpointVolume == null) return 1.0f;
            try
            {
                _endpointVolume.GetMasterVolumeLevelScalar(out float level);
                return level;
            }
            catch
            {
                return 1.0f;
            }
        }

        public void SetMasterVolume(float level)
        {
            if (_endpointVolume == null) return;
            try
            {
                var ctx = Guid.Empty;
                level = Math.Clamp(level, 0.0f, 1.0f);
                _endpointVolume.SetMasterVolumeLevelScalar(level, ref ctx);
            }
            catch { }
        }

        public float GetPeakLevel()
        {
            if (_meterInfo == null) return 0.0f;
            try
            {
                _meterInfo.GetPeakValue(out float peak);
                return Math.Clamp(peak, 0.0f, 1.0f);
            }
            catch
            {
                return 0.0f;
            }
        }

        public bool GetMute()
        {
            if (_endpointVolume == null) return false;
            try
            {
                _endpointVolume.GetMute(out bool mute);
                return mute;
            }
            catch
            {
                return false;
            }
        }

        public void SetMute(bool mute)
        {
            if (_endpointVolume == null) return;
            try
            {
                var ctx = Guid.Empty;
                _endpointVolume.SetMute(mute, ref ctx);
            }
            catch { }
        }
    }
}
