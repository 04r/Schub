using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VisualBlendPro;

public sealed class AppConfig
{
  [JsonPropertyName("hotkey")]
  public HotkeyConfig Hotkey { get; set; } = new();

  [JsonPropertyName("wheel")]
  public WheelConfig Wheel { get; set; } = new();

  [JsonPropertyName("hub")]
  public HubConfig Hub { get; set; } = new();

  [JsonPropertyName("button")]
  public ButtonConfig Button { get; set; } = new();

  [JsonPropertyName("widget")]
  public WidgetConfig Widget { get; set; } = new();

  [JsonPropertyName("mediaBar")]
  public MediaBarConfig MediaBar { get; set; } = new();

  [JsonPropertyName("overlay")]
  public OverlayConfig Overlay { get; set; } = new();

  [JsonPropertyName("soundConfig")]
  public SoundCfg SoundConfig { get; set; } = new();

  [JsonPropertyName("accentColor")]
  public string AccentColor { get; set; } = "#A1A1AA";

  [JsonPropertyName("actions")]
  public List<ActionItem> Actions { get; set; } = new();

  // Backward-compat top-level aliases (overlay/sound). Resolved after load.
  [JsonPropertyName("sound")]
  public bool? Sound { get; set; }

  [JsonPropertyName("soundStyle")]
  public string? SoundStyle { get; set; }

  [JsonPropertyName("blurRadius")]
  public int? BlurRadius { get; set; }

  [JsonPropertyName("scrimOpacity")]
  public int? ScrimOpacity { get; set; }

  [JsonPropertyName("animSpeed")]
  public string? AnimSpeed { get; set; }

  public void ResolveBackwardCompat()
  {
    if (BlurRadius.HasValue && Overlay.BlurRadius == 32)
      Overlay.BlurRadius = BlurRadius.Value;
    if (ScrimOpacity.HasValue && Overlay.ScrimOpacity == 65)
      Overlay.ScrimOpacity = ScrimOpacity.Value;
    if (AnimSpeed != null && Overlay.AnimSpeed == "Normal")
      Overlay.AnimSpeed = AnimSpeed;
    if (Sound.HasValue && SoundConfig.Enabled)
      SoundConfig.Enabled = Sound.Value;
    if (SoundStyle != null && SoundConfig.Style == "Soft")
      SoundConfig.Style = SoundStyle;
  }

  public static AppConfig LoadOrDefault(string path)
  {
    try
    {
      if (!File.Exists(path)) return CreateDefault();
      var json = File.ReadAllText(path);
      var cfg = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
      if (cfg == null) return CreateDefault();
      cfg.ResolveBackwardCompat();
      return cfg;
    }
    catch
    {
      return CreateDefault();
    }
  }

  public void Save(string path)
  {
    var json = JsonSerializer.Serialize(this, WriteOptions);
    File.WriteAllText(path, json);
  }

  public static readonly JsonSerializerOptions JsonOptions = new()
  {
    PropertyNameCaseInsensitive = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
  };

  public static readonly JsonSerializerOptions WriteOptions = new()
  {
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
  };

  private static AppConfig CreateDefault() =>
    new()
    {
      Actions = new List<ActionItem>
      {
        new ActionItem { Label = "Open Notepad", Type = "run", Command = "notepad.exe" },
        new ActionItem { Label = "Screenshot (Snip)", Type = "uri", Command = "ms-screenclip:" },
        new ActionItem { Label = "Shutdown PC", Type = "shutdown", Command = "poweroff" },
      },
    };

  public static Dictionary<string, List<ActionItem>> Presets { get; } = new()
  {
    ["Gaming"] = new List<ActionItem>
    {
      new() { Label = "Screenshot", Type = "uri", Command = "ms-screenclip:" },
      new() { Label = "Game Bar", Type = "uri", Command = "ms-gamebar:" },
      new() { Label = "Task Manager", Type = "run", Command = "taskmgr.exe" },
      new() { Label = "Discord", Type = "run", Command = "%LOCALAPPDATA%\\Discord\\Update.exe --processStart Discord.exe" },
      new() { Label = "Shutdown PC", Type = "shutdown", Command = "poweroff" },
      new() { Label = "Restart PC", Type = "shutdown", Command = "restart" },
    },
    ["Productivity"] = new List<ActionItem>
    {
      new() { Label = "Notepad", Type = "run", Command = "notepad.exe" },
      new() { Label = "Calculator", Type = "run", Command = "calc.exe" },
      new() { Label = "Explorer", Type = "run", Command = "explorer.exe" },
      new() { Label = "Screenshot", Type = "uri", Command = "ms-screenclip:" },
      new() { Label = "Settings", Type = "uri", Command = "ms-settings:" },
      new() { Label = "Shutdown PC", Type = "shutdown", Command = "poweroff" },
    },
    ["Media"] = new List<ActionItem>
    {
      new() { Label = "Spotify", Type = "uri", Command = "spotify:" },
      new() { Label = "YouTube", Type = "uri", Command = "https://youtube.com" },
      new() { Label = "Volume", Type = "volume", Command = "" },
      new() { Label = "Brightness", Type = "brightness", Command = "" },
      new() { Label = "Screenshot", Type = "uri", Command = "ms-screenclip:" },
      new() { Label = "Sound Settings", Type = "uri", Command = "ms-settings:sound" },
    },
    ["Developer"] = new List<ActionItem>
    {
      new() { Label = "Terminal", Type = "run", Command = "wt.exe" },
      new() { Label = "VS Code", Type = "run", Command = "code" },
      new() { Label = "Task Manager", Type = "run", Command = "taskmgr.exe" },
      new() { Label = "Explorer", Type = "run", Command = "explorer.exe" },
      new() { Label = "Screenshot", Type = "uri", Command = "ms-screenclip:" },
      new() { Label = "Restart PC", Type = "shutdown", Command = "restart" },
    },
  };
}

public sealed class HotkeyConfig
{
  [JsonPropertyName("modifiers")]
  public List<string> Modifiers { get; set; } = new() { "Ctrl" };

  [JsonPropertyName("key")]
  public string Key { get; set; } = "OemSemicolon";
}

public sealed class WheelConfig
{
  [JsonPropertyName("size")]
  public int Size { get; set; } = 420;

  [JsonPropertyName("radius")]
  public int Radius { get; set; } = 170;

  [JsonPropertyName("maxActions")]
  public int MaxActions { get; set; } = 12;

  [JsonPropertyName("spokeColor")]
  public string SpokeColor { get; set; } = "#FFFFFF30";

  [JsonPropertyName("spokeWidth")]
  public double SpokeWidth { get; set; } = 1;

  [JsonPropertyName("spokeDash")]
  public List<double>? SpokeDash { get; set; } = new() { 4, 3 };

  [JsonPropertyName("title")]
  public string Title { get; set; } = "VisualBlend Pro";
}

public sealed class HubConfig
{
  [JsonPropertyName("radius")]
  public int Radius { get; set; } = 44;

  [JsonPropertyName("background")]
  public string Background { get; set; } = "#F00D0D0F";

  [JsonPropertyName("borderColor")]
  public string BorderColor { get; set; } = "#2A2A2E";

  [JsonPropertyName("borderWidth")]
  public double BorderWidth { get; set; } = 1.5;

  [JsonPropertyName("showLogo")]
  public bool ShowLogo { get; set; } = true;

  [JsonPropertyName("showEscLabel")]
  public bool ShowEscLabel { get; set; } = true;
}

public sealed class ButtonConfig
{
  [JsonPropertyName("width")]
  public double Width { get; set; } = 150;

  [JsonPropertyName("height")]
  public double Height { get; set; } = 38;

  [JsonPropertyName("fontSize")]
  public double FontSize { get; set; } = 12;

  [JsonPropertyName("fontFamily")]
  public string FontFamily { get; set; } = "Segoe UI";

  [JsonPropertyName("background")]
  public string Background { get; set; } = "#E8121214";

  [JsonPropertyName("foreground")]
  public string Foreground { get; set; } = "#A1A1AA";

  [JsonPropertyName("borderColor")]
  public string BorderColor { get; set; } = "#2A2A2E";

  [JsonPropertyName("cornerRadius")]
  public double CornerRadius { get; set; } = 10;

  [JsonPropertyName("hoverBackground")]
  public string HoverBackground { get; set; } = "#1E1E22";

  [JsonPropertyName("hoverForeground")]
  public string HoverForeground { get; set; } = "#FAFAFA";

  [JsonPropertyName("hoverBorderColor")]
  public string HoverBorderColor { get; set; } = "#3F3F46";

  [JsonPropertyName("pressBackground")]
  public string PressBackground { get; set; } = "#28282E";
}

public sealed class WidgetConfig
{
  [JsonPropertyName("width")]
  public double Width { get; set; } = 170;

  [JsonPropertyName("height")]
  public double Height { get; set; } = 52;

  [JsonPropertyName("barWidth")]
  public double BarWidth { get; set; } = 140;

  [JsonPropertyName("barColor")]
  public string BarColor { get; set; } = "#A1A1AA";

  [JsonPropertyName("barBackground")]
  public string BarBackground { get; set; } = "#FFFFFF30";

  [JsonPropertyName("volumeStep")]
  public int VolumeStep { get; set; } = 2;

  [JsonPropertyName("brightnessStep")]
  public int BrightnessStep { get; set; } = 5;
}

public sealed class MediaBarConfig
{
  [JsonPropertyName("enabled")]
  public bool Enabled { get; set; } = true;

  [JsonPropertyName("position")]
  public string Position { get; set; } = "top";

  [JsonPropertyName("marginX")]
  public int MarginX { get; set; } = 0;

  [JsonPropertyName("marginY")]
  public int MarginY { get; set; } = 32;

  [JsonPropertyName("background")]
  public string Background { get; set; } = "#E8101012";

  [JsonPropertyName("borderColor")]
  public string BorderColor { get; set; } = "#2A2A2E";

  [JsonPropertyName("cornerRadius")]
  public double CornerRadius { get; set; } = 12;

  [JsonPropertyName("titleFontSize")]
  public double TitleFontSize { get; set; } = 12;

  [JsonPropertyName("artistFontSize")]
  public double ArtistFontSize { get; set; } = 10;

  [JsonPropertyName("showArtist")]
  public bool ShowArtist { get; set; } = true;

  [JsonPropertyName("showTime")]
  public bool ShowTime { get; set; } = true;

  [JsonPropertyName("showPlayPause")]
  public bool ShowPlayPause { get; set; } = true;

  [JsonPropertyName("maxWidth")]
  public int MaxWidth { get; set; } = 400;

  [JsonPropertyName("titleColor")]
  public string TitleColor { get; set; } = "#D4D4D8";

  [JsonPropertyName("artistColor")]
  public string ArtistColor { get; set; } = "#52525B";

  [JsonPropertyName("timeColor")]
  public string TimeColor { get; set; } = "#52525B";
}

public sealed class OverlayConfig
{
  [JsonPropertyName("blurRadius")]
  public int BlurRadius { get; set; } = 32;

  [JsonPropertyName("scrimOpacity")]
  public int ScrimOpacity { get; set; } = 65;

  [JsonPropertyName("scrimColor")]
  public string ScrimColor { get; set; } = "#000000";

  [JsonPropertyName("animSpeed")]
  public string AnimSpeed { get; set; } = "Normal";

  [JsonPropertyName("openDurationMs")]
  public int? OpenDurationMs { get; set; }

  [JsonPropertyName("closeDurationMs")]
  public int? CloseDurationMs { get; set; }
}

public sealed class SoundCfg
{
  [JsonPropertyName("enabled")]
  public bool Enabled { get; set; } = true;

  [JsonPropertyName("style")]
  public string Style { get; set; } = "Soft";
}

public sealed class ActionItem
{
  [JsonPropertyName("label")]
  public string Label { get; set; } = "";

  [JsonPropertyName("type")]
  public string Type { get; set; } = "run";

  [JsonPropertyName("command")]
  public string Command { get; set; } = "";

  [JsonPropertyName("icon")]
  public string? Icon { get; set; }

  [JsonPropertyName("color")]
  public string? Color { get; set; }

  [JsonPropertyName("width")]
  public double? Width { get; set; }

  [JsonPropertyName("height")]
  public double? Height { get; set; }

  [JsonPropertyName("fontSize")]
  public double? FontSize { get; set; }

  [JsonPropertyName("posX")]
  public double? PosX { get; set; }

  [JsonPropertyName("posY")]
  public double? PosY { get; set; }
}
