using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using MiniWid.Core.Models;

namespace MiniWid.App.Services;

internal static class TrayGlyph
{
    private const int Size = 32;
    private static readonly Color Plate = Color.FromArgb(245, 28, 28, 32);
    private static readonly Color Cut = Color.FromArgb(255, 28, 28, 32);
    private static readonly Color Ink = Color.White;

    public static IntPtr Create(DeviceKind kind, int? percent, bool isCharging, bool isAsleep)
    {
        try
        {
            using var bitmap = Draw(kind, percent, isCharging, isAsleep);
            return ToIcon(bitmap);
        }
        catch
        {
            return IntPtr.Zero;
        }
    }

    private static Bitmap Draw(DeviceKind kind, int? percent, bool isCharging, bool isAsleep)
    {
        var size = IconSize();
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        graphics.Clear(Color.Transparent);
        graphics.ScaleTransform(size / (float)Size, size / (float)Size);

        using (var plate = RoundRect(1, 1, 29, 29, 7))
        using (var brush = new SolidBrush(Plate))
        {
            graphics.FillPath(brush, plate);
        }

        using var ink = new SolidBrush(Ink);
        using var pen = new Pen(Ink, 2f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        switch (kind)
        {
            case DeviceKind.Headphones:
                graphics.DrawArc(pen, 8, 3, 15, 13, 200, 140);
                FillRound(graphics, ink, 6, 9, 4, 7, 2);
                FillRound(graphics, ink, 21, 9, 4, 7, 2);
                break;
            case DeviceKind.Mouse:
                graphics.FillEllipse(ink, 11, 2, 10, 14);
                using (var slot = new SolidBrush(Cut))
                {
                    graphics.FillRectangle(slot, 15, 3, 2, 5);
                }

                break;
            case DeviceKind.Keyboard:
                DrawRound(graphics, pen, 5, 5, 21, 11, 2);
                for (var row = 0; row < 2; row++)
                {
                    var y = row == 0 ? 8 : 12;
                    for (var i = 0; i < 4; i++)
                    {
                        var x = 8 + (i * 4) + row;
                        graphics.FillRectangle(ink, x, y, 2, 2);
                    }
                }

                break;
            case DeviceKind.Gamepad:
                FillRound(graphics, ink, 3, 7, 25, 9, 4);
                using (var cut = new SolidBrush(Cut))
                {
                    graphics.FillRectangle(cut, 7, 10, 5, 1);
                    graphics.FillRectangle(cut, 9, 8, 1, 5);
                    graphics.FillEllipse(cut, 18, 8, 3, 3);
                    graphics.FillEllipse(cut, 21, 11, 3, 3);
                }

                break;
            case DeviceKind.Laptop:
                DrawRound(graphics, pen, 9, 3, 13, 9, 1);
                graphics.FillPolygon(ink, [new PointF(6, 14), new PointF(25, 14), new PointF(27, 17), new PointF(4, 17)]);
                break;
            default:
                DrawRound(graphics, pen, 11, 4, 9, 12, 2);
                graphics.FillRectangle(ink, 14, 2, 3, 2);
                graphics.FillRectangle(ink, 13, 8, 5, 6);
                break;
        }

        var label = percent is int value ? $"{value}%" : "—";
        using var font = CreateFont(label.Length >= 5 ? 7f : 8.5f);
        using var text = new SolidBrush(PercentColor(isAsleep ? null : percent));
        var measured = graphics.MeasureString(label, font);
        graphics.DrawString(label, font, text, (Size - measured.Width) / 2f, 15.5f);

        if (isCharging)
        {
            using var bolt = new SolidBrush(Color.FromArgb(255, 124, 255, 107));
            graphics.FillPolygon(bolt, [new PointF(27, 2), new PointF(24, 7), new PointF(26, 7), new PointF(23, 12), new PointF(29, 6), new PointF(27, 6)]);
        }

        return bitmap;
    }

    private static Color PercentColor(int? percent)
    {
        if (percent is null)
        {
            return Color.FromArgb(255, 210, 210, 214);
        }

        if (percent < 15)
        {
            return Color.FromArgb(255, 255, 92, 92);
        }

        if (percent < 30)
        {
            return Color.FromArgb(255, 255, 176, 64);
        }

        return Color.FromArgb(255, 236, 236, 240);
    }

    private static Font CreateFont(float size)
    {
        try
        {
            return new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel);
        }
        catch (ArgumentException)
        {
            return new Font(FontFamily.GenericSansSerif, size, FontStyle.Bold, GraphicsUnit.Pixel);
        }
    }

    private static void FillRound(Graphics graphics, Brush brush, float x, float y, float width, float height, float radius)
    {
        using var path = RoundRect(x, y, width, height, radius);
        graphics.FillPath(brush, path);
    }

    private static void DrawRound(Graphics graphics, Pen pen, float x, float y, float width, float height, float radius)
    {
        using var path = RoundRect(x, y, width, height, radius);
        graphics.DrawPath(pen, path);
    }

    private static GraphicsPath RoundRect(float x, float y, float width, float height, float radius)
    {
        radius = Math.Min(radius, Math.Min(width, height) / 2f);
        var diameter = radius * 2f;
        var path = new GraphicsPath();
        path.AddArc(x, y, diameter, diameter, 180, 90);
        path.AddArc(x + width - diameter, y, diameter, diameter, 270, 90);
        path.AddArc(x + width - diameter, y + height - diameter, diameter, diameter, 0, 90);
        path.AddArc(x, y + height - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static int IconSize()
    {
        var size = GetSystemMetrics(49);
        return size < 16 ? 16 : size;
    }

    private static IntPtr ToIcon(Bitmap bitmap) => bitmap.GetHicon();

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);
}
