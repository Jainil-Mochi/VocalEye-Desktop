using System.Runtime.InteropServices;
using Drawing = System.Drawing;
using Drawing2D = System.Drawing.Drawing2D;

namespace VocalEye.Desktop.App.Services;

/// <summary>Draws the tray icon at run time (violet-to-blue tile with a V), so no binary asset is needed.</summary>
internal static class TrayIconFactory
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr handle);

    public static Drawing.Icon Create()
    {
        const int size = 32;
        using var bitmap = new Drawing.Bitmap(size, size);
        using (var g = Drawing.Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.Clear(Drawing.Color.Transparent);

            using var path = RoundedRectangle(new Drawing.RectangleF(1, 1, size - 2, size - 2), 8);
            using var brush = new Drawing2D.LinearGradientBrush(new Drawing.Rectangle(0, 0, size, size),
                Drawing.Color.FromArgb(124, 58, 237), Drawing.Color.FromArgb(59, 130, 246), 45f);
            g.FillPath(brush, path);

            using var font = new Drawing.Font("Segoe UI", 17f, Drawing.FontStyle.Bold, Drawing.GraphicsUnit.Pixel);
            using var format = new Drawing.StringFormat { Alignment = Drawing.StringAlignment.Center, LineAlignment = Drawing.StringAlignment.Center };
            g.DrawString("V", font, Drawing.Brushes.White, new Drawing.RectangleF(0, 1, size, size), format);
        }

        var handle = bitmap.GetHicon();
        try { return (Drawing.Icon)Drawing.Icon.FromHandle(handle).Clone(); }
        finally { DestroyIcon(handle); }
    }

    private static Drawing2D.GraphicsPath RoundedRectangle(Drawing.RectangleF r, float radius)
    {
        var d = radius * 2;
        var path = new Drawing2D.GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseAllFigures();
        return path;
    }
}
