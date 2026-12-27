using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Hopp.Headsets;

namespace Hopp.Ui;

/// <summary>
/// Zeichnet das Symbol im Infobereich: Akkustand als Zahl über einer Batterie, ohne benutztes Headset das Logo.
/// Entworfen auf 16 x 16 Pixeln, bei höherer Skalierung entsprechend größer und feiner.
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

    /// <summary>Breite der Füllung in Pixeln. Ein Rest bleibt sichtbar, solange der Akku nicht leer ist.</summary>
    public static int FillWidth(int percent, int inner) =>
        percent <= 0 ? 0 : Math.Clamp((int)Math.Round(inner * percent / 100.0), 1, inner);

    private static void DrawBattery(DrawingContext context, IBrush brush, int percent, int size)
    {
        var scale = size / 16.0;
        var (fontSize, baseline) = percent > 99 ? (10 * scale, 8.4 * scale) : (11 * scale, 9 * scale);
        var text = new FormattedText(percent.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, Font, fontSize, brush);
        var squeeze = Math.Min(1, size / text.Width); // "100" ist sonst zu breit
        using (context.PushTransform(Matrix.CreateScale(squeeze, 1) *
                                     Matrix.CreateTranslation((size - text.Width * squeeze) / 2, baseline - text.Baseline)))
            context.DrawGeometry(brush, null, text.BuildGeometry(default)!); // DrawText glättet farbig, das geht nur auf deckendem Grund

        // Nur ganze Pixel, damit die Batterie scharf bleibt.
        var line = Math.Max(1, (int)scale);
        var height = (int)Math.Round(6 * scale);
        var (width, top) = (size - line, size - height);
        void Fill(int x, int y, int w, int h) => context.FillRectangle(brush, new Rect(x, y, w, h));
        Fill(0, top, width, line);
        Fill(0, size - line, width, line);
        Fill(0, top, line, height);
        Fill(width - line, top, line, height);
        Fill(width, top + height / 3, line, height - 2 * (height / 3)); // Pluspol
        Fill(2 * line, top + 2 * line, FillWidth(percent, width - 4 * line), height - 4 * line);
    }

    /// <summary>Gefüllt ist die Seite, auf der der Ton gerade ist; bei unbekanntem Zustand keine.</summary>
    private static void DrawLogo(DrawingContext context, IBrush brush, bool notInUse, int size)
    {
        using var _ = context.PushTransform(Matrix.CreateScale(size / 16.0, size / 16.0));
        var pen = new Pen(brush, 1.4);
        context.DrawGeometry(null, new Pen(brush, 1.8), Arc);
        context.DrawEllipse(null, pen, new Point(3.5, 11.5), 2.8, 2.8);
        context.DrawEllipse(notInUse ? brush : null, pen, new Point(12.5, 11.5), 2.8, 2.8);
    }
}
