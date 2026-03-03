using System;
using System.IO;
using System.Media;

namespace VisualBlendPro;

internal static class SoundFx
{
  public static bool Enabled { get; set; } = true;

  public static string Style
  {
    get => _style;
    set
    {
      _style = value;
      RebuildSounds();
    }
  }

  public static readonly string[] AvailableStyles = new[] { "Soft", "Click", "Retro", "Minimal", "Custom" };

  private static string _style = "Soft";
  private static byte[]? _openWav;
  private static byte[]? _closeWav;
  private static byte[]? _clickWav;

  private static SoundPlayer? _openPlayer;
  private static SoundPlayer? _closePlayer;
  private static SoundPlayer? _clickPlayer;

  private static string SoundsDir => Path.Combine(AppContext.BaseDirectory, "sounds");

  static SoundFx()
  {
    RebuildSounds();
  }

  internal static void RebuildSounds()
  {
    try
    {
      if (_style == "Custom")
      {
        LoadCustomSounds();
      }
      else
      {
        switch (_style)
        {
          case "Click":
            _openWav = BuildWav(new ToneSegment[] { new(1200, 0.12, 12), new(1600, 0.10, 10) });
            _closeWav = BuildWav(new ToneSegment[] { new(1400, 0.10, 10), new(900, 0.08, 12) });
            _clickWav = BuildWav(new ToneSegment[] { new(1800, 0.14, 8) });
            break;
          case "Retro":
            _openWav = BuildWav(new ToneSegment[] { new(440, 0.20, 40), new(660, 0.18, 40), new(880, 0.15, 50) });
            _closeWav = BuildWav(new ToneSegment[] { new(880, 0.18, 35), new(440, 0.12, 45) });
            _clickWav = BuildWav(new ToneSegment[] { new(520, 0.20, 25) });
            break;
          case "Minimal":
            _openWav = BuildWav(new ToneSegment[] { new(800, 0.08, 20) });
            _closeWav = BuildWav(new ToneSegment[] { new(600, 0.06, 18) });
            _clickWav = BuildWav(new ToneSegment[] { new(1000, 0.07, 10) });
            break;
          default:
            _openWav = BuildWav(new ToneSegment[] { new(660, 0.25, 30), new(880, 0.20, 35) });
            _closeWav = BuildWav(new ToneSegment[] { new(780, 0.20, 28), new(520, 0.15, 30) });
            _clickWav = BuildWav(new ToneSegment[] { new(1100, 0.18, 18) });
            break;
        }
      }

      CachePlayers();
    }
    catch { }
  }

  private static void CachePlayers()
  {
    _openPlayer?.Dispose();
    _closePlayer?.Dispose();
    _clickPlayer?.Dispose();
    _openPlayer = PreloadPlayer(_openWav);
    _closePlayer = PreloadPlayer(_closeWav);
    _clickPlayer = PreloadPlayer(_clickWav);
  }

  private static SoundPlayer? PreloadPlayer(byte[]? wav)
  {
    if (wav == null) return null;
    try
    {
      var player = new SoundPlayer(new MemoryStream(wav));
      player.Load();
      return player;
    }
    catch { return null; }
  }

  private static void LoadCustomSounds()
  {
    _openWav = TryLoadFile(Path.Combine(SoundsDir, "open.wav"));
    _closeWav = TryLoadFile(Path.Combine(SoundsDir, "close.wav"));
    _clickWav = TryLoadFile(Path.Combine(SoundsDir, "click.wav"));

    if (_openWav == null && _closeWav == null && _clickWav == null)
    {
      Logger.Info("No custom sounds found in sounds/ folder, falling back to Soft");
      _style = "Soft";
      RebuildSounds();
    }
  }

  private static byte[]? TryLoadFile(string path)
  {
    try
    {
      if (File.Exists(path))
        return File.ReadAllBytes(path);
    }
    catch (Exception ex)
    {
      Logger.Error($"Failed to load custom sound: {path}", ex);
    }
    return null;
  }

  public static void PlayOpen() => PlayCached(_openPlayer);
  public static void PlayClose() => PlayCached(_closePlayer);
  public static void PlayClick() => PlayCached(_clickPlayer);

  private static void PlayCached(SoundPlayer? player)
  {
    if (player is null || !Enabled) return;
    try { player.Play(); } catch { }
  }

  public static void EnsureSoundsDir()
  {
    try
    {
      if (!Directory.Exists(SoundsDir))
        Directory.CreateDirectory(SoundsDir);
    }
    catch { }
  }

  public static void CopyCustomSound(string sourceFile, string targetName)
  {
    try
    {
      EnsureSoundsDir();
      var targetPath = Path.Combine(SoundsDir, targetName);
      var ext = Path.GetExtension(sourceFile).ToLowerInvariant();

      if (ext == ".wav")
        File.Copy(sourceFile, targetPath, overwrite: true);
      else
        ConvertToWav(sourceFile, targetPath);

      if (_style == "Custom")
        RebuildSounds();
    }
    catch (Exception ex)
    {
      Logger.Error($"CopyCustomSound failed: {sourceFile} -> {targetName}", ex);
    }
  }

  private static void ConvertToWav(string source, string destWav)
  {
    using var reader = new NAudio.Wave.AudioFileReader(source);
    NAudio.Wave.WaveFileWriter.CreateWaveFile16(destWav, reader);
  }

  public static bool HasCustomSound(string name) =>
    File.Exists(Path.Combine(SoundsDir, name));

  public static void PreviewSound(string which)
  {
    var player = which switch
    {
      "open" => _openPlayer,
      "close" => _closePlayer,
      "click" => _clickPlayer,
      _ => null
    };
    PlayCached(player);
  }

  private record struct ToneSegment(double FreqHz, double Volume, int DurationMs);

  private static byte[] BuildWav(ToneSegment[] segments)
  {
    const int sampleRate = 44100;
    const int bitsPerSample = 16;
    const int channels = 1;

    int totalSamples = 0;
    foreach (var seg in segments)
      totalSamples += (int)(sampleRate * seg.DurationMs / 1000.0);

    var dataSize = totalSamples * channels * (bitsPerSample / 8);

    using var ms = new MemoryStream();
    using var bw = new BinaryWriter(ms);

    bw.Write(new char[] { 'R', 'I', 'F', 'F' });
    bw.Write(36 + dataSize);
    bw.Write(new char[] { 'W', 'A', 'V', 'E' });
    bw.Write(new char[] { 'f', 'm', 't', ' ' });
    bw.Write(16);
    bw.Write((short)1);
    bw.Write((short)channels);
    bw.Write(sampleRate);
    bw.Write(sampleRate * channels * bitsPerSample / 8);
    bw.Write((short)(channels * bitsPerSample / 8));
    bw.Write((short)bitsPerSample);
    bw.Write(new char[] { 'd', 'a', 't', 'a' });
    bw.Write(dataSize);

    foreach (var seg in segments)
    {
      var segSamples = (int)(sampleRate * seg.DurationMs / 1000.0);
      for (int i = 0; i < segSamples; i++)
      {
        var t = (double)i / sampleRate;
        var env = 1.0;
        var fadeLen = Math.Min(segSamples / 4, (int)(sampleRate * 0.003));
        if (i < fadeLen) env = (double)i / fadeLen;
        else if (i > segSamples - fadeLen) env = (double)(segSamples - i) / fadeLen;
        var sample = Math.Sin(2.0 * Math.PI * seg.FreqHz * t) * seg.Volume * env;
        bw.Write((short)(Math.Max(-1.0, Math.Min(1.0, sample)) * 32767));
      }
    }

    bw.Flush();
    return ms.ToArray();
  }
}
