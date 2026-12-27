using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Hopp.Headsets;

namespace Hopp.Ui;

/// <summary>
/// Draws the icon in the notification area: battery level as a number above a battery, or the logo when no headset is in use.
/// Designed on 16 x 16 pixels, larger and finer at higher scaling.
/// </summary>
internal static class TrayImage
{
    private static readonly Typeface Font = new("Segoe UI", FontStyle.Normal, FontWeight.SemiBold);
    private static readonly Geometry Arc = Geometry.Parse("M3.5,9.5 C3.5,1 12.5,1 12.5,9.5");

    public static RenderTargetBitmap Draw(HeadsetState state, Color color, int size)
    {
        var bitmap = new RenderTargetBitmap(new PixelSize(size, size));
        using var context = bitmap.CreateDrawingContext();
        var brush = new SolidColorBrush(color);
        if (state is HeadsetState.InUse { Battery: var percent }) DrawBattery(context, brush, percent, size);
        else DrawLogo(context, brush, state is HeadsetState.NotInUse, size);
        return bitmap;
    }

    /// <summary>Width of the fill in pixels. A little stays visible as long as the battery is not empty.</summary>
    public static int FillWidth(int percent, int inner) =>
        percent <= 0 ? 0 : Math.Clamp((int)Math.Round(inner * percent / 100.0), 1, inner);

    private static void DrawBattery(DrawingContext context, IBrush brush, int percent, int size)
    {
        var scale = size / 16.0;
        var (fontSize, baseline) = percent > 99 ? (10 * scale, 8.4 * scale) : (11 * scale, 9 * scale);
        var text = new FormattedText(percent.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, Font, fontSize, brush);
        var squeeze = Math.Min(1, size / text.Width); // "100" is too wide otherwise
        using (context.PushTransform(Matrix.CreateScale(squeeze, 1) *
                                     Matrix.CreateTranslation((size - text.Width * squeeze) / 2, baseline - text.Baseline)))
            context.DrawGeometry(brush, null, text.BuildGeometry(default)!); // DrawText smooths in colour, which only works on an opaque background

        // Whole pixels only, so that the battery stays sharp.
        var line = Math.Max(1, (int)scale);
        var height = (int)Math.Round(6 * scale);
        var (width, top) = (size - line, size - height);
        void Fill(int x, int y, int w, int h) => context.FillRectangle(brush, new Rect(x, y, w, h));
        Fill(0, top, width, line);
        Fill(0, size - line, width, line);
        Fill(0, top, line, height);
        Fill(width - line, top, line, height);
        Fill(width, top + height / 3, line, height - 2 * (height / 3)); // positive terminal
        Fill(2 * line, top + 2 * line, FillWidth(percent, width - 4 * line), height - 4 * line);
    }

    /// <summary>The side the sound is on is filled; none if the state is unknown.</summary>
    private static void DrawLogo(DrawingContext context, IBrush brush, bool notInUse, int size)
    {
        using var _ = context.PushTransform(Matrix.CreateScale(size / 16.0, size / 16.0));
        var pen = new Pen(brush, 1.4);
        context.DrawGeometry(null, new Pen(brush, 1.8), Arc);
        context.DrawEllipse(null, pen, new Point(3.5, 11.5), 2.8, 2.8);
        context.DrawEllipse(notInUse ? brush : null, pen, new Point(12.5, 11.5), 2.8, 2.8);
    }
}
