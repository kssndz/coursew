using System.Globalization;
using Microsoft.Maui.Graphics;

namespace SplineFourierApp.Charts;

/// <summary>
/// Малює графік засобами Microsoft.Maui.Graphics. Це кросплатформний аналог класу Grafik із
/// WinForms-прикладу: той самий код малює і на iOS (CoreGraphics), і на Windows (Win2D).
/// </summary>
public sealed class PlotDrawable : IDrawable
{
    public IReadOnlyList<PlotSeries> Series { get; set; } = Array.Empty<PlotSeries>();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        bool dark = Application.Current?.RequestedTheme == AppTheme.Dark;
        var gridColor = Color.FromArgb(dark ? "#2C2E33" : "#E5E7EB");
        var axisColor = Color.FromArgb(dark ? "#6B7280" : "#9CA3AF");
        var textColor = Color.FromArgb(dark ? "#9AA0A6" : "#6B7280");
        var haloColor = Color.FromArgb(dark ? "#1C1D21" : "#FFFFFF");

        float ox = dirtyRect.X, oy = dirtyRect.Y, W = dirtyRect.Width, H = dirtyRect.Height;
        if (W < 80 || H < 80) return;

        // ---------- Легенда (розкладаємо в рядки, щоб влізти на вузький екран iPhone) ----------
        const float legendFont = 12f, rowH = 18f;
        var legend = new List<(PlotSeries S, float X, int Row)>();
        float cursor = 8; int row = 0;
        foreach (var s in Series)
        {
            float itemW = 26 + EstimateWidth(s.Name, legendFont) + 14;
            if (cursor + itemW > W - 8 && cursor > 8) { row++; cursor = 8; }
            legend.Add((s, cursor, row));
            cursor += itemW;
        }
        int rowCount = legend.Count == 0 ? 0 : row + 1;

        // ---------- Область графіка ----------
        const float left = 46, right = 14, bottom = 26;
        float top = 8 + rowCount * rowH + 8;
        float px = ox + left, py = oy + top, pw = W - left - right, ph = H - top - bottom;
        if (pw < 20 || ph < 20) return;

        // ---------- Діапазон даних ----------
        double xmin = double.MaxValue, xmax = double.MinValue, ymin = double.MaxValue, ymax = double.MinValue;
        foreach (var s in Series)
        {
            if (!s.AffectsRange) continue;
            for (int i = 0; i < s.X.Length; i++)
            {
                double x = s.X[i], y = s.Y[i];
                if (!double.IsFinite(x) || !double.IsFinite(y)) continue;
                if (x < xmin) xmin = x; if (x > xmax) xmax = x;
                if (y < ymin) ymin = y; if (y > ymax) ymax = y;
            }
        }
        if (xmin > xmax)
        {
            canvas.FontSize = 14; canvas.FontColor = textColor;
            canvas.DrawString("Немає даних", ox, oy, W, H, HorizontalAlignment.Center, VerticalAlignment.Center);
            return;
        }
        if (xmax - xmin < 1e-12) { xmin -= 1; xmax += 1; }
        if (ymax - ymin < 1e-12) { ymin -= 1; ymax += 1; }
        double pad = (ymax - ymin) * 0.08;
        ymin -= pad; ymax += pad;

        float MapX(double v) => (float)(px + (v - xmin) / (xmax - xmin) * pw);
        float MapY(double v) => (float)(py + ph - (v - ymin) / (ymax - ymin) * ph);

        // ---------- Сітка та підписи осей ----------
        double xs = NiceStep((xmax - xmin) / Math.Max(3, pw / 90));
        double ys = NiceStep((ymax - ymin) / Math.Max(3, ph / 55));

        canvas.StrokeSize = 1; canvas.StrokeColor = gridColor;
        canvas.FontSize = 11; canvas.FontColor = textColor;

        for (long k = (long)Math.Ceiling(xmin / xs); k * xs <= xmax + 1e-9 * xs; k++)
        {
            double v = k * xs; float sx = MapX(v);
            canvas.StrokeColor = gridColor; canvas.StrokeSize = 1;
            canvas.DrawLine(sx, py, sx, py + ph);
            canvas.DrawString(FormatTick(v, xs), sx - 24, py + ph + 4, 48, 16, HorizontalAlignment.Center, VerticalAlignment.Top);
        }
        for (long k = (long)Math.Ceiling(ymin / ys); k * ys <= ymax + 1e-9 * ys; k++)
        {
            double v = k * ys; float sy = MapY(v);
            canvas.StrokeColor = gridColor; canvas.StrokeSize = 1;
            canvas.DrawLine(px, sy, px + pw, sy);
            canvas.DrawString(FormatTick(v, ys), ox, sy - 8, left - 6, 16, HorizontalAlignment.Right, VerticalAlignment.Center);
        }

        // Осі, якщо нуль потрапляє в область графіка
        canvas.StrokeColor = axisColor; canvas.StrokeSize = 1.4f;
        if (xmin < 0 && xmax > 0) canvas.DrawLine(MapX(0), py, MapX(0), py + ph);
        if (ymin < 0 && ymax > 0) canvas.DrawLine(px, MapY(0), px + pw, MapY(0));

        // ---------- Криві (з обрізанням по області графіка) ----------
        canvas.SaveState();
        var clip = new PathF();
        clip.AppendRectangle(px, py, pw, ph);
        canvas.ClipPath(clip);

        foreach (var s in Series)
        {
            canvas.SaveState();
            canvas.StrokeLineJoin = LineJoin.Round;
            canvas.StrokeLineCap = LineCap.Round;

            if (s.Style == SeriesStyle.Points)
            {
                for (int i = 0; i < s.X.Length; i++)
                {
                    if (!double.IsFinite(s.X[i]) || !double.IsFinite(s.Y[i])) continue;
                    float cx = MapX(s.X[i]), cy = MapY(s.Y[i]);
                    canvas.FillColor = haloColor; canvas.FillCircle(cx, cy, 5.5f);
                    canvas.FillColor = s.Color;   canvas.FillCircle(cx, cy, 4f);
                }
            }
            else
            {
                canvas.StrokeColor = s.Color;
                canvas.StrokeSize = s.Width;
                if (s.Style == SeriesStyle.DashedLine) canvas.StrokeDashPattern = new float[] { 5, 4 };

                var path = new PathF();
                bool penDown = false;
                for (int i = 0; i < s.X.Length; i++)
                {
                    if (!double.IsFinite(s.X[i]) || !double.IsFinite(s.Y[i])) { penDown = false; continue; }
                    float sx = MapX(s.X[i]);
                    float sy = Math.Clamp(MapY(s.Y[i]), py - 5000f, py + ph + 5000f);
                    if (!penDown) { path.MoveTo(sx, sy); penDown = true; }
                    else path.LineTo(sx, sy);
                }
                canvas.DrawPath(path);
            }
            canvas.RestoreState();
        }
        canvas.RestoreState();

        // ---------- Легенда ----------
        canvas.FontSize = legendFont; canvas.FontColor = textColor;
        foreach (var (s, lx, r) in legend)
        {
            float cy = oy + 8 + r * rowH + rowH / 2;
            float x0 = ox + lx;
            if (s.Style == SeriesStyle.Points)
            {
                canvas.FillColor = s.Color; canvas.FillCircle(x0 + 10, cy, 4f);
            }
            else
            {
                canvas.SaveState();
                canvas.StrokeColor = s.Color; canvas.StrokeSize = s.Width;
                if (s.Style == SeriesStyle.DashedLine) canvas.StrokeDashPattern = new float[] { 5, 4 };
                canvas.DrawLine(x0, cy, x0 + 20, cy);
                canvas.RestoreState();
            }
            canvas.DrawString(s.Name, x0 + 26, cy - rowH / 2, EstimateWidth(s.Name, legendFont) + 10, rowH,
                HorizontalAlignment.Left, VerticalAlignment.Center);
        }
    }

    private static float EstimateWidth(string text, float fontSize) => text.Length * fontSize * 0.58f;

    // "Гарний" крок сітки: 1, 2 або 5 × 10^k
    private static double NiceStep(double raw)
    {
        double exp = Math.Floor(Math.Log10(raw));
        double f = raw / Math.Pow(10, exp);
        double nf = f < 1.5 ? 1 : f < 3 ? 2 : f < 7 ? 5 : 10;
        return nf * Math.Pow(10, exp);
    }

    private static string FormatTick(double v, double step)
    {
        if (Math.Abs(v) < step * 1e-6) v = 0;
        int decimals = step >= 1 ? 0 : (int)Math.Min(6, Math.Ceiling(-Math.Log10(step)));
        return v.ToString("F" + decimals, CultureInfo.InvariantCulture);
    }
}
