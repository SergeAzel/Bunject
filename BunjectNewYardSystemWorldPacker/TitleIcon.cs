using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Bunject.NewYardSystem.WorldPacker
{
  public static class TitleIcon
  {
    private const int IconSize = 256;

    // WorldIcon.png is 64x64 pixel art at 4x.  Render text at 64x64 and scale up to match.
    private const int ArtSize = 64;

    // Arbitrary constants based on the WorldIcon palette and spacing.
    private static readonly RectangleF[] titleAreas =
    {
      new RectangleF(4, 5, 56, 36),
      new RectangleF(4, 5, 56, 54),
    };

    private const string FontName = "Arial";
    private const int LargestFont = 14;
    private const int SmallestFont = 8;

    private static readonly Color textColor = ColorTranslator.FromHtml("#f7edef");
    private static readonly Color outlineColor = ColorTranslator.FromHtml("#401028");
    private static readonly Color backgroundColor = ColorTranslator.FromHtml("#e77fa3");

    public static byte[] Draw(string title, out bool fits)
    {
      using (var icon = new Bitmap(IconSize, IconSize))
      using (var graphic = Graphics.FromImage(icon))
      {
        DrawBackground(graphic);

        using (var text = DrawTitle(title, out fits))
        {
          graphic.InterpolationMode = InterpolationMode.NearestNeighbor;
          graphic.PixelOffsetMode = PixelOffsetMode.Half;
          graphic.DrawImage(text, 0, 0, IconSize, IconSize);
        }

        using (var stream = new MemoryStream())
        {
          icon.Save(stream, ImageFormat.Png);
          return stream.ToArray();
        }
      }
    }

    // Indexed PNG, so it can't be drawn on directly - copy it onto our 32-bit canvas
    private static void DrawBackground(Graphics graphic)
    {
      using (var stream = typeof(TitleIcon).Assembly.GetManifestResourceStream("Bunject.NewYardSystem.WorldPacker.WorldIcon.png"))
      {
        if (stream == null)
        {
          graphic.Clear(backgroundColor);
          return;
        }

        using (var background = Image.FromStream(stream))
        {
          graphic.DrawImage(background, 0, 0, IconSize, IconSize);
        }
      }
    }

    private static Bitmap DrawTitle(string title, out bool fits)
    {
      var text = new Bitmap(ArtSize, ArtSize);

      using (var graphic = Graphics.FromImage(text))
      using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
      {
        graphic.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;

        var (font, area) = PickFont(graphic, format, title, out fits);

        using (font)
        using (var outline = new SolidBrush(outlineColor))
        using (var fill = new SolidBrush(textColor))
        {
          // Inefficient but makes a cheap "outline" effect around the text
          for (var dx = -1; dx <= 1; dx++)
          {
            for (var dy = -1; dy <= 1; dy++)
            {
              if (dx != 0 || dy != 0)
              {
                graphic.DrawString(title, font, outline, new RectangleF(area.X + dx, area.Y + dy, area.Width, area.Height), format);
              }
            }
          }

          graphic.DrawString(title, font, fill, area, format);
        }
      }
      return text;
    }

    private static (Font, RectangleF) PickFont(Graphics g, StringFormat format, string title, out bool fits)
    {
      foreach (var area in titleAreas)
      {
        for (var size = LargestFont; size >= SmallestFont; size--)
        {
          var font = new Font(FontName, size, FontStyle.Bold, GraphicsUnit.Pixel);
          if (Fits(g, format, title, font, area))
          {
            fits = true;
            return (font, area);
          }
          font.Dispose();
        }
      }
      fits = false;
      return (new Font(FontName, SmallestFont, FontStyle.Bold, GraphicsUnit.Pixel), titleAreas.Last());
    }

    private static bool Fits(Graphics graphic, StringFormat format, string title, Font font, RectangleF area)
    {
      var tall = new SizeF(area.Width, ArtSize * 4);

      if (graphic.MeasureString(title, font, tall, format).Height > area.Height)
        return false;

      return Regex.Split(title, @"\s+").Where(w => w != "").All(word =>
      {
        graphic.MeasureString(word, font, tall, format, out _, out var lines);
        return lines == 1;
      });
    }
  }
}
