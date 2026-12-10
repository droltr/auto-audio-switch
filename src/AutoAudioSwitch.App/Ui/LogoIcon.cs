// SPDX-License-Identifier: GPL-3.0-or-later
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace AutoAudioSwitch.App.Ui;

/// <summary>
/// The logo tray icon styles A, B and C: white shapes on a blue rounded badge, drawn from the 256-unit logo
/// geometry. The active device's shape is full white, the other device's shape is dimmed. Small sizes get heavier
/// strokes and fewer details so the active device can still be told apart.
/// </summary>
internal static class LogoIcon
{
    private const int Space = 256;
    private const int Supersample = 4;
    private const float Dim = 0.3f;
    private const float ArrowAlpha = 0.7f;

    /// <summary>Draws one design layer in 256-unit space with white pens and brushes.</summary>
    private delegate void Layer(Graphics g, Detail detail);

    /// <summary>Size dependent drawing parameters.</summary>
    private readonly record struct Detail(float Boost, bool Waves2, bool Arrows)
    {
        public static Detail For(int size) => size switch
        {
            <= 16 => new Detail(1.7f, false, false),
            <= 24 => new Detail(1.3f, false, true),
            _ => new Detail(1f, true, true),
        };
    }

    public static Bitmap Render(string style, TrayIconKind kind, bool paused, int size)
    {
        Layer headphones, speaker, arrows;
        switch (style)
        {
            case "b":
                (headphones, speaker, arrows) = (DesignBHeadphones, DesignBSpeaker, DesignBArrows);
                break;
            case "c":
                (headphones, speaker, arrows) = (DesignCHeadphones, DesignCSpeaker, DesignCArrows);
                break;
            default:
                (headphones, speaker, arrows) = (DesignAHeadphones, DesignASpeaker, DesignAArrows);
                break;
        }

        float headphoneAlpha = kind == TrayIconKind.Headphones ? 1f : Dim;
        float speakerAlpha = kind == TrayIconKind.Speaker ? 1f : Dim;
        Detail detail = Detail.For(size);

        int work = size * Supersample;
        using var big = new Bitmap(work, work, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(big))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            DrawBadge(g, work, paused);
            Composite(g, work, headphones, headphoneAlpha, detail);
            Composite(g, work, speaker, speakerAlpha, detail);
            if (detail.Arrows)
            {
                Composite(g, work, arrows, ArrowAlpha, detail);
            }
        }

        var result = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(result))
        {
            g.Clear(Color.Transparent);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using var attributes = new ImageAttributes();
            attributes.SetWrapMode(WrapMode.TileFlipXY);
            g.DrawImage(big, new Rectangle(0, 0, size, size), 0, 0, work, work, GraphicsUnit.Pixel, attributes);
        }

        return result;
    }

    private static void DrawBadge(Graphics g, int work, bool paused)
    {
        Color top = paused ? Color.FromArgb(150, 155, 164) : Color.FromArgb(0x2E, 0x9D, 0xFF);
        Color bottom = paused ? Color.FromArgb(88, 93, 102) : Color.FromArgb(0x00, 0x62, 0xBC);
        using GraphicsPath path = FluentRenderer.RoundedRect(new RectangleF(0, 0, work, work), work * 56f / Space);
        using var brush = new LinearGradientBrush(new RectangleF(0, 0, work, work), top, bottom, LinearGradientMode.ForwardDiagonal);
        g.FillPath(brush, path);
    }

    /// <summary>Draws a layer on its own transparent bitmap, then blends it in with the given opacity (no darker overlaps).</summary>
    private static void Composite(Graphics target, int work, Layer layer, float alpha, Detail detail)
    {
        using var bitmap = new Bitmap(work, work, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            g.ScaleTransform(work / (float)Space, work / (float)Space);
            layer(g, detail);
        }

        using var attributes = new ImageAttributes();
        attributes.SetColorMatrix(new ColorMatrix { Matrix33 = alpha });
        target.DrawImage(bitmap, new Rectangle(0, 0, work, work), 0, 0, work, work, GraphicsUnit.Pixel, attributes);
    }

    // ---- Design A: headphones, two-way arrows, speaker in one row ----

    private static void RowTransform(Graphics g)
    {
        g.TranslateTransform(128, 128);
        g.ScaleTransform(1.03f, 1.03f);
        g.TranslateTransform(-126, -132);
    }

    private static void DesignAHeadphones(Graphics g, Detail d)
    {
        RowTransform(g);
        float k = d.Boost;
        using Pen band = Stroke(11 * k);
        DrawArcAround(g, band, 60, 128, 30, 180, 180);
        using var brush = new SolidBrush(Color.White);
        float grow = (k - 1) * 8;
        FillRounded(g, brush, new RectangleF(20 - grow, 122 - grow, 20 + 2 * grow, 36 + 2 * grow), 8 + grow);
        FillRounded(g, brush, new RectangleF(80 - grow, 122 - grow, 20 + 2 * grow, 36 + 2 * grow), 8 + grow);
    }

    private static void DesignASpeaker(Graphics g, Detail d)
    {
        RowTransform(g);
        DrawSpeaker(g, d, new[] { P(170, 117), P(181, 117), P(199, 101), P(199, 155), P(181, 139), P(170, 139) }, 6, 203, 128, 13, 26, 7);
    }

    private static void DesignAArrows(Graphics g, Detail d)
    {
        RowTransform(g);
        using Pen pen = Stroke(8 * d.Boost);
        g.DrawLines(pen, new[] { P(110, 116), P(150, 116) });
        g.DrawLines(pen, new[] { P(141, 107), P(150, 116), P(141, 125) });
        g.DrawLines(pen, new[] { P(150, 142), P(110, 142) });
        g.DrawLines(pen, new[] { P(119, 133), P(110, 142), P(119, 151) });
    }

    // ---- Design B: devices with a cycle around them ----

    private static void DesignBHeadphones(Graphics g, Detail d)
    {
        float k = d.Boost;
        using Pen band = Stroke(12 * k);
        DrawArcAround(g, band, 92, 92, 32, 180, 180);
        using var brush = new SolidBrush(Color.White);
        float grow = (k - 1) * 8;
        FillRounded(g, brush, new RectangleF(49 - grow, 86 - grow, 22 + 2 * grow, 38 + 2 * grow), 9 + grow);
        FillRounded(g, brush, new RectangleF(113 - grow, 86 - grow, 22 + 2 * grow, 38 + 2 * grow), 9 + grow);
    }

    private static void DesignBSpeaker(Graphics g, Detail d) =>
        DrawSpeaker(g, d, new[] { P(138, 162), P(150, 162), P(168, 146), P(168, 198), P(150, 182), P(138, 182) }, 6, 172, 172, 13, 26, 7);

    private static void DesignBArrows(Graphics g, Detail d)
    {
        using Pen pen = Stroke(9 * d.Boost);
        DrawSvgArc(g, pen, P(154, 58), P(208, 112), 70);
        g.DrawLines(pen, new[] { P(195, 101), P(208, 114), P(220, 100) });
        DrawSvgArc(g, pen, P(102, 198), P(48, 144), 70);
        g.DrawLines(pen, new[] { P(61, 155), P(48, 142), P(36, 156) });
    }

    // ---- Design C: headphones whose right side is a speaker ----

    private static void DesignCHeadphones(Graphics g, Detail d)
    {
        g.TranslateTransform(-12, -8);
        float k = d.Boost;
        using Pen band = Stroke(18 * k);
        DrawArcAround(g, band, 128, 140, 62, 180, 180);
        using var brush = new SolidBrush(Color.White);
        float grow = (k - 1) * 10;
        FillRounded(g, brush, new RectangleF(48 - grow, 130 - grow, 36 + 2 * grow, 62 + 2 * grow), 15 + grow);
    }

    private static void DesignCSpeaker(Graphics g, Detail d)
    {
        g.TranslateTransform(-12, -8);
        DrawSpeaker(g, d, new[] { P(176, 146), P(190, 146), P(212, 126), P(212, 196), P(190, 176), P(176, 176) }, 8, 218, 161, 14, 29, 9);
    }

    private static void DesignCArrows(Graphics g, Detail d)
    {
        g.TranslateTransform(-12, -8);
        using Pen pen = Stroke(8 * d.Boost);
        g.DrawLines(pen, new[] { P(104, 150), P(152, 150) });
        g.DrawLines(pen, new[] { P(142, 141), P(152, 150), P(142, 159) });
        g.DrawLines(pen, new[] { P(152, 174), P(104, 174) });
        g.DrawLines(pen, new[] { P(114, 165), P(104, 174), P(114, 183) });
    }

    // ---- Shared drawing helpers ----

    /// <summary>A speaker body (filled and outlined with round joins) and one or two sound waves around a centre.</summary>
    private static void DrawSpeaker(
        Graphics g, Detail d, PointF[] body, float outline, float cx, float cy, float r1, float r2, float waveStroke)
    {
        float k = d.Boost;
        using var brush = new SolidBrush(Color.White);
        using Pen edge = Stroke(outline * k);
        g.FillPolygon(brush, body);
        g.DrawPolygon(edge, body);

        using Pen wave = Stroke(waveStroke * k);
        DrawArcAround(g, wave, cx, cy, r1, -50, 100);
        if (d.Waves2)
        {
            DrawArcAround(g, wave, cx, cy, r2, -50, 100);
        }
    }

    private static PointF P(float x, float y) => new(x, y);

    private static Pen Stroke(float width) => new(Color.White, width)
    {
        StartCap = LineCap.Round,
        EndCap = LineCap.Round,
        LineJoin = LineJoin.Round,
    };

    private static void DrawArcAround(Graphics g, Pen pen, float cx, float cy, float r, float start, float sweep) =>
        g.DrawArc(pen, cx - r, cy - r, 2 * r, 2 * r, start, sweep);

    /// <summary>The short clockwise circular arc of radius r from p1 to p2 (SVG "A r r 0 0 1").</summary>
    private static void DrawSvgArc(Graphics g, Pen pen, PointF p1, PointF p2, float r)
    {
        float mx = (p1.X + p2.X) / 2, my = (p1.Y + p2.Y) / 2;
        float dx = p2.X - p1.X, dy = p2.Y - p1.Y;
        float half = MathF.Sqrt(dx * dx + dy * dy) / 2;
        float h = MathF.Sqrt(MathF.Max(0, r * r - half * half));
        float nx = -dy / (2 * half), ny = dx / (2 * half);
        foreach (float sign in new[] { 1f, -1f })
        {
            float cx = mx + sign * h * nx, cy = my + sign * h * ny;
            float a1 = MathF.Atan2(p1.Y - cy, p1.X - cx) * 180 / MathF.PI;
            float a2 = MathF.Atan2(p2.Y - cy, p2.X - cx) * 180 / MathF.PI;
            float sweep = (a2 - a1 + 720) % 360;
            if (sweep is > 0 and < 180)
            {
                DrawArcAround(g, pen, cx, cy, r, a1, sweep);
                return;
            }
        }
    }

    private static void FillRounded(Graphics g, Brush brush, RectangleF rect, float radius)
    {
        using GraphicsPath path = FluentRenderer.RoundedRect(rect, radius);
        g.FillPath(brush, path);
    }
}
