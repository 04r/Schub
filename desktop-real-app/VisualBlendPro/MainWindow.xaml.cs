using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace VisualBlendPro;

public partial class MainWindow : Window
{
  private const int HotkeyId = 0xBEEF;

  private AppConfig _config = new();
  private WheelWindow? _wheel;
  private nint _hwnd;
  private bool _hotkeyRegistered;
  private Forms.NotifyIcon? _trayIcon;
  private bool _exitRequested;
  private Forms.ToolStripMenuItem? _soundMenuItem;
  private Forms.ToolStripMenuItem? _soundStyleMenu;
  private string _activeTab = "Actions";
  private bool _capturingHotkey;
  private bool _initialized;

  private string ConfigPath => Path.Combine(AppContext.BaseDirectory, "actions.json");

  public MainWindow()
  {
    InitializeComponent();
    Logger.Info("MainWindow constructed");

    SourceInitialized += (_, _) =>
    {
      LoadConfig();
      InitHotkey();
      SoundFx.EnsureSoundsDir();
      MediaInfo.RefreshInBackground();
      DrawHeaderLogo();
      _initialized = true;
    };
    Closed += (_, _) => OnClosedSafe();

    OpenConfigBtn.Click += (_, _) => OpenConfig();
    ReloadBtn.Click += (_, _) => LoadConfig(true);
    HideToTrayBtn.Click += (_, _) => Hide();
    ExitBtn.Click += (_, _) => RequestExit();

    InitTrayIcon();
  }

  private void DrawHeaderLogo()
  {
    var c = LogoCanvas;
    var cx = 14.0;
    var cy = 14.0;
    var spokes = 6;
    var innerR = 3.5;
    var outerR = 11.0;
    var dotR = 1.5;
    var stroke = new SolidColorBrush(Color.FromArgb(0xCC, 0xE4, 0xE4, 0xE7));

    var center = new System.Windows.Shapes.Ellipse { Width = 3, Height = 3, Fill = stroke };
    Canvas.SetLeft(center, cx - 1.5);
    Canvas.SetTop(center, cy - 1.5);
    c.Children.Add(center);

    for (var i = 0; i < spokes; i++)
    {
      var angle = (-Math.PI / 2.0) + (i * 2.0 * Math.PI / spokes);
      c.Children.Add(new System.Windows.Shapes.Line
      {
        X1 = cx + innerR * Math.Cos(angle), Y1 = cy + innerR * Math.Sin(angle),
        X2 = cx + outerR * Math.Cos(angle), Y2 = cy + outerR * Math.Sin(angle),
        Stroke = stroke, StrokeThickness = 1.2,
        StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
      });

      var dot = new System.Windows.Shapes.Ellipse { Width = dotR * 2, Height = dotR * 2, Fill = stroke };
      Canvas.SetLeft(dot, cx + outerR * Math.Cos(angle) - dotR);
      Canvas.SetTop(dot, cy + outerR * Math.Sin(angle) - dotR);
      c.Children.Add(dot);
    }
  }

  private void Tab_Click(object sender, RoutedEventArgs e)
  {
    if (sender is not Button btn || btn.Tag is not string tab) return;
    SwitchTab(tab);
  }

  private void SwitchTab(string tab)
  {
    _activeTab = tab;

    PanelActions.Visibility = tab == "Actions" ? Visibility.Visible : Visibility.Collapsed;
    PanelSounds.Visibility = tab == "Sounds" ? Visibility.Visible : Visibility.Collapsed;
    PanelAppearance.Visibility = tab == "Appearance" ? Visibility.Visible : Visibility.Collapsed;

    var active = FindResource("BtnActive") as Style;
    var normal = FindResource("Btn") as Style;

    TabActions.Style = tab == "Actions" ? active : normal;
    TabSounds.Style = tab == "Sounds" ? active : normal;
    TabAppearance.Style = tab == "Appearance" ? active : normal;

    if (tab == "Sounds") RefreshSoundStatuses();
  }

  private void InitTrayIcon()
  {
    _trayIcon = new Forms.NotifyIcon
    {
      Text = "VisualBlend Pro",
      Icon = LogoIcon.Create(32),
      Visible = true
    };

    var menu = new Forms.ContextMenuStrip();
    menu.BackColor = System.Drawing.Color.FromArgb(24, 24, 27);
    menu.ForeColor = System.Drawing.Color.FromArgb(161, 161, 170);
    menu.Renderer = new DarkMenuRenderer();
    menu.ShowImageMargin = false;

    var header = new Forms.ToolStripLabel("VisualBlend Pro")
    {
      ForeColor = System.Drawing.Color.FromArgb(228, 228, 231),
      Font = new System.Drawing.Font("Segoe UI", 9, System.Drawing.FontStyle.Bold),
      Padding = new Forms.Padding(4, 6, 4, 2),
    };
    menu.Items.Add(header);

    var hotkeyLabel = new Forms.ToolStripLabel("Hotkey: Ctrl + ;")
    {
      ForeColor = System.Drawing.Color.FromArgb(82, 82, 91),
      Font = new System.Drawing.Font("Segoe UI", 8),
      Padding = new Forms.Padding(4, 0, 4, 4),
    };
    menu.Items.Add(hotkeyLabel);
    menu.Items.Add(new Forms.ToolStripSeparator());

    menu.Items.Add("Show Settings", null, (_, _) => Dispatcher.Invoke(ShowMain));

    _soundMenuItem = new Forms.ToolStripMenuItem("Sound Effects")
    {
      Checked = true,
      CheckOnClick = true,
    };
    _soundMenuItem.CheckedChanged += (_, _) =>
    {
      var on = _soundMenuItem.Checked;
      SoundFx.Enabled = on;
      _config.SoundConfig.Enabled = on;
      try { _config.Save(ConfigPath); } catch { }
      Dispatcher.Invoke(RefreshSoundToggle);
    };
    menu.Items.Add(_soundMenuItem);

    _soundStyleMenu = new Forms.ToolStripMenuItem("Sound Style");
    foreach (var style in SoundFx.AvailableStyles)
    {
      var s = style;
      var item = new Forms.ToolStripMenuItem(s) { CheckOnClick = false };
      item.Click += (_, _) => Dispatcher.Invoke(() => SetSoundStyle(s));
      _soundStyleMenu.DropDownItems.Add(item);
    }
    menu.Items.Add(_soundStyleMenu);

    var presetsMenu = new Forms.ToolStripMenuItem("Load Preset");
    foreach (var kv in AppConfig.Presets)
    {
      var name = kv.Key;
      presetsMenu.DropDownItems.Add(name, null, (_, _) => Dispatcher.Invoke(() => ApplyPreset(name)));
    }
    menu.Items.Add(presetsMenu);

    menu.Items.Add(new Forms.ToolStripSeparator());
    menu.Items.Add("Edit actions.json", null, (_, _) => Dispatcher.Invoke(OpenConfig));
    menu.Items.Add("Reload Config", null, (_, _) => Dispatcher.Invoke(() => LoadConfig(true)));
    menu.Items.Add(new Forms.ToolStripSeparator());
    menu.Items.Add("Exit", null, (_, _) => Dispatcher.Invoke(RequestExit));

    _trayIcon.ContextMenuStrip = menu;
    _trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(ShowMain);
  }

  private void ShowMain()
  {
    Show();
    WindowState = WindowState.Normal;
    Activate();
  }

  private void LoadConfig(bool showToast = false)
  {
    Logger.Info("LoadConfig");
    _config = AppConfig.LoadOrDefault(ConfigPath);
    SoundFx.Enabled = _config.SoundConfig.Enabled;
    SoundFx.Style = _config.SoundConfig.Style;

    if (_soundMenuItem != null)
      _soundMenuItem.Checked = _config.SoundConfig.Enabled;

    UpdateSoundStyleChecks();
    RefreshSoundToggle();
    RefreshSoundStyleButtons();
    RefreshSoundStatuses();
    RebuildActionsList();
    SyncAppearanceControls();
    SyncKeybindUI();

    if (showToast)
      MessageBox.Show("Reloaded actions.json", "VisualBlend Pro",
        MessageBoxButton.OK, MessageBoxImage.Information);

    if (_initialized && _hotkeyRegistered)
    {
      CleanupHotkey();
      InitHotkey();
    }
  }

  // ====== ACTIONS TAB ======

  private void RebuildActionsList()
  {
    ActionsListPanel.Children.Clear();
    var actions = _config.Actions ?? new List<ActionItem>();

    if (actions.Count == 0)
    {
      ActionsListPanel.Children.Add(new TextBlock
      {
        Text = "No actions configured",
        FontSize = 11, Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0x52, 0x52, 0x5B)),
        FontStyle = FontStyles.Italic,
      });
      return;
    }

    for (var idx = 0; idx < actions.Count; idx++)
    {
      var a = actions[idx];
      var capturedIdx = idx;
      var row = new Grid { Margin = new Thickness(0, 0, 0, 4) };
      row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
      row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

      var label = new TextBlock { FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center };
      label.Inlines.Add(new System.Windows.Documents.Run(a.Label)
      {
        Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xA1, 0xA1, 0xAA)),
      });
      label.Inlines.Add(new System.Windows.Documents.Run($"  {(a.Type ?? "run").ToUpperInvariant()}")
      {
        FontSize = 9.5,
        Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0x52, 0x52, 0x5B)),
      });
      Grid.SetColumn(label, 0);
      row.Children.Add(label);

      var del = new Button
      {
        Content = "\u2715",
        FontSize = 10, Padding = new Thickness(6, 2, 6, 2),
        Background = Brushes.Transparent,
        Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0x52, 0x52, 0x5B)),
        BorderThickness = new Thickness(0), Cursor = System.Windows.Input.Cursors.Hand,
      };
      del.Click += (_, _) => RemoveAction(capturedIdx);
      Grid.SetColumn(del, 1);
      row.Children.Add(del);

      ActionsListPanel.Children.Add(row);
    }
  }

  private void AddAction_Click(object sender, RoutedEventArgs e)
  {
    var label = AddLabelBox.Text.Trim();
    var cmd = AddCmdBox.Text.Trim();
    if (string.IsNullOrWhiteSpace(label) || string.IsNullOrWhiteSpace(cmd)) return;

    var typeItem = AddTypeBox.SelectedItem as ComboBoxItem;
    var type = typeItem?.Content?.ToString() ?? "run";

    _config.Actions ??= new List<ActionItem>();
    _config.Actions.Add(new ActionItem { Label = label, Type = type, Command = cmd });
    SaveConfig();
    RebuildActionsList();

    AddLabelBox.Text = "";
    AddCmdBox.Text = "";
    AddTypeBox.SelectedIndex = 0;
  }

  private void RemoveAction(int index)
  {
    if (_config.Actions == null || index < 0 || index >= _config.Actions.Count) return;
    _config.Actions.RemoveAt(index);
    SaveConfig();
    RebuildActionsList();
  }

  private void ApplyPreset(string name)
  {
    if (!AppConfig.Presets.TryGetValue(name, out var actions)) return;
    Logger.Info($"ApplyPreset '{name}'");
    _config.Actions = new List<ActionItem>(actions);
    SaveConfig();
    RebuildActionsList();
    MessageBox.Show($"Loaded \"{name}\" preset with {actions.Count} actions.",
      "VisualBlend Pro", MessageBoxButton.OK, MessageBoxImage.Information);
  }

  private void Preset_Click(object sender, RoutedEventArgs e)
  {
    if (sender is Button btn && btn.Tag is string name)
      ApplyPreset(name);
  }

  // ====== SOUNDS TAB ======

  private void SoundToggle_Click(object sender, RoutedEventArgs e)
  {
    _config.SoundConfig.Enabled = !_config.SoundConfig.Enabled;
    SoundFx.Enabled = _config.SoundConfig.Enabled;
    if (_soundMenuItem != null) _soundMenuItem.Checked = _config.SoundConfig.Enabled;
    RefreshSoundToggle();
    SaveConfig();
  }

  private void RefreshSoundToggle()
  {
    SoundToggleBtn.Content = _config.SoundConfig.Enabled ? "ON" : "OFF";
  }

  private void SoundStyle_Click(object sender, RoutedEventArgs e)
  {
    if (sender is Button btn && btn.Tag is string style)
      SetSoundStyle(style);
  }

  private void SetSoundStyle(string style)
  {
    _config.SoundConfig.Style = style;
    SoundFx.Style = style;
    UpdateSoundStyleChecks();
    RefreshSoundStyleButtons();
    RefreshSoundStatuses();
    SaveConfig();
  }

  private void RefreshSoundStyleButtons()
  {
    var active = FindResource("BtnActive") as Style;
    var normal = FindResource("Btn") as Style;
    foreach (var child in SoundStylePanel.Children)
    {
      if (child is Button b && b.Tag is string s)
        b.Style = string.Equals(s, _config.SoundConfig.Style, StringComparison.OrdinalIgnoreCase) ? active : normal;
    }
  }

  private void UpdateSoundStyleChecks()
  {
    if (_soundStyleMenu == null) return;
    foreach (Forms.ToolStripMenuItem item in _soundStyleMenu.DropDownItems)
      item.Checked = string.Equals(item.Text, _config.SoundConfig.Style, StringComparison.OrdinalIgnoreCase);
  }

  private void BrowseSound_Click(object sender, RoutedEventArgs e)
  {
    if (sender is not Button btn || btn.Tag is not string which) return;

    var dlg = new Microsoft.Win32.OpenFileDialog
    {
      Title = $"Select {which} sound",
      Filter = "Audio files (*.wav;*.mp3;*.ogg;*.flac;*.m4a)|*.wav;*.mp3;*.ogg;*.flac;*.m4a|All files (*.*)|*.*",
      RestoreDirectory = true,
    };

    if (dlg.ShowDialog() == true)
    {
      try
      {
        SoundFx.CopyCustomSound(dlg.FileName, $"{which}.wav");
        RefreshSoundStatuses();

        if (!string.Equals(_config.SoundConfig.Style, "Custom", StringComparison.OrdinalIgnoreCase))
        {
          SetSoundStyle("Custom");
        }
      }
      catch (Exception ex)
      {
        Logger.Error($"BrowseSound failed for {which}", ex);
        MessageBox.Show($"Failed to copy sound file: {ex.Message}", "Error");
      }
    }
  }

  private void PreviewSound_Click(object sender, RoutedEventArgs e)
  {
    if (sender is Button btn && btn.Tag is string which)
      SoundFx.PreviewSound(which);
  }

  private void RefreshSoundStatuses()
  {
    OpenWavStatus.Text = SoundFx.HasCustomSound("open.wav") ? "loaded" : "not found";
    CloseWavStatus.Text = SoundFx.HasCustomSound("close.wav") ? "loaded" : "not found";
    ClickWavStatus.Text = SoundFx.HasCustomSound("click.wav") ? "loaded" : "not found";
  }

  // ====== APPEARANCE TAB ======

  private void SyncAppearanceControls()
  {
    BlurSlider.Value = _config.Overlay.BlurRadius;
    BlurValueText.Text = _config.Overlay.BlurRadius.ToString();
    ScrimSlider.Value = _config.Overlay.ScrimOpacity;
    ScrimValueText.Text = $"{_config.Overlay.ScrimOpacity}%";
    RefreshAnimSpeedButtons();
    RefreshAccentColorSelection();
  }

  private void BlurSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
  {
    if (!_initialized) return;
    var val = (int)BlurSlider.Value;
    _config.Overlay.BlurRadius = val;
    if (BlurValueText != null) BlurValueText.Text = val.ToString();
    SaveConfig();
  }

  private void ScrimSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
  {
    if (!_initialized) return;
    var val = (int)ScrimSlider.Value;
    _config.Overlay.ScrimOpacity = val;
    if (ScrimValueText != null) ScrimValueText.Text = $"{val}%";
    SaveConfig();
  }

  private void AnimSpeed_Click(object sender, RoutedEventArgs e)
  {
    if (sender is Button btn && btn.Tag is string speed)
    {
      _config.Overlay.AnimSpeed = speed;
      RefreshAnimSpeedButtons();
      SaveConfig();
    }
  }

  private void RefreshAnimSpeedButtons()
  {
    var active = FindResource("BtnActive") as Style;
    var normal = FindResource("Btn") as Style;
    foreach (var child in AnimSpeedPanel.Children)
    {
      if (child is Button b && b.Tag is string s)
        b.Style = string.Equals(s, _config.Overlay.AnimSpeed ?? "Normal", StringComparison.OrdinalIgnoreCase) ? active : normal;
    }
  }

  private void AccentColor_Click(object sender, RoutedEventArgs e)
  {
    if (sender is Button btn && btn.Tag is string hex)
    {
      _config.AccentColor = hex;
      RefreshAccentColorSelection();
      SaveConfig();
    }
  }

  private void RefreshAccentColorSelection()
  {
    foreach (var child in AccentColorPanel.Children)
    {
      if (child is Button b && b.Tag is string hex && b.Template?.LoadContent() is Border bd)
      {
        var selected = string.Equals(hex, _config.AccentColor, StringComparison.OrdinalIgnoreCase);
        var tmpl = new ControlTemplate();
        var factory = new FrameworkElementFactory(typeof(Border));
        factory.SetValue(Border.BackgroundProperty, bd.Background);
        factory.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        factory.SetValue(Border.BorderBrushProperty,
          selected ? new SolidColorBrush(Colors.White) : new SolidColorBrush(Color.FromArgb(0xFF, 0x3F, 0x3F, 0x46)));
        factory.SetValue(Border.BorderThicknessProperty, new Thickness(selected ? 2.5 : 1));
        tmpl.VisualTree = factory;
        b.Template = tmpl;
      }
    }
  }

  // ====== CONFIG SAVE ======

  private void SaveConfig()
  {
    try { _config.Save(ConfigPath); }
    catch (Exception ex) { Logger.Error("SaveConfig failed", ex); }
  }

  // ====== HOTKEY / WHEEL ======

  private void InitHotkey()
  {
    if (_hotkeyRegistered) return;
    Logger.Info("InitHotkey");

    var helper = new WindowInteropHelper(this);
    _hwnd = helper.Handle;
    if (_hwnd == 0) return;

    var source = HwndSource.FromHwnd(_hwnd);
    source?.AddHook(WndProc);

    var (mods, vk) = HotkeyToNative(_config.Hotkey);
    _hotkeyRegistered = Native.RegisterHotKey(_hwnd, HotkeyId, mods, vk);
    if (!_hotkeyRegistered)
    {
      var err = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
      Logger.Error($"RegisterHotKey failed, error {err}");
    }
  }

  private void CleanupHotkey()
  {
    if (!_hotkeyRegistered || _hwnd == 0) return;
    try { Native.UnregisterHotKey(_hwnd, HotkeyId); } catch { }
    _hotkeyRegistered = false;
  }

  private void OnClosedSafe()
  {
    Logger.Info("OnClosedSafe");
    CleanupHotkey();
    if (_trayIcon is not null)
    {
      _trayIcon.Visible = false;
      _trayIcon.Dispose();
      _trayIcon = null;
    }
  }

  private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
  {
    if (msg == Native.WM_HOTKEY && (int)wParam == HotkeyId)
    {
      handled = true;
      ToggleWheel();
    }
    return 0;
  }

  private void ToggleWheel()
  {
    try
    {
      Logger.Info("ToggleWheel");

      if (_wheel is not null)
      {
        Logger.Info("Wheel exists -> closing");
        CloseWheel();
        return;
      }

      var (cursorX, cursorY) = GetCursor();
      var screen = Forms.Screen.FromPoint(new System.Drawing.Point(cursorX, cursorY));
      var boundsPx = screen.Bounds;

      var dpi = GetMonitorDpi(cursorX, cursorY);
      var sx = 96.0 / dpi.dpiX;
      var sy = 96.0 / dpi.dpiY;

      var bg = CaptureRegion(boundsPx);
      var media = MediaInfo.GetCached();

      _wheel = new WheelWindow(_config, bg, ConfigPath, media);
      _wheel.ActionChosen += OnWheelAction;
      _wheel.Dismissed += (_, _) => CloseWheel();
      _wheel.Left = boundsPx.Left * sx;
      _wheel.Top = boundsPx.Top * sy;
      _wheel.Width = boundsPx.Width * sx;
      _wheel.Height = boundsPx.Height * sy;

      Logger.Info($"Showing wheel {_wheel.Width}x{_wheel.Height}");
      _wheel.Show();
      _wheel.Activate();
    }
    catch (Exception ex)
    {
      Logger.Error($"ToggleWheel crashed\n{ex}");
    }
  }

  private void OnWheelAction(object? sender, ActionItem action)
  {
    Logger.Info($"OnWheelAction label='{action.Label}'");
    CloseWheel();
    Dispatcher.BeginInvoke(new Action(() => RunAction(action)));
  }

  private void CloseWheel()
  {
    if (_wheel is null) return;
    Logger.Info("CloseWheel");

    var w = _wheel;
    _wheel = null;

    w.ActionChosen -= OnWheelAction;
    try { w.Close(); } catch { }

    MediaInfo.RefreshInBackground();
    LoadConfig();
  }

  private static (int x, int y) GetCursor()
  {
    if (Native.GetCursorPos(out var p)) return (p.X, p.Y);
    return (0, 0);
  }

  private static BitmapImage? CaptureRegion(System.Drawing.Rectangle r)
  {
    try
    {
      using var bmp = new System.Drawing.Bitmap(r.Width, r.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
      using (var g = System.Drawing.Graphics.FromImage(bmp))
        g.CopyFromScreen(r.Location, System.Drawing.Point.Empty, r.Size);

      using var ms = new MemoryStream();
      bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
      ms.Position = 0;

      var bi = new BitmapImage();
      bi.BeginInit();
      bi.CacheOption = BitmapCacheOption.OnLoad;
      bi.StreamSource = ms;
      bi.EndInit();
      bi.Freeze();
      return bi;
    }
    catch (Exception ex)
    {
      Logger.Error("CaptureRegion failed", ex);
      return null;
    }
  }

  private static (uint dpiX, uint dpiY) GetMonitorDpi(int xPx, int yPx)
  {
    try
    {
      var pt = new Native.POINT { X = xPx, Y = yPx };
      var hmon = Native.MonitorFromPoint(pt, Native.MONITOR_DEFAULTTONEAREST);
      if (hmon != 0 && Native.GetDpiForMonitor(hmon, Native.MDT_EFFECTIVE_DPI, out var dx, out var dy) == 0)
        return (dx, dy);
    }
    catch { }
    return (96, 96);
  }

  private void RequestExit()
  {
    Logger.Info("RequestExit");
    _exitRequested = true;
    OnClosedSafe();
    Application.Current.Shutdown();
  }

  private void RunAction(ActionItem action)
  {
    Logger.Info($"RunAction label='{action.Label}' type='{action.Type}' cmd='{action.Command}'");

    try
    {
      var t = (action.Type ?? "run").Trim().ToLowerInvariant();
      var cmd = (action.Command ?? "").Trim();

      switch (t)
      {
        case "run":
          RunCommand(cmd);
          break;
        case "uri":
          Logger.Info($"RunUri '{cmd}'");
          if (!string.IsNullOrWhiteSpace(cmd))
            Process.Start(new ProcessStartInfo(cmd) { UseShellExecute = true });
          break;
        case "shutdown":
          RunShutdown(cmd);
          break;
        case "volume":
        case "brightness":
          break;
        default:
          Logger.Info($"Unknown type '{t}'");
          break;
      }
    }
    catch (Exception ex)
    {
      Logger.Error("RunAction failed", ex);
    }

    Logger.Info("RunAction completed, app still alive");
  }

  private static void RunShutdown(string kind)
  {
    var k = (kind ?? "").Trim().ToLowerInvariant();
    var args = k switch
    {
      "restart" or "reboot" => "/r /t 0",
      "logoff" or "logout" => "/l",
      _ => "/s /t 0",
    };
    Logger.Info($"RunShutdown args='{args}'");
    Process.Start(new ProcessStartInfo("shutdown.exe", args) { UseShellExecute = true });
  }

  private static void RunCommand(string commandLine)
  {
    Logger.Info($"RunCommand raw='{commandLine}'");
    if (string.IsNullOrWhiteSpace(commandLine)) return;
    commandLine = ExpandEnv(commandLine);

    var (file, args) = SplitExeAndArgs(commandLine);
    Logger.Info($"RunCommand exe='{file}' args='{args}'");
    Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true });
  }

  private static (string file, string args) SplitExeAndArgs(string s)
  {
    s = s.Trim();
    if (s.StartsWith('"'))
    {
      var end = s.IndexOf('"', 1);
      if (end > 1)
        return (s[1..end], s[(end + 1)..].TrimStart());
    }
    var space = s.IndexOf(' ');
    if (space < 0) return (s, "");
    return (s[..space], s[(space + 1)..]);
  }

  private static string ExpandEnv(string s)
  {
    var dst = new char[32768];
    var len = Native.ExpandEnvironmentStrings(s, dst, (uint)dst.Length);
    if (len == 0 || len > dst.Length) return s;
    return new string(dst, 0, (int)len - 1);
  }

  private void OpenConfig()
  {
    try
    {
      Logger.Info("OpenConfig");
      Process.Start(new ProcessStartInfo("notepad.exe", $"\"{ConfigPath}\"") { UseShellExecute = true });
    }
    catch (Exception ex)
    {
      Logger.Error("OpenConfig failed", ex);
    }
  }

  private static (uint mods, uint vk) HotkeyToNative(HotkeyConfig cfg)
  {
    uint mods = 0;
    foreach (var m in (cfg.Modifiers ?? new List<string>()))
    {
      switch ((m ?? "").Trim().ToLowerInvariant())
      {
        case "alt": mods |= Native.MOD_ALT; break;
        case "ctrl":
        case "control": mods |= Native.MOD_CONTROL; break;
        case "shift": mods |= Native.MOD_SHIFT; break;
        case "win":
        case "windows": mods |= Native.MOD_WIN; break;
      }
    }

    uint vk = KeyNameToVk(cfg.Key ?? "OemSemicolon");
    return (mods, vk);
  }

  private static uint KeyNameToVk(string keyName)
  {
    if (Enum.TryParse<Key>(keyName, true, out var key))
    {
      var vk = KeyInterop.VirtualKeyFromKey(key);
      if (vk != 0) return (uint)vk;
    }
    return (uint)Native.VK_OEM_1;
  }

  private static string KeyToDisplayName(string keyName)
  {
    if (string.IsNullOrWhiteSpace(keyName)) return ";";
    return keyName switch
    {
      "OemSemicolon" or "Oem1" => ";",
      "OemComma" or "Oem102" => ",",
      "OemPeriod" => ".",
      "OemQuestion" => "/",
      "OemOpenBrackets" => "[",
      "OemCloseBrackets" or "Oem6" => "]",
      "OemQuotes" or "Oem7" => "'",
      "OemBackslash" or "Oem5" => "\\",
      "OemMinus" => "-",
      "OemPlus" => "=",
      "OemTilde" or "Oem3" => "`",
      _ => keyName.Replace("Oem", "").Replace("Key", ""),
    };
  }

  // ====== KEYBIND UI ======

  private void SyncKeybindUI()
  {
    var cfg = _config.Hotkey ?? new HotkeyConfig();
    var mods = cfg.Modifiers ?? new List<string>();

    ChkCtrl.IsChecked = mods.Any(m => m.Equals("Ctrl", StringComparison.OrdinalIgnoreCase));
    ChkAlt.IsChecked = mods.Any(m => m.Equals("Alt", StringComparison.OrdinalIgnoreCase));
    ChkShift.IsChecked = mods.Any(m => m.Equals("Shift", StringComparison.OrdinalIgnoreCase));
    ChkWin.IsChecked = mods.Any(m => m.Equals("Win", StringComparison.OrdinalIgnoreCase));

    UpdateHotkeyDisplayText();
  }

  private void UpdateHotkeyDisplayText()
  {
    var cfg = _config.Hotkey ?? new HotkeyConfig();
    var parts = new List<string>();
    var mods = cfg.Modifiers ?? new List<string>();
    if (mods.Any(m => m.Equals("Ctrl", StringComparison.OrdinalIgnoreCase))) parts.Add("Ctrl");
    if (mods.Any(m => m.Equals("Alt", StringComparison.OrdinalIgnoreCase))) parts.Add("Alt");
    if (mods.Any(m => m.Equals("Shift", StringComparison.OrdinalIgnoreCase))) parts.Add("Shift");
    if (mods.Any(m => m.Equals("Win", StringComparison.OrdinalIgnoreCase))) parts.Add("Win");
    parts.Add(KeyToDisplayName(cfg.Key));

    var display = string.Join(" + ", parts);
    HotkeyDisplayText.Text = display;
    HeaderHotkeyBadge.Text = display;
    HeaderTagline.Text = $"Minimal wheel launcher  \u00b7  press {display} anywhere";
  }

  private void ModifierChanged(object sender, RoutedEventArgs e)
  {
    if (!_initialized || _capturingHotkey) return;
    ApplyModifiersFromCheckboxes();
    ReRegisterHotkey();
    SaveConfig();
    UpdateHotkeyDisplayText();
  }

  private void ApplyModifiersFromCheckboxes()
  {
    _config.Hotkey ??= new HotkeyConfig();
    var mods = new List<string>();
    if (ChkCtrl.IsChecked == true) mods.Add("Ctrl");
    if (ChkAlt.IsChecked == true) mods.Add("Alt");
    if (ChkShift.IsChecked == true) mods.Add("Shift");
    if (ChkWin.IsChecked == true) mods.Add("Win");
    _config.Hotkey.Modifiers = mods;
  }

  private void ChangeHotkey_Click(object sender, RoutedEventArgs e)
  {
    if (_capturingHotkey) return;
    _capturingHotkey = true;
    HotkeyDisplayText.Text = "Press any key...";
    ChangeHotkeyBtn.Content = "Listening...";
    PreviewKeyDown += CaptureHotkey;
  }

  private void CaptureHotkey(object sender, System.Windows.Input.KeyEventArgs e)
  {
    var key = e.Key == Key.System ? e.SystemKey : e.Key;

    if (key == Key.LeftCtrl || key == Key.RightCtrl ||
        key == Key.LeftAlt || key == Key.RightAlt ||
        key == Key.LeftShift || key == Key.RightShift ||
        key == Key.LWin || key == Key.RWin)
      return;

    e.Handled = true;
    PreviewKeyDown -= CaptureHotkey;
    _capturingHotkey = false;

    _config.Hotkey ??= new HotkeyConfig();
    _config.Hotkey.Key = key.ToString();
    ApplyModifiersFromCheckboxes();

    ReRegisterHotkey();
    SaveConfig();
    UpdateHotkeyDisplayText();
    ChangeHotkeyBtn.Content = "Change Key";
  }

  private void ReRegisterHotkey()
  {
    CleanupHotkey();
    InitHotkey();
  }

  protected override void OnClosing(CancelEventArgs e)
  {
    if (!_exitRequested)
    {
      Logger.Info("OnClosing -> hide to tray");
      e.Cancel = true;
      Hide();
      return;
    }
    base.OnClosing(e);
  }
}

internal class DarkMenuRenderer : Forms.ToolStripProfessionalRenderer
{
  public DarkMenuRenderer() : base(new DarkMenuColors()) { }

  protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
  {
    e.TextColor = System.Drawing.Color.FromArgb(180, 180, 185);
    base.OnRenderItemText(e);
  }
}

internal class DarkMenuColors : Forms.ProfessionalColorTable
{
  private static readonly System.Drawing.Color Bg = System.Drawing.Color.FromArgb(24, 24, 27);
  private static readonly System.Drawing.Color Border = System.Drawing.Color.FromArgb(39, 39, 42);
  private static readonly System.Drawing.Color Highlight = System.Drawing.Color.FromArgb(39, 39, 42);

  public override System.Drawing.Color MenuBorder => Border;
  public override System.Drawing.Color MenuItemBorder => Border;
  public override System.Drawing.Color MenuItemSelected => Highlight;
  public override System.Drawing.Color MenuItemSelectedGradientBegin => Highlight;
  public override System.Drawing.Color MenuItemSelectedGradientEnd => Highlight;
  public override System.Drawing.Color MenuItemPressedGradientBegin => Highlight;
  public override System.Drawing.Color MenuItemPressedGradientEnd => Highlight;
  public override System.Drawing.Color MenuStripGradientBegin => Bg;
  public override System.Drawing.Color MenuStripGradientEnd => Bg;
  public override System.Drawing.Color ToolStripDropDownBackground => Bg;
  public override System.Drawing.Color ImageMarginGradientBegin => Bg;
  public override System.Drawing.Color ImageMarginGradientMiddle => Bg;
  public override System.Drawing.Color ImageMarginGradientEnd => Bg;
  public override System.Drawing.Color SeparatorDark => Border;
  public override System.Drawing.Color SeparatorLight => Bg;
}
