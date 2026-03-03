using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace VisualBlendPro;

public partial class WheelWindow : Window
{
  private readonly AppConfig _config;
  private readonly ImageSource? _background;
  private readonly NowPlaying? _nowPlaying;
  private readonly string _configPath;
  private bool _closing;
  private DispatcherTimer? _mediaTimer;

  private bool _editMode;
  private readonly Dictionary<FrameworkElement, int> _elementToAction = new();
  private readonly Dictionary<int, Shape> _spokeShapes = new();
  private readonly List<Rect> _buttonRects = new();
  private double _cx, _cy, _hubRadius;
  private SolidColorBrush? _spokeBrush;
  private double _spokeThickness;
  private DoubleCollection? _spokeDash;
  private FrameworkElement? _dragTarget;
  private Point _dragStart;
  private double _dragOrigLeft, _dragOrigTop;

  public event EventHandler<ActionItem>? ActionChosen;
  public event EventHandler? Dismissed;

  public WheelWindow(AppConfig config, ImageSource? background, string configPath, NowPlaying? nowPlaying = null)
  {
    InitializeComponent();
    _config = config;
    _background = background;
    _configPath = configPath;
    _nowPlaying = nowPlaying;

    Loaded += OnLoaded;
    PreviewKeyDown += OnKey;
  }

  private void OnKey(object sender, KeyEventArgs e)
  {
    var key = e.Key == Key.System ? e.SystemKey : e.Key;

    if (key == Key.Escape)
    {
      e.Handled = true;
      if (_editMode)
        ExitEditMode();
      else
        DismissWheel();
      return;
    }
    if (key == Key.Space)
    {
      e.Handled = true;
      DoPlayPause();
      return;
    }

    if (e.Key == Key.System)
      e.Handled = true;
  }

  private void Scrim_MouseDown(object sender, MouseButtonEventArgs e)
  {
    if (e.OriginalSource == Scrim || e.OriginalSource == BgImage || e.OriginalSource == RootGrid)
      DismissWheel();
  }

  private void DismissWheel()
  {
    if (_closing) return;
    _closing = true;
    Logger.Info("WheelWindow dismiss");
    SoundFx.PlayClose();
    PlayCloseAnimation(() => Dismissed?.Invoke(this, EventArgs.Empty));
  }

  private void OnLoaded(object sender, RoutedEventArgs e)
  {
    try
    {
      if (_background != null)
        BgImage.Source = _background;

      ApplyScrimColor();
      SetupNowPlaying();
      BuildWheel();
      PlayOpenAnimation();
      SoundFx.PlayOpen();
      StartMediaTimer();
    }
    catch (Exception ex)
    {
      Logger.Error($"WheelWindow.OnLoaded crashed\n{ex}");
    }
  }

  private void ApplyScrimColor()
  {
    var color = ParseColor(_config.Overlay.ScrimColor) ?? Colors.Black;
    Scrim.Background = new SolidColorBrush(color);
  }

  // ====== MEDIA BAR ======

  private void SetupNowPlaying()
  {
    var mb = _config.MediaBar;

    if (!mb.Enabled || _nowPlaying == null || string.IsNullOrWhiteSpace(_nowPlaying.Title))
    {
      NowPlayingBar.Visibility = Visibility.Collapsed;
      return;
    }

    switch (mb.Position.ToLowerInvariant())
    {
      case "bottom":
        NowPlayingBar.VerticalAlignment = VerticalAlignment.Bottom;
        NowPlayingBar.HorizontalAlignment = HorizontalAlignment.Center;
        NowPlayingBar.Margin = new Thickness(mb.MarginX, 0, 0, mb.MarginY);
        break;
      case "left":
        NowPlayingBar.VerticalAlignment = VerticalAlignment.Center;
        NowPlayingBar.HorizontalAlignment = HorizontalAlignment.Left;
        NowPlayingBar.Margin = new Thickness(mb.MarginX > 0 ? mb.MarginX : 32, mb.MarginY, 0, 0);
        break;
      case "right":
        NowPlayingBar.VerticalAlignment = VerticalAlignment.Center;
        NowPlayingBar.HorizontalAlignment = HorizontalAlignment.Right;
        NowPlayingBar.Margin = new Thickness(0, mb.MarginY, mb.MarginX > 0 ? mb.MarginX : 32, 0);
        break;
      default:
        NowPlayingBar.VerticalAlignment = VerticalAlignment.Top;
        NowPlayingBar.HorizontalAlignment = HorizontalAlignment.Center;
        NowPlayingBar.Margin = new Thickness(mb.MarginX, mb.MarginY, 0, 0);
        break;
    }

    NowPlayingBar.Background = new SolidColorBrush(ParseColor(mb.Background) ?? Color.FromArgb(0xE8, 0x10, 0x10, 0x12));
    NowPlayingBar.BorderBrush = new SolidColorBrush(ParseColor(mb.BorderColor) ?? Color.FromArgb(0xFF, 0x2A, 0x2A, 0x2E));
    NowPlayingBar.CornerRadius = new CornerRadius(mb.CornerRadius);
    if (mb.MaxWidth > 0) NowPlayingBar.MaxWidth = mb.MaxWidth;

    NowPlayingTitle.Text = _nowPlaying.Title;
    NowPlayingTitle.FontSize = mb.TitleFontSize;
    NowPlayingTitle.Foreground = new SolidColorBrush(ParseColor(mb.TitleColor) ?? Color.FromArgb(0xFF, 0xD4, 0xD4, 0xD8));

    NowPlayingArtist.FontSize = mb.ArtistFontSize;
    NowPlayingArtist.Foreground = new SolidColorBrush(ParseColor(mb.ArtistColor) ?? Color.FromArgb(0xFF, 0x52, 0x52, 0x5B));

    if (!mb.ShowArtist || string.IsNullOrWhiteSpace(_nowPlaying.Artist))
      NowPlayingArtist.Visibility = Visibility.Collapsed;
    else
      NowPlayingArtist.Text = _nowPlaying.Artist;

    NowPlayingTime.Foreground = new SolidColorBrush(ParseColor(mb.TimeColor) ?? Color.FromArgb(0xFF, 0x52, 0x52, 0x5B));

    if (!mb.ShowPlayPause) PlayPauseBtn.Visibility = Visibility.Collapsed;

    if (!mb.ShowTime)
    {
      NowPlayingTime.Visibility = Visibility.Collapsed;
    }
    else
    {
      var pos = FormatTime(_nowPlaying.Position);
      var dur = FormatTime(_nowPlaying.Duration);
      NowPlayingTime.Text = _nowPlaying.Duration.TotalSeconds > 0 ? $"{pos} / {dur}" : pos;
    }

    UpdatePlayPauseIcon(_nowPlaying.IsPlaying);
  }

  private void UpdatePlayPauseIcon(bool isPlaying)
  {
    var icon = PlayPauseBtn.Template.FindName("PlayPauseIcon", PlayPauseBtn) as TextBlock;
    if (icon != null)
      icon.Text = isPlaying ? "\u23F8" : "\u25B6";
  }

  private static string FormatTime(TimeSpan t)
  {
    if (t.TotalHours >= 1)
      return t.ToString(@"h\:mm\:ss");
    return t.ToString(@"m\:ss");
  }

  private void StartMediaTimer()
  {
    if (NowPlayingBar.Visibility != Visibility.Visible) return;
    _mediaTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
    _mediaTimer.Tick += OnMediaTick;
    _mediaTimer.Start();
  }

  private void OnMediaTick(object? sender, EventArgs e)
  {
    var fresh = MediaInfo.GetCached();
    if (fresh == null) return;

    try
    {
      NowPlayingTitle.Text = fresh.Title;
      if (!string.IsNullOrWhiteSpace(fresh.Artist))
        NowPlayingArtist.Text = fresh.Artist;

      var pos = FormatTime(fresh.Position);
      var dur = FormatTime(fresh.Duration);
      NowPlayingTime.Text = fresh.Duration.TotalSeconds > 0 ? $"{pos} / {dur}" : pos;
      UpdatePlayPauseIcon(fresh.IsPlaying);
    }
    catch { }

    MediaInfo.RefreshInBackground();
  }

  private void StopMediaTimer()
  {
    if (_mediaTimer != null)
    {
      _mediaTimer.Stop();
      _mediaTimer.Tick -= OnMediaTick;
      _mediaTimer = null;
    }
  }

  private void PlayPause_Click(object sender, RoutedEventArgs e) => DoPlayPause();

  private void DoPlayPause()
  {
    MediaInfo.TogglePlayPause();
    if (_nowPlaying != null)
    {
      _nowPlaying.IsPlaying = !_nowPlaying.IsPlaying;
      try { UpdatePlayPauseIcon(_nowPlaying.IsPlaying); } catch { }
    }
  }

  // ====== WHEEL BUILDER ======

  private void BuildWheel()
  {
    var wc = _config.Wheel;
    var bc = _config.Button;
    var hc = _config.Hub;
    var wdg = _config.Widget;

    var actionList = _config.Actions ?? new List<ActionItem>();
    var actions = actionList.Where(a => !string.IsNullOrWhiteSpace(a.Label)).Take(wc.MaxActions).ToList();
    if (actions.Count == 0)
      actions.Add(new ActionItem { Label = "Open Notepad", Type = "run", Command = "notepad.exe" });

    var count = actions.Count;
    var radius = (double)wc.Radius;
    var hubRadius = (double)hc.Radius;
    var maxItemW = Math.Max(bc.Width, wdg.Width);
    var canvasSize = (radius + maxItemW / 2.0 + 30) * 2.0;
    var cx = canvasSize / 2.0;
    var cy = canvasSize / 2.0;

    WheelCanvas.Width = canvasSize;
    WheelCanvas.Height = canvasSize;

    _cx = cx;
    _cy = cy;
    _hubRadius = hubRadius;
    _spokeShapes.Clear();
    _buttonRects.Clear();

    var accentColor = ParseColor(_config.AccentColor);
    var spokeColor = accentColor.HasValue
      ? Color.FromArgb(0x30, accentColor.Value.R, accentColor.Value.G, accentColor.Value.B)
      : (ParseColor(wc.SpokeColor) ?? Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF));
    _spokeBrush = new SolidColorBrush(spokeColor);
    _spokeThickness = wc.SpokeWidth;
    _spokeDash = wc.SpokeDash != null && wc.SpokeDash.Count > 0
      ? new DoubleCollection(wc.SpokeDash)
      : new DoubleCollection(new[] { 4.0, 3.0 });

    var hubBg = ParseColor(hc.Background) ?? Color.FromArgb(0xF0, 0x0D, 0x0D, 0x0F);
    var hubBorderColor = accentColor.HasValue
      ? Color.FromArgb(0x60, accentColor.Value.R, accentColor.Value.G, accentColor.Value.B)
      : (ParseColor(hc.BorderColor) ?? Color.FromArgb(0xFF, 0x2A, 0x2A, 0x2E));

    var hubBorder = new Border
    {
      Width = hubRadius * 2,
      Height = hubRadius * 2,
      CornerRadius = new CornerRadius(hubRadius),
      Background = new SolidColorBrush(hubBg),
      BorderBrush = new SolidColorBrush(hubBorderColor),
      BorderThickness = new Thickness(hc.BorderWidth),
      Effect = new DropShadowEffect { BlurRadius = 30, Opacity = 0.5, ShadowDepth = 0, Color = Colors.Black },
    };

    var hubStack = new StackPanel
    {
      HorizontalAlignment = HorizontalAlignment.Center,
      VerticalAlignment = VerticalAlignment.Center,
    };

    if (hc.ShowLogo)
    {
      var logoCanvas = new Canvas { Width = 36, Height = 36 };
      DrawLogo(logoCanvas);
      hubStack.Children.Add(logoCanvas);
    }

    if (hc.ShowEscLabel)
    {
      hubStack.Children.Add(new TextBlock
      {
        Text = "ESC",
        FontSize = 8.5,
        FontWeight = FontWeights.Medium,
        Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0x52, 0x52, 0x5B)),
        HorizontalAlignment = HorizontalAlignment.Center,
        Margin = new Thickness(0, 3, 0, 0),
      });
    }

    hubBorder.Child = hubStack;
    Canvas.SetLeft(hubBorder, cx - hubRadius);
    Canvas.SetTop(hubBorder, cy - hubRadius);
    WheelCanvas.Children.Add(hubBorder);

    var pencilSize = 24.0;
    var pencilBtn = new Border
    {
      Width = pencilSize, Height = pencilSize,
      CornerRadius = new CornerRadius(pencilSize / 2),
      Background = new SolidColorBrush(Color.FromArgb(0xE0, 0x18, 0x18, 0x1B)),
      BorderBrush = new SolidColorBrush(Color.FromArgb(0xFF, 0x3F, 0x3F, 0x46)),
      BorderThickness = new Thickness(1),
      Cursor = Cursors.Hand,
      Child = new TextBlock
      {
        Text = "\u270E",
        FontSize = 11,
        Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xA1, 0xA1, 0xAA)),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
      },
      ToolTip = "Edit layout",
    };
    Canvas.SetLeft(pencilBtn, cx + hubRadius - pencilSize + 4);
    Canvas.SetTop(pencilBtn, cy + hubRadius - pencilSize + 4);
    Panel.SetZIndex(pencilBtn, 100);
    pencilBtn.MouseLeftButtonDown += (_, ev) =>
    {
      ev.Handled = true;
      ToggleEditMode();
    };
    pencilBtn.MouseEnter += (_, _) =>
    {
      pencilBtn.Background = new SolidColorBrush(Color.FromArgb(0xFF, 0x27, 0x27, 0x2A));
      pencilBtn.BorderBrush = new SolidColorBrush(Colors.White);
    };
    pencilBtn.MouseLeave += (_, _) =>
    {
      pencilBtn.Background = new SolidColorBrush(Color.FromArgb(0xE0, 0x18, 0x18, 0x1B));
      pencilBtn.BorderBrush = new SolidColorBrush(Color.FromArgb(0xFF, 0x3F, 0x3F, 0x46));
    };
    WheelCanvas.Children.Add(pencilBtn);

    _elementToAction.Clear();

    for (var i = 0; i < count; i++)
    {
      var a = actions[i];
      var t = (a.Type ?? "run").Trim().ToLowerInvariant();
      var angle = (-Math.PI / 2.0) + (i * 2.0 * Math.PI / count);

      if (t == "volume" || t == "brightness")
      {
        var wW = wdg.Width;
        var wH = wdg.Height;
        double wx, wy;
        if (a.PosX.HasValue && a.PosY.HasValue)
        {
          wx = a.PosX.Value;
          wy = a.PosY.Value;
        }
        else
        {
          wx = cx + radius * Math.Cos(angle) - wW / 2.0;
          wy = cy + radius * Math.Sin(angle) - wH / 2.0;
        }

        var widget = BuildWidget(a, t);
        Canvas.SetLeft(widget, wx);
        Canvas.SetTop(widget, wy);
        WheelCanvas.Children.Add(widget);
        _elementToAction[widget] = i;
        _buttonRects.Add(new Rect(wx, wy, wW, wH));
      }
      else
      {
        var bW = a.Width ?? bc.Width;
        var bH = a.Height ?? bc.Height;
        double bx, by;
        if (a.PosX.HasValue && a.PosY.HasValue)
        {
          bx = a.PosX.Value;
          by = a.PosY.Value;
        }
        else
        {
          bx = cx + radius * Math.Cos(angle) - bW / 2.0;
          by = cy + radius * Math.Sin(angle) - bH / 2.0;
        }

        var btnBg = ParseColor(a.Color ?? bc.Background) ?? Color.FromArgb(0xE8, 0x12, 0x12, 0x14);
        var btnFg = ParseColor(bc.Foreground) ?? Color.FromArgb(0xFF, 0xA1, 0xA1, 0xAA);
        var btnBorder = accentColor.HasValue
          ? Color.FromArgb(0x40, accentColor.Value.R, accentColor.Value.G, accentColor.Value.B)
          : (ParseColor(bc.BorderColor) ?? Color.FromArgb(0xFF, 0x2A, 0x2A, 0x2E));

        var content = a.Icon != null ? $"{a.Icon}  {a.Label}" : a.Label;

        var btn = new Button
        {
          Content = content,
          Width = bW,
          Height = bH,
          FontSize = a.FontSize ?? bc.FontSize,
          FontWeight = FontWeights.Medium,
          FontFamily = new FontFamily(bc.FontFamily),
          Foreground = new SolidColorBrush(btnFg),
          Background = new SolidColorBrush(btnBg),
          BorderBrush = new SolidColorBrush(btnBorder),
          BorderThickness = new Thickness(1),
          Cursor = Cursors.Hand,
          Template = BuildBtnTemplate(bc.CornerRadius),
          Effect = new DropShadowEffect { BlurRadius = 16, Opacity = 0.4, ShadowDepth = 0, Color = Colors.Black },
        };

        var capturedAction = a;
        btn.Click += (_, _) =>
        {
          if (_editMode || _closing) return;
          _closing = true;
          SoundFx.PlayClick();
          PlayCloseAnimation(() => ActionChosen?.Invoke(this, capturedAction));
        };

        Canvas.SetLeft(btn, bx);
        Canvas.SetTop(btn, by);
        WheelCanvas.Children.Add(btn);
        _elementToAction[btn] = i;
        _buttonRects.Add(new Rect(bx, by, bW, bH));
      }
    }

    for (var i = 0; i < count; i++)
    {
      var a = actions[i];
      var t = (a.Type ?? "run").Trim().ToLowerInvariant();
      var angle = (-Math.PI / 2.0) + (i * 2.0 * Math.PI / count);
      var itemW = (t == "volume" || t == "brightness") ? wdg.Width : (a.Width ?? bc.Width);
      var itemH = (t == "volume" || t == "brightness") ? wdg.Height : (a.Height ?? bc.Height);

      double itemX, itemY;
      if (a.PosX.HasValue && a.PosY.HasValue)
      {
        itemX = a.PosX.Value;
        itemY = a.PosY.Value;
      }
      else
      {
        itemX = cx + radius * Math.Cos(angle) - itemW / 2.0;
        itemY = cy + radius * Math.Sin(angle) - itemH / 2.0;
      }

      var btnCenter = new Point(itemX + itemW / 2.0, itemY + itemH / 2.0);
      var dir = new Vector(btnCenter.X - cx, btnCenter.Y - cy);
      var len = dir.Length;
      var hubEdge = len > 0
        ? new Point(cx + dir.X / len * hubRadius, cy + dir.Y / len * hubRadius)
        : new Point(cx, cy - hubRadius);

      var spoke = BuildSpoke(i, hubEdge, btnCenter);
      _spokeShapes[i] = spoke;
      WheelCanvas.Children.Insert(0, spoke);
    }
  }

  private Border BuildWidget(ActionItem action, string widgetType)
  {
    var wdg = _config.Widget;
    var bc = _config.Button;
    var isVolume = widgetType == "volume";
    var icon = action.Icon ?? (isVolume ? "\uD83D\uDD0A" : "\u2600");
    var currentVal = isVolume ? VolumeControl.GetVolume() : BrightnessControl.GetBrightness();
    var isMuted = isVolume && VolumeControl.IsMuted();
    if (currentVal < 0) currentVal = 0;

    var supported = isVolume || BrightnessControl.IsSupported();
    var barW = wdg.BarWidth;
    var barColor = ParseColor(wdg.BarColor) ?? Color.FromArgb(0xFF, 0xA1, 0xA1, 0xAA);
    var barBgColor = ParseColor(wdg.BarBackground) ?? Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF);
    var accentColor = ParseColor(_config.AccentColor);
    var btnBg = ParseColor(action.Color ?? bc.Background) ?? Color.FromArgb(0xE8, 0x12, 0x12, 0x14);
    var btnBorderC = accentColor.HasValue
      ? Color.FromArgb(0x40, accentColor.Value.R, accentColor.Value.G, accentColor.Value.B)
      : (ParseColor(bc.BorderColor) ?? Color.FromArgb(0xFF, 0x2A, 0x2A, 0x2E));
    var hoverBg = ParseColor(bc.HoverBackground) ?? Color.FromArgb(0xFF, 0x1E, 0x1E, 0x22);
    var hoverBorderC = ParseColor(bc.HoverBorderColor) ?? Color.FromArgb(0xFF, 0x3F, 0x3F, 0x46);

    var valText = new TextBlock
    {
      Text = supported ? (isMuted ? "MUTE" : $"{currentVal}%") : "N/A",
      FontSize = 12, FontWeight = FontWeights.SemiBold, FontFamily = new FontFamily("Consolas"),
      Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xD4, 0xD4, 0xD8)),
      VerticalAlignment = VerticalAlignment.Center,
    };

    var barFill = new Border
    {
      Height = 4, CornerRadius = new CornerRadius(2),
      Background = new SolidColorBrush(barColor),
      HorizontalAlignment = HorizontalAlignment.Left,
      Width = supported ? (currentVal / 100.0) * barW : 0,
    };

    var barGrid = new Grid { Width = barW, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 0) };
    barGrid.Children.Add(new Border
    {
      Height = 4, CornerRadius = new CornerRadius(2),
      Background = new SolidColorBrush(barBgColor),
    });
    barGrid.Children.Add(barFill);

    var topRow = new StackPanel { Orientation = Orientation.Horizontal };
    topRow.Children.Add(new TextBlock
    {
      Text = icon, FontSize = 14, Margin = new Thickness(0, 0, 6, 0),
      VerticalAlignment = VerticalAlignment.Center,
    });
    topRow.Children.Add(new TextBlock
    {
      Text = action.Label, FontSize = 11, FontWeight = FontWeights.Medium,
      Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xA1, 0xA1, 0xAA)),
      VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0),
    });
    topRow.Children.Add(valText);

    var stack = new StackPanel { Margin = new Thickness(12, 8, 12, 8) };
    stack.Children.Add(topRow);
    stack.Children.Add(barGrid);

    var border = new Border
    {
      Width = wdg.Width, Height = wdg.Height,
      CornerRadius = new CornerRadius(bc.CornerRadius),
      Background = new SolidColorBrush(btnBg),
      BorderBrush = new SolidColorBrush(btnBorderC),
      BorderThickness = new Thickness(1),
      Cursor = Cursors.Hand,
      Child = stack,
      Effect = new DropShadowEffect { BlurRadius = 16, Opacity = 0.4, ShadowDepth = 0, Color = Colors.Black },
    };

    var volStep = wdg.VolumeStep;
    var briStep = wdg.BrightnessStep;

    if (supported)
    {
      border.MouseWheel += (_, args) =>
      {
        var delta = args.Delta > 0 ? (isVolume ? volStep : briStep) : (isVolume ? -volStep : -briStep);
        var cur = isVolume ? VolumeControl.GetVolume() : BrightnessControl.GetBrightness();
        if (cur < 0) cur = 0;
        var next = Math.Max(0, Math.Min(100, cur + delta));

        if (isVolume)
        {
          if (VolumeControl.IsMuted()) VolumeControl.ToggleMute();
          VolumeControl.SetVolume(next);
        }
        else
        {
          BrightnessControl.SetBrightness(next);
        }

        valText.Text = $"{next}%";
        barFill.Width = (next / 100.0) * barW;
        args.Handled = true;
      };

      border.MouseLeftButtonDown += (_, _) =>
      {
        if (isVolume)
        {
          VolumeControl.ToggleMute();
          var muted = VolumeControl.IsMuted();
          var vol = VolumeControl.GetVolume();
          valText.Text = muted ? "MUTE" : $"{vol}%";
          barFill.Width = muted ? 0 : (vol / 100.0) * barW;
        }
      };
    }

    border.MouseEnter += (_, _) =>
    {
      border.Background = new SolidColorBrush(hoverBg);
      border.BorderBrush = new SolidColorBrush(hoverBorderC);
    };
    border.MouseLeave += (_, _) =>
    {
      border.Background = new SolidColorBrush(btnBg);
      border.BorderBrush = new SolidColorBrush(btnBorderC);
    };

    return border;
  }

  // ====== EDIT MODE ======

  private readonly List<FrameworkElement> _editOverlays = new();
  private Border? _addButton;
  private Border? _editBanner;

  private void ToggleEditMode()
  {
    if (_editMode)
      ExitEditMode();
    else
      EnterEditMode();
  }

  private void EnterEditMode()
  {
    _editMode = true;
    Logger.Info("Entering edit mode");

    ShowEditBanner(true);

    foreach (var kv in _elementToAction)
    {
      var el = kv.Key;
      var idx = kv.Value;
      AddEditOverlay(el, idx);
    }

    ShowAddButton();
  }

  private void ExitEditMode()
  {
    _editMode = false;
    Logger.Info("Exiting edit mode, saving config");

    foreach (var ov in _editOverlays)
      WheelCanvas.Children.Remove(ov);
    _editOverlays.Clear();

    if (_addButton != null)
    {
      WheelCanvas.Children.Remove(_addButton);
      _addButton = null;
    }

    ShowEditBanner(false);
    SaveConfig();
  }

  private void ShowEditBanner(bool show)
  {
    if (show && _editBanner == null)
    {
      _editBanner = new Border
      {
        Background = new SolidColorBrush(Color.FromArgb(0xDD, 0x09, 0x09, 0x0B)),
        BorderBrush = new SolidColorBrush(Color.FromArgb(0xFF, 0x3F, 0x3F, 0x46)),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(14, 6, 14, 6),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Bottom,
        Margin = new Thickness(0, 0, 0, 32),
        Child = new TextBlock
        {
          Text = "EDIT MODE  \u2022  Drag to move \u2022 Corner to resize \u2022 Double-click to rename \u2022 Right-click to recolor \u2022 ESC to exit",
          FontSize = 11,
          Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xA1, 0xA1, 0xAA)),
          FontWeight = FontWeights.Medium,
        },
      };
      RootGrid.Children.Add(_editBanner);
      Grid.SetRow(_editBanner, 0);
      Panel.SetZIndex(_editBanner, 200);
    }
    else if (!show && _editBanner != null)
    {
      RootGrid.Children.Remove(_editBanner);
      _editBanner = null;
    }
  }

  private void AddEditOverlay(FrameworkElement target, int actionIdx)
  {
    var left = Canvas.GetLeft(target);
    var top = Canvas.GetTop(target);
    var w = target.Width;
    var h = target.Height;

    var overlay = new Border
    {
      Width = w, Height = h,
      Background = new SolidColorBrush(Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF)),
      BorderBrush = new SolidColorBrush(Color.FromArgb(0x60, 0x60, 0xA5, 0xFA)),
      BorderThickness = new Thickness(1.5),
      CornerRadius = new CornerRadius(10),
      Cursor = Cursors.SizeAll,
      IsHitTestVisible = true,
    };

    var deleteBtn = new Border
    {
      Width = 18, Height = 18,
      CornerRadius = new CornerRadius(9),
      Background = new SolidColorBrush(Color.FromArgb(0xE0, 0xEF, 0x44, 0x44)),
      HorizontalAlignment = HorizontalAlignment.Right,
      VerticalAlignment = VerticalAlignment.Top,
      Margin = new Thickness(0, -6, -6, 0),
      Cursor = Cursors.Hand,
      Child = new TextBlock
      {
        Text = "\u2715", FontSize = 10,
        Foreground = Brushes.White,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
      },
    };

    var resizeGrip = new Border
    {
      Width = 14, Height = 14,
      CornerRadius = new CornerRadius(2),
      Background = new SolidColorBrush(Color.FromArgb(0xC0, 0x60, 0xA5, 0xFA)),
      HorizontalAlignment = HorizontalAlignment.Right,
      VerticalAlignment = VerticalAlignment.Bottom,
      Margin = new Thickness(0, 0, -4, -4),
      Cursor = Cursors.SizeNWSE,
      Child = new TextBlock
      {
        Text = "\u2922", FontSize = 9,
        Foreground = Brushes.White,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
      },
    };

    var grid = new Grid { Width = w, Height = h };
    grid.Children.Add(overlay);
    grid.Children.Add(deleteBtn);
    grid.Children.Add(resizeGrip);

    Canvas.SetLeft(grid, left);
    Canvas.SetTop(grid, top);
    Panel.SetZIndex(grid, 50);

    var capturedIdx = actionIdx;
    var capturedTarget = target;

    deleteBtn.MouseLeftButtonDown += (_, ev) =>
    {
      ev.Handled = true;
      DeleteAction(capturedIdx);
    };

    bool resizing = false;
    double resizeStartX = 0, resizeStartY = 0, origW = 0, origH = 0;

    resizeGrip.MouseLeftButtonDown += (_, ev) =>
    {
      ev.Handled = true;
      resizing = true;
      resizeStartX = ev.GetPosition(WheelCanvas).X;
      resizeStartY = ev.GetPosition(WheelCanvas).Y;
      origW = grid.Width;
      origH = grid.Height;
      resizeGrip.CaptureMouse();
    };
    resizeGrip.MouseMove += (_, ev) =>
    {
      if (!resizing) return;
      var pos = ev.GetPosition(WheelCanvas);
      var newW = Math.Max(60, origW + (pos.X - resizeStartX));
      var newH = Math.Max(24, origH + (pos.Y - resizeStartY));
      grid.Width = newW;
      grid.Height = newH;
      capturedTarget.Width = newW;
      capturedTarget.Height = newH;
      overlay.Width = newW;
      overlay.Height = newH;
      var l = Canvas.GetLeft(grid);
      var t = Canvas.GetTop(grid);
      UpdateButtonRect(capturedIdx, new Rect(l, t, newW, newH));
      UpdateSpoke(capturedIdx, new Point(l + newW / 2, t + newH / 2));
    };
    resizeGrip.MouseLeftButtonUp += (_, ev) =>
    {
      if (!resizing) return;
      resizing = false;
      resizeGrip.ReleaseMouseCapture();
      var actions = _config.Actions;
      if (actions != null && capturedIdx < actions.Count)
      {
        actions[capturedIdx].Width = grid.Width;
        actions[capturedIdx].Height = grid.Height;
        SaveConfig();
      }
    };

    overlay.MouseLeftButtonDown += (_, ev) =>
    {
      if (resizing) return;
      ev.Handled = true;
      _dragTarget = grid;
      _dragStart = ev.GetPosition(WheelCanvas);
      _dragOrigLeft = Canvas.GetLeft(grid);
      _dragOrigTop = Canvas.GetTop(grid);
      grid.Tag = capturedIdx;
      overlay.CaptureMouse();
    };
    overlay.MouseMove += (_, ev) =>
    {
      if (_dragTarget != grid || resizing) return;
      var pos = ev.GetPosition(WheelCanvas);
      var newLeft = _dragOrigLeft + (pos.X - _dragStart.X);
      var newTop = _dragOrigTop + (pos.Y - _dragStart.Y);
      Canvas.SetLeft(grid, newLeft);
      Canvas.SetTop(grid, newTop);
      Canvas.SetLeft(capturedTarget, newLeft);
      Canvas.SetTop(capturedTarget, newTop);
      UpdateButtonRect(capturedIdx, new Rect(newLeft, newTop, grid.Width, grid.Height));
      UpdateSpoke(capturedIdx, new Point(newLeft + grid.Width / 2, newTop + grid.Height / 2));
    };
    overlay.MouseLeftButtonUp += (_, ev) =>
    {
      if (_dragTarget != grid) return;
      overlay.ReleaseMouseCapture();
      _dragTarget = null;
      var finalLeft = Canvas.GetLeft(grid);
      var finalTop = Canvas.GetTop(grid);
      var actions = _config.Actions;
      if (actions != null && capturedIdx < actions.Count)
      {
        actions[capturedIdx].PosX = finalLeft;
        actions[capturedIdx].PosY = finalTop;
        SaveConfig();
      }
    };

    overlay.MouseLeftButtonDown += (s, ev) =>
    {
      if (ev.ClickCount == 2)
      {
        ev.Handled = true;
        StartInlineRename(capturedTarget, capturedIdx);
      }
    };

    overlay.MouseRightButtonDown += (_, ev) =>
    {
      ev.Handled = true;
      ShowColorPicker(grid, capturedIdx);
    };

    WheelCanvas.Children.Add(grid);
    _editOverlays.Add(grid);
  }

  private void ShowAddButton()
  {
    var canvasW = WheelCanvas.Width;
    var canvasH = WheelCanvas.Height;

    _addButton = new Border
    {
      Width = 120, Height = 34,
      CornerRadius = new CornerRadius(8),
      Background = new SolidColorBrush(Color.FromArgb(0xE0, 0x16, 0x16, 0x1A)),
      BorderBrush = new SolidColorBrush(Color.FromArgb(0xFF, 0x3F, 0x3F, 0x46)),
      BorderThickness = new Thickness(1),
      Cursor = Cursors.Hand,
      Child = new TextBlock
      {
        Text = "+ Add Action",
        FontSize = 12,
        Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xA1, 0xA1, 0xAA)),
        FontWeight = FontWeights.Medium,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
      },
    };

    Canvas.SetLeft(_addButton, canvasW / 2 - 60);
    Canvas.SetTop(_addButton, canvasH - 50);
    Panel.SetZIndex(_addButton, 60);

    _addButton.MouseLeftButtonDown += (_, ev) =>
    {
      ev.Handled = true;
      AddNewAction();
    };
    _addButton.MouseEnter += (_, _) =>
    {
      _addButton.Background = new SolidColorBrush(Color.FromArgb(0xFF, 0x27, 0x27, 0x2A));
      _addButton.BorderBrush = new SolidColorBrush(Colors.White);
    };
    _addButton.MouseLeave += (_, _) =>
    {
      _addButton.Background = new SolidColorBrush(Color.FromArgb(0xE0, 0x16, 0x16, 0x1A));
      _addButton.BorderBrush = new SolidColorBrush(Color.FromArgb(0xFF, 0x3F, 0x3F, 0x46));
    };

    WheelCanvas.Children.Add(_addButton);
  }

  private void DeleteAction(int idx)
  {
    var actions = _config.Actions;
    if (actions == null || idx < 0 || idx >= actions.Count) return;
    Logger.Info($"Edit: delete action [{idx}] '{actions[idx].Label}'");
    actions.RemoveAt(idx);
    SaveConfig();
    RebuildInEditMode();
  }

  private void AddNewAction()
  {
    _config.Actions ??= new List<ActionItem>();
    _config.Actions.Add(new ActionItem { Label = "New Action", Type = "run", Command = "notepad.exe" });
    Logger.Info("Edit: added new action");
    SaveConfig();
    RebuildInEditMode();
  }

  private void RebuildInEditMode()
  {
    foreach (var ov in _editOverlays)
      WheelCanvas.Children.Remove(ov);
    _editOverlays.Clear();
    if (_addButton != null)
    {
      WheelCanvas.Children.Remove(_addButton);
      _addButton = null;
    }
    ShowEditBanner(false);

    WheelCanvas.Children.Clear();
    BuildWheel();

    _editMode = false;
    EnterEditMode();
  }

  private void StartInlineRename(FrameworkElement target, int actionIdx)
  {
    var actions = _config.Actions;
    if (actions == null || actionIdx >= actions.Count) return;

    var left = Canvas.GetLeft(target);
    var top = Canvas.GetTop(target);
    var w = target.Width;

    var tb = new TextBox
    {
      Text = actions[actionIdx].Label,
      Width = Math.Max(w, 120),
      Height = 28,
      FontSize = 12,
      FontWeight = FontWeights.Medium,
      Foreground = new SolidColorBrush(Colors.White),
      Background = new SolidColorBrush(Color.FromArgb(0xF0, 0x09, 0x09, 0x0B)),
      BorderBrush = new SolidColorBrush(Color.FromArgb(0xFF, 0x60, 0xA5, 0xFA)),
      BorderThickness = new Thickness(2),
      Padding = new Thickness(6, 2, 6, 2),
      CaretBrush = new SolidColorBrush(Colors.White),
      HorizontalContentAlignment = HorizontalAlignment.Center,
      VerticalContentAlignment = VerticalAlignment.Center,
      SelectionBrush = new SolidColorBrush(Color.FromArgb(0x60, 0x60, 0xA5, 0xFA)),
    };

    Canvas.SetLeft(tb, left);
    Canvas.SetTop(tb, top - 32);
    Panel.SetZIndex(tb, 150);
    WheelCanvas.Children.Add(tb);
    _editOverlays.Add(tb);
    tb.Focus();
    tb.SelectAll();

    var committed = false;
    void Commit()
    {
      if (committed) return;
      committed = true;
      var newLabel = tb.Text.Trim();
      if (!string.IsNullOrWhiteSpace(newLabel) && actions.Count > actionIdx)
      {
        actions[actionIdx].Label = newLabel;
        SaveConfig();
        Logger.Info($"Edit: renamed [{actionIdx}] to '{newLabel}'");
      }
      WheelCanvas.Children.Remove(tb);
      _editOverlays.Remove(tb);
      RebuildInEditMode();
    }

    tb.KeyDown += (_, ev) =>
    {
      if (ev.Key == Key.Enter) { ev.Handled = true; Commit(); }
      if (ev.Key == Key.Escape) { ev.Handled = true; WheelCanvas.Children.Remove(tb); _editOverlays.Remove(tb); }
    };
    tb.LostFocus += (_, _) => Commit();
  }

  private void ShowColorPicker(FrameworkElement anchor, int actionIdx)
  {
    var left = Canvas.GetLeft(anchor);
    var top = Canvas.GetTop(anchor);

    var colors = new[]
    {
      "#E8121214", "#27272A", "#3F3F46", "#71717A",
      "#A1A1AA", "#EF4444", "#F97316", "#FBBF24",
      "#34D399", "#60A5FA", "#818CF8", "#F472B6",
    };

    var wrap = new WrapPanel { Width = 120 };
    foreach (var hex in colors)
    {
      var capturedHex = hex;
      var swatch = new Border
      {
        Width = 22, Height = 22,
        CornerRadius = new CornerRadius(4),
        Background = new SolidColorBrush(ParseColor(hex) ?? Colors.Gray),
        BorderBrush = new SolidColorBrush(Color.FromArgb(0x60, 0xFF, 0xFF, 0xFF)),
        BorderThickness = new Thickness(1),
        Margin = new Thickness(2),
        Cursor = Cursors.Hand,
      };
      swatch.MouseLeftButtonDown += (_, ev) =>
      {
        ev.Handled = true;
        var actions = _config.Actions;
        if (actions != null && actionIdx < actions.Count)
        {
          actions[actionIdx].Color = capturedHex;
          SaveConfig();
          Logger.Info($"Edit: recolor [{actionIdx}] to {capturedHex}");
        }
        CloseColorPicker();
        RebuildInEditMode();
      };
      swatch.MouseEnter += (_, _) => swatch.BorderBrush = new SolidColorBrush(Colors.White);
      swatch.MouseLeave += (_, _) => swatch.BorderBrush = new SolidColorBrush(Color.FromArgb(0x60, 0xFF, 0xFF, 0xFF));
      wrap.Children.Add(swatch);
    }

    var popup = new Border
    {
      Background = new SolidColorBrush(Color.FromArgb(0xF0, 0x0D, 0x0D, 0x0F)),
      BorderBrush = new SolidColorBrush(Color.FromArgb(0xFF, 0x3F, 0x3F, 0x46)),
      BorderThickness = new Thickness(1),
      CornerRadius = new CornerRadius(8),
      Padding = new Thickness(6),
      Child = wrap,
      Tag = "colorpicker",
    };

    Canvas.SetLeft(popup, left + anchor.Width + 8);
    Canvas.SetTop(popup, top);
    Panel.SetZIndex(popup, 160);
    WheelCanvas.Children.Add(popup);
    _editOverlays.Add(popup);
  }

  private void CloseColorPicker()
  {
    var pickers = _editOverlays.Where(e => e is Border b && b.Tag as string == "colorpicker").ToList();
    foreach (var p in pickers)
    {
      WheelCanvas.Children.Remove(p);
      _editOverlays.Remove(p);
    }
  }

  private void SaveConfig()
  {
    try { _config.Save(_configPath); }
    catch (Exception ex) { Logger.Error("WheelWindow SaveConfig failed", ex); }
  }

  // ====== SPOKE ROUTING ======

  private Shape BuildSpoke(int idx, Point from, Point to)
  {
    var otherRects = new List<Rect>();
    for (var j = 0; j < _buttonRects.Count; j++)
    {
      if (j == idx) continue;
      otherRects.Add(Rect.Inflate(_buttonRects[j], 8, 8));
    }

    var waypoints = new List<Point>();
    var current = from;

    foreach (var rect in otherRects)
    {
      if (SegmentIntersectsRect(current, to, rect))
      {
        var detour = FindDetourPoint(current, to, rect);
        waypoints.Add(detour);
        current = detour;
      }
    }

    if (waypoints.Count == 0)
    {
      return new Line
      {
        X1 = from.X, Y1 = from.Y,
        X2 = to.X, Y2 = to.Y,
        Stroke = _spokeBrush,
        StrokeThickness = _spokeThickness,
        StrokeDashArray = _spokeDash,
      };
    }

    var points = new PointCollection { from };
    foreach (var wp in waypoints) points.Add(wp);
    points.Add(to);

    return new Polyline
    {
      Points = points,
      Stroke = _spokeBrush,
      StrokeThickness = _spokeThickness,
      StrokeDashArray = _spokeDash,
      StrokeLineJoin = PenLineJoin.Round,
    };
  }

  private void UpdateSpoke(int idx, Point buttonCenter)
  {
    var dir = new Vector(buttonCenter.X - _cx, buttonCenter.Y - _cy);
    var len = dir.Length;
    var hubEdge = len > 0
      ? new Point(_cx + dir.X / len * _hubRadius, _cy + dir.Y / len * _hubRadius)
      : new Point(_cx, _cy - _hubRadius);

    if (_spokeShapes.TryGetValue(idx, out var oldSpoke))
      WheelCanvas.Children.Remove(oldSpoke);

    var newSpoke = BuildSpoke(idx, hubEdge, buttonCenter);
    _spokeShapes[idx] = newSpoke;
    WheelCanvas.Children.Insert(0, newSpoke);
  }

  private void UpdateButtonRect(int idx, Rect newRect)
  {
    if (idx >= 0 && idx < _buttonRects.Count)
      _buttonRects[idx] = newRect;
  }

  private static bool SegmentIntersectsRect(Point p1, Point p2, Rect r)
  {
    if (r.Contains(p1) || r.Contains(p2)) return true;

    var tl = r.TopLeft;
    var tr = r.TopRight;
    var bl = r.BottomLeft;
    var br = r.BottomRight;

    return SegmentsIntersect(p1, p2, tl, tr)
        || SegmentsIntersect(p1, p2, tr, br)
        || SegmentsIntersect(p1, p2, br, bl)
        || SegmentsIntersect(p1, p2, bl, tl);
  }

  private static bool SegmentsIntersect(Point a1, Point a2, Point b1, Point b2)
  {
    var d1 = Cross(b2 - b1, a1 - b1);
    var d2 = Cross(b2 - b1, a2 - b1);
    if (d1 * d2 > 0) return false;

    var d3 = Cross(a2 - a1, b1 - a1);
    var d4 = Cross(a2 - a1, b2 - a1);
    if (d3 * d4 > 0) return false;

    return true;
  }

  private static double Cross(Vector a, Vector b) => a.X * b.Y - a.Y * b.X;

  private static Point FindDetourPoint(Point from, Point to, Rect obstacle)
  {
    var mid = new Point((from.X + to.X) / 2, (from.Y + to.Y) / 2);
    var corners = new[]
    {
      obstacle.TopLeft, obstacle.TopRight,
      obstacle.BottomLeft, obstacle.BottomRight,
    };

    var best = corners[0];
    var bestDist = double.MaxValue;

    foreach (var c in corners)
    {
      if (SegmentIntersectsRect(from, c, Rect.Inflate(obstacle, -2, -2)))
        continue;

      var dist = (c - mid).Length;
      if (dist < bestDist)
      {
        bestDist = dist;
        best = c;
      }
    }

    if (bestDist == double.MaxValue)
    {
      foreach (var c in corners)
      {
        var dist = (c - mid).Length;
        if (dist < bestDist)
        {
          bestDist = dist;
          best = c;
        }
      }
    }

    return best;
  }

  // ====== DRAWING HELPERS ======

  private static void DrawLogo(Canvas c)
  {
    var cx = 18.0;
    var cy = 18.0;
    var spokes = 6;
    var innerR = 5.0;
    var outerR = 15.0;
    var dotR = 2.0;
    var strokeBrush = new SolidColorBrush(Color.FromArgb(0xCC, 0xE4, 0xE4, 0xE7));

    var centerDot = new Ellipse { Width = 4, Height = 4, Fill = strokeBrush };
    Canvas.SetLeft(centerDot, cx - 2);
    Canvas.SetTop(centerDot, cy - 2);
    c.Children.Add(centerDot);

    for (var i = 0; i < spokes; i++)
    {
      var angle = (-Math.PI / 2.0) + (i * 2.0 * Math.PI / spokes);
      c.Children.Add(new Line
      {
        X1 = cx + innerR * Math.Cos(angle), Y1 = cy + innerR * Math.Sin(angle),
        X2 = cx + outerR * Math.Cos(angle), Y2 = cy + outerR * Math.Sin(angle),
        Stroke = strokeBrush, StrokeThickness = 1.5,
        StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
      });

      var dot = new Ellipse { Width = dotR * 2, Height = dotR * 2, Fill = strokeBrush };
      Canvas.SetLeft(dot, cx + outerR * Math.Cos(angle) - dotR);
      Canvas.SetTop(dot, cy + outerR * Math.Sin(angle) - dotR);
      c.Children.Add(dot);
    }
  }

  private ControlTemplate BuildBtnTemplate(double cornerRadius)
  {
    var bc = _config.Button;
    var accent = ParseColor(_config.AccentColor);
    var tmpl = new ControlTemplate(typeof(Button));

    var border = new FrameworkElementFactory(typeof(Border), "bd");
    border.SetValue(Border.CornerRadiusProperty, new CornerRadius(cornerRadius));
    border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
    border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
    border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));

    var cp = new FrameworkElementFactory(typeof(ContentPresenter));
    cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
    cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
    cp.SetValue(FrameworkElement.MarginProperty, new Thickness(14, 0, 14, 0));

    border.AppendChild(cp);
    tmpl.VisualTree = border;

    var hoverBg = ParseColor(bc.HoverBackground) ?? Color.FromArgb(0xFF, 0x1E, 0x1E, 0x22);
    var hoverFg = ParseColor(bc.HoverForeground) ?? Color.FromArgb(0xFF, 0xFA, 0xFA, 0xFA);
    var hoverBc = accent.HasValue
      ? Color.FromArgb(0xCC, accent.Value.R, accent.Value.G, accent.Value.B)
      : (ParseColor(bc.HoverBorderColor) ?? Color.FromArgb(0xFF, 0x3F, 0x3F, 0x46));
    var pressBg = ParseColor(bc.PressBackground) ?? Color.FromArgb(0xFF, 0x28, 0x28, 0x2E);

    var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
    hover.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(hoverBg)));
    hover.Setters.Add(new Setter(Control.ForegroundProperty, new SolidColorBrush(hoverFg)));
    hover.Setters.Add(new Setter(Control.BorderBrushProperty, new SolidColorBrush(hoverBc)));
    tmpl.Triggers.Add(hover);

    var press = new Trigger { Property = Button.IsPressedProperty, Value = true };
    press.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(pressBg)));
    tmpl.Triggers.Add(press);

    return tmpl;
  }

  // ====== ANIMATIONS ======

  private double AnimSpeedMultiplier()
  {
    var ov = _config.Overlay;
    return (ov.AnimSpeed ?? "Normal") switch
    {
      "Fast" => 0.6,
      "Slow" => 1.6,
      _ => 1.0,
    };
  }

  private void PlayOpenAnimation()
  {
    var ov = _config.Overlay;
    var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
    var sp = AnimSpeedMultiplier();
    var baseMs = ov.OpenDurationMs ?? 260;
    var dur180 = new Duration(TimeSpan.FromMilliseconds(Math.Max(1, (int)(180 * sp))));
    var dur260 = new Duration(TimeSpan.FromMilliseconds(Math.Max(1, (int)(baseMs * sp))));
    var dur320 = new Duration(TimeSpan.FromMilliseconds(Math.Max(1, (int)(320 * sp))));

    BgImage.BeginAnimation(OpacityProperty,
      new DoubleAnimation(0, 1, dur180) { EasingFunction = ease });
    BgBlur.BeginAnimation(BlurEffect.RadiusProperty,
      new DoubleAnimation(0, ov.BlurRadius, dur320) { EasingFunction = ease });
    Scrim.BeginAnimation(OpacityProperty,
      new DoubleAnimation(0, ov.ScrimOpacity / 100.0, dur260) { EasingFunction = ease });
    WheelCanvas.BeginAnimation(OpacityProperty,
      new DoubleAnimation(0, 1, dur260) { EasingFunction = ease });
    WheelScale.BeginAnimation(ScaleTransform.ScaleXProperty,
      new DoubleAnimation(0.85, 1, dur320) { EasingFunction = ease });
    WheelScale.BeginAnimation(ScaleTransform.ScaleYProperty,
      new DoubleAnimation(0.85, 1, dur320) { EasingFunction = ease });

    if (NowPlayingBar.Visibility == Visibility.Visible)
      NowPlayingBar.BeginAnimation(OpacityProperty,
        new DoubleAnimation(0, 1, dur260) { EasingFunction = ease });
  }

  private void PlayCloseAnimation(Action onComplete)
  {
    StopMediaTimer();
    var ov = _config.Overlay;
    var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
    var sp = AnimSpeedMultiplier();
    var baseMs = ov.CloseDurationMs ?? 150;
    var dur100 = new Duration(TimeSpan.FromMilliseconds(Math.Max(1, (int)(100 * sp))));
    var dur150 = new Duration(TimeSpan.FromMilliseconds(Math.Max(1, (int)(baseMs * sp))));

    BgImage.BeginAnimation(OpacityProperty,
      new DoubleAnimation(1, 0, dur150) { EasingFunction = ease });
    Scrim.BeginAnimation(OpacityProperty,
      new DoubleAnimation(ov.ScrimOpacity / 100.0, 0, dur150) { EasingFunction = ease });
    WheelCanvas.BeginAnimation(OpacityProperty,
      new DoubleAnimation(1, 0, dur100) { EasingFunction = ease });

    if (NowPlayingBar.Visibility == Visibility.Visible)
      NowPlayingBar.BeginAnimation(OpacityProperty,
        new DoubleAnimation(1, 0, dur100) { EasingFunction = ease });

    var scaleAnim = new DoubleAnimation(1, 0.9, dur150) { EasingFunction = ease };
    scaleAnim.Completed += (_, _) => onComplete();

    WheelScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
    WheelScale.BeginAnimation(ScaleTransform.ScaleYProperty,
      new DoubleAnimation(1, 0.9, dur150) { EasingFunction = ease });
  }

  // ====== COLOR UTIL ======

  internal static Color? ParseColor(string? hex)
  {
    if (string.IsNullOrWhiteSpace(hex)) return null;
    try
    {
      var obj = ColorConverter.ConvertFromString(hex);
      if (obj is Color c) return c;
    }
    catch { }
    return null;
  }
}
