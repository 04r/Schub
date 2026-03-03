using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace VisualBlendPro;

internal static class LogoIcon
{
  public static Icon Create(int size = 32)
  {
    using var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
    using var g = Graphics.FromImage(bmp);
    g.SmoothingMode = SmoothingMode.HighQuality;

    var cx = size / 2f;
    var cy = size / 2f;
    var spokes = 6;
    var innerR = size * 0.14f;
    var outerR = size * 0.42f;
    var dotR = size * 0.06f;

    using var pen = new Pen(Color.FromArgb(220, 230, 230, 235), size * 0.06f);
    pen.StartCap = LineCap.Round;
    pen.EndCap = LineCap.Round;

    using var brush = new SolidBrush(Color.FromArgb(220, 230, 230, 235));

    g.FillEllipse(brush, cx - size * 0.06f, cy - size * 0.06f, size * 0.12f, size * 0.12f);

    for (var i = 0; i < spokes; i++)
    {
      var angle = (-Math.PI / 2.0) + (i * 2.0 * Math.PI / spokes);
      var x1 = (float)(cx + innerR * Math.Cos(angle));
      var y1 = (float)(cy + innerR * Math.Sin(angle));
      var x2 = (float)(cx + outerR * Math.Cos(angle));
      var y2 = (float)(cy + outerR * Math.Sin(angle));

      g.DrawLine(pen, x1, y1, x2, y2);
      g.FillEllipse(brush, x2 - dotR, y2 - dotR, dotR * 2, dotR * 2);
    }

    var hIcon = bmp.GetHicon();
    return Icon.FromHandle(hIcon);
  }
}
