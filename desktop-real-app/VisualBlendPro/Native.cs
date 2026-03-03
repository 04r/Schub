using System.Runtime.InteropServices;

namespace VisualBlendPro;

internal static class Native
{
  public const int WM_HOTKEY = 0x0312;
  public const uint MOD_ALT = 0x0001;
  public const uint MOD_CONTROL = 0x0002;
  public const uint MOD_SHIFT = 0x0004;
  public const uint MOD_WIN = 0x0008;

  public const int VK_OEM_1 = 0xBA; // ';:' on US layout

  [DllImport("user32.dll", SetLastError = true)]
  public static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

  [DllImport("user32.dll", SetLastError = true)]
  public static extern bool UnregisterHotKey(nint hWnd, int id);

  [DllImport("user32.dll")]
  public static extern bool GetCursorPos(out POINT lpPoint);

  [StructLayout(LayoutKind.Sequential)]
  public struct POINT
  {
    public int X;
    public int Y;
  }

  [DllImport("Kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
  public static extern uint ExpandEnvironmentStrings(string lpSrc, char[] lpDst, uint nSize);

  [DllImport("user32.dll")]
  public static extern nint MonitorFromPoint(POINT pt, uint dwFlags);

  [DllImport("Shcore.dll")]
  public static extern int GetDpiForMonitor(nint hmonitor, int dpiType, out uint dpiX, out uint dpiY);

  public const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
  public const int MDT_EFFECTIVE_DPI = 0;
}

