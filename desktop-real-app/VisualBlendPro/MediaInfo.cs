using System;
using System.Threading;
using System.Threading.Tasks;

namespace VisualBlendPro;

public sealed class NowPlaying
{
  public string Title { get; set; } = "";
  public string Artist { get; set; } = "";
  public bool IsPlaying { get; set; }
  public TimeSpan Position { get; set; }
  public TimeSpan Duration { get; set; }
  public string SourceApp { get; set; } = "";
}

internal static class MediaInfo
{
  private static NowPlaying? _cached;
  private static readonly object _lock = new();

  public static NowPlaying? GetCached()
  {
    lock (_lock) return _cached;
  }

  public static void RefreshInBackground()
  {
    ThreadPool.QueueUserWorkItem(_ =>
    {
      try
      {
        var result = FetchNowPlaying();
        lock (_lock) _cached = result;
      }
      catch (Exception ex)
      {
        Logger.Error("MediaInfo refresh failed", ex);
        lock (_lock) _cached = null;
      }
    });
  }

  private static NowPlaying? FetchNowPlaying()
  {
    var manager = Windows.Media.Control
      .GlobalSystemMediaTransportControlsSessionManager.RequestAsync()
      .AsTask().GetAwaiter().GetResult();
    var session = manager?.GetCurrentSession();
    if (session == null) return null;

    var info = session.TryGetMediaPropertiesAsync().AsTask().GetAwaiter().GetResult();
    if (info == null) return null;

    var title = info.Title ?? "";
    var artist = info.Artist ?? "";
    if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(artist))
      return null;

    var playback = session.GetPlaybackInfo();
    var isPlaying = playback?.PlaybackStatus ==
      Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

    var timeline = session.GetTimelineProperties();
    var position = timeline?.Position ?? TimeSpan.Zero;
    var duration = timeline?.EndTime ?? TimeSpan.Zero;

    var sourceApp = "";
    try { sourceApp = session.SourceAppUserModelId ?? ""; } catch { }

    return new NowPlaying
    {
      Title = title,
      Artist = artist,
      IsPlaying = isPlaying,
      Position = position,
      Duration = duration,
      SourceApp = sourceApp,
    };
  }

  public static void TogglePlayPause()
  {
    ThreadPool.QueueUserWorkItem(_ =>
    {
      try
      {
        var manager = Windows.Media.Control
          .GlobalSystemMediaTransportControlsSessionManager.RequestAsync()
          .AsTask().GetAwaiter().GetResult();
        var session = manager?.GetCurrentSession();
        if (session == null) return;

        var playback = session.GetPlaybackInfo();
        if (playback?.PlaybackStatus ==
            Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
          session.TryPauseAsync().AsTask().GetAwaiter().GetResult();
        else
          session.TryPlayAsync().AsTask().GetAwaiter().GetResult();

        Thread.Sleep(100);
        var result = FetchNowPlaying();
        lock (_lock) _cached = result;
      }
      catch (Exception ex)
      {
        Logger.Error("MediaInfo.TogglePlayPause failed", ex);
      }
    });
  }
}
