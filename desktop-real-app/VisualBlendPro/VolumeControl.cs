using System;
using System.Runtime.InteropServices;

namespace VisualBlendPro;

internal static class VolumeControl
{
  public static int GetVolume()
  {
    try
    {
      var vol = GetEndpointVolume();
      if (vol == null) return -1;
      vol.GetMasterVolumeLevelScalar(out var level);
      Marshal.ReleaseComObject(vol);
      return (int)Math.Round(level * 100);
    }
    catch { return -1; }
  }

  public static void SetVolume(int percent)
  {
    try
    {
      percent = Math.Max(0, Math.Min(100, percent));
      var vol = GetEndpointVolume();
      if (vol == null) return;
      vol.SetMasterVolumeLevelScalar(percent / 100f, Guid.Empty);
      Marshal.ReleaseComObject(vol);
    }
    catch { }
  }

  public static bool IsMuted()
  {
    try
    {
      var vol = GetEndpointVolume();
      if (vol == null) return false;
      vol.GetMute(out var muted);
      Marshal.ReleaseComObject(vol);
      return muted;
    }
    catch { return false; }
  }

  public static void ToggleMute()
  {
    try
    {
      var vol = GetEndpointVolume();
      if (vol == null) return;
      vol.GetMute(out var muted);
      vol.SetMute(!muted, Guid.Empty);
      Marshal.ReleaseComObject(vol);
    }
    catch { }
  }

  private static IAudioEndpointVolume? GetEndpointVolume()
  {
    var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
    enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out var device);
    if (device == null) return null;

    var iidAEV = typeof(IAudioEndpointVolume).GUID;
    device.Activate(ref iidAEV, 0, IntPtr.Zero, out var obj);
    Marshal.ReleaseComObject(device);
    Marshal.ReleaseComObject(enumerator);
    return obj as IAudioEndpointVolume;
  }

  [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
  private class MMDeviceEnumerator { }

  [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  private interface IMMDeviceEnumerator
  {
    int NotUsed1();
    int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, [MarshalAs(UnmanagedType.Interface)] out IMMDevice device);
  }

  [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  private interface IMMDevice
  {
    int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
  }

  [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  private interface IAudioEndpointVolume
  {
    int RegisterControlChangeNotify(IntPtr pNotify);
    int UnregisterControlChangeNotify(IntPtr pNotify);
    int GetChannelCount(out uint pnChannelCount);
    int SetMasterVolumeLevel(float fLevelDB, Guid pguidEventContext);
    int SetMasterVolumeLevelScalar(float fLevel, Guid pguidEventContext);
    int GetMasterVolumeLevel(out float pfLevelDB);
    int GetMasterVolumeLevelScalar(out float pfLevel);
    int SetChannelVolumeLevel(uint nChannel, float fLevelDB, Guid pguidEventContext);
    int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, Guid pguidEventContext);
    int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
    int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
    int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, Guid pguidEventContext);
    int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
  }

  private enum EDataFlow { eRender = 0 }
  private enum ERole { eMultimedia = 1 }
}
