using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace VisualBlendPro;

internal static class Logger
{
  private static readonly object Gate = new();
  private static readonly string LogPath =
    Path.Combine(AppContext.BaseDirectory, "visualblend.log");

  public static void Info(string message, [CallerMemberName] string? member = null) =>
    Write("INFO", message, member);

  public static void Error(string message, Exception? ex = null, [CallerMemberName] string? member = null)
  {
    var full = ex is null ? message : $"{message} :: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}";
    Write("ERROR", full, member);
  }

  private static void Write(string level, string message, string? member)
  {
    try
    {
      var line = $"{DateTime.Now:HH:mm:ss.fff} [{level}] {member}: {message}{Environment.NewLine}";
      lock (Gate)
      {
        File.AppendAllText(LogPath, line);
      }
    }
    catch
    {
      // Never throw from logging.
    }
  }
}

