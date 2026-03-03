using System;
using System.Management;

namespace VisualBlendPro;

internal static class BrightnessControl
{
  private static bool? _supported;

  public static bool IsSupported()
  {
    if (_supported.HasValue) return _supported.Value;
    try
    {
      using var searcher = new ManagementObjectSearcher("root\\WMI",
        "SELECT CurrentBrightness FROM WmiMonitorBrightness");
      using var results = searcher.Get();
      _supported = results.Count > 0;
    }
    catch
    {
      _supported = false;
    }
    return _supported.Value;
  }

  public static int GetBrightness()
  {
    try
    {
      using var searcher = new ManagementObjectSearcher("root\\WMI",
        "SELECT CurrentBrightness FROM WmiMonitorBrightness");
      using var results = searcher.Get();
      foreach (ManagementObject obj in results)
        return Convert.ToInt32(obj["CurrentBrightness"]);
    }
    catch { }
    return -1;
  }

  public static void SetBrightness(int percent)
  {
    try
    {
      percent = Math.Max(0, Math.Min(100, percent));
      using var searcher = new ManagementObjectSearcher("root\\WMI",
        "SELECT * FROM WmiMonitorBrightnessMethods");
      using var results = searcher.Get();
      foreach (ManagementObject obj in results)
      {
        obj.InvokeMethod("WmiSetBrightness", new object[] { 1, (byte)percent });
        break;
      }
    }
    catch { }
  }
}
