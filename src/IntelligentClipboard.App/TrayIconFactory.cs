using System.Drawing;
using System.Drawing.Drawing2D;
using IntelligentClipboard.App.Interop;

namespace IntelligentClipboard.App;

/// <summary>
/// Erzeugt das Symbol zur Laufzeit – so bleibt das Programm eine einzige Datei ohne Beiwerk.
/// Gezeichnet wird ein Klemmbrett mit zwei Trennstrichen, also genau das, was die App tut.
/// </summary>
internal static class TrayIconFactory
{
    public static Icon Create(bool active)
    {
        using var bitmap = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            var body = active ? Color.FromArgb(0x2D, 0x6C, 0xDF) : Color.FromArgb(0x78, 0x7C, 0x84);
            using var brush = new SolidBrush(body);
            using var path = RoundedRect(new Rectangle(4, 3, 24, 27), 4);
            g.FillPath(brush, path);

            using var clip = new SolidBrush(Color.White);
            g.FillRectangle(clip, 11, 1, 10, 5);

            // Zwei senkrechte Striche = getrennte Spalten.
            g.FillRectangle(clip, 12, 10, 2, 15);
            g.FillRectangle(clip, 19, 10, 2, 15);
        }

        var handle = bitmap.GetHicon();
        try
        {
            using var temporary = Icon.FromHandle(handle);
            return (Icon)temporary.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(handle);
        }
    }

    private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
