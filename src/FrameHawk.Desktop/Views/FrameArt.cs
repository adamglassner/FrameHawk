using System.Globalization;
using System.Windows;
using System.Windows.Media;
using FrameHawk.Models;

namespace FrameHawk.Views;

/// <summary>
/// Draws the stage of a sample document at any frame: its scene (sky, ground and props) and the animated subject (Pip
/// the fox, the bouncing ball, the sparkle or the rocket) posed for that frame, optionally with onion skins of the
/// frames around it (earlier frames tinted blue, later ones green, like Animate). Used for document cards, the Library
/// preview and the stage. Real rendering of documents comes with drawing and playback, which are coming soon.
/// </summary>
public static class FrameArt
{
    public static readonly Color OnionPast = Color.FromRgb(47, 107, 255), OnionFuture = Color.FromRgb(31, 163, 92);

    public static Color ParseColor(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    public static SolidColorBrush Solid(string hex)
    {
        var b = new SolidColorBrush(ParseColor(hex));
        b.Freeze();
        return b;
    }

    /// <summary>Where the subject is on a frame: center as a fraction of the stage, scale, rotation (degrees) and
    /// squash (1 = round, less = flattened, for the ball).</summary>
    public readonly record struct Pose(double X, double Y, double Scale, double Rotation, double Squash, double Phase);

    public static Pose PoseAt(Project p, int frame)
    {
        double f = Math.Clamp(frame, 1, p.Frames);
        double u = p.Frames <= 1 ? 0 : (f - 1) / (p.Frames - 1);
        switch (p.Subject)
        {
            case SubjectKind.Ball:
            {
                // Contacts on frames 13 and 39, apex half-way between: a parabola for each hop.
                double ph = (f - 13) / 26.0;
                ph -= Math.Floor(ph);
                double height = 4 * ph * (1 - ph);
                double squash = height < 0.06 ? 0.72 : height < 0.2 ? 1.12 : 1;
                return new Pose(0.18 + 0.64 * u, 0.80 - 0.58 * height, 1, 0, squash, ph);
            }
            case SubjectKind.Fox:
            {
                double cycle = (f - 1) / 12.0 * Math.PI * 2;
                return new Pose(0.18 + 0.58 * u, 0.66 - 0.012 * Math.Abs(Math.Sin(cycle)), 1, 0, 1, cycle);
            }
            case SubjectKind.Star:
            {
                double a = u * Math.PI * 2;
                return new Pose(0.72 + 0.12 * Math.Cos(a), 0.26 + 0.07 * Math.Sin(a), 0.85 + 0.3 * Math.Abs(Math.Sin(f / 5.0)), f * 9, 1, a);
            }
            default:
            {
                if (f <= 30)
                {
                    double k = 1 - Math.Pow(1 - (f - 1) / 29.0, 3);
                    return new Pose(0.16 + 0.54 * k, 0.98 - 0.42 * k, 0.8 + 0.2 * k, 38 * (1 - k), 1, f);
                }
                return new Pose(0.70, 0.56 + 0.012 * Math.Sin(f / 3.0), 1, 0, 1, f);
            }
        }
    }

    /// <summary>The subject's size in stage pixels (before scaling by the pose).</summary>
    public static double SubjectSize(Project p)
    {
        double unit = Math.Min(p.Width, p.Height);
        return p.Subject switch
        {
            SubjectKind.Ball => unit * 0.14,
            SubjectKind.Fox => unit * 0.34,
            SubjectKind.Star => unit * 0.16,
            _ => unit * 0.30,
        };
    }

    /// <summary>The subject's bounding box on a frame, in stage pixels (for the selection box on the stage).</summary>
    public static Rect SubjectBounds(Project p, int frame)
    {
        var pose = PoseAt(p, frame);
        double s = SubjectSize(p) * pose.Scale;
        var c = new Point(p.Width * pose.X, p.Height * pose.Y);
        return p.Subject switch
        {
            SubjectKind.Ball => new Rect(c.X - s / 2, c.Y - s / 2, s, s),
            SubjectKind.Fox => new Rect(c.X - s * 0.62, c.Y - s * 0.5, s * 1.22, s * 0.86),
            SubjectKind.Star => new Rect(c.X - s / 2, c.Y - s / 2, s, s),
            _ => new Rect(c.X - s * 0.3, c.Y - s * 0.62, s * 0.6, s * 1.2),
        };
    }

    /// <summary>The stage at the playhead (cards and thumbnails).</summary>
    public static DrawingImage Frame(Project p, bool caption = true) => Stage(p, p.Playhead, caption, onion: false);

    /// <summary>The stage at <paramref name="frame"/>, with onion skins around it when <paramref name="onion"/> is set.</summary>
    public static DrawingImage Stage(Project p, int frame, bool caption = true, bool onion = false)
    {
        double w = p.Width, h = p.Height;
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h)));
            Scene(dc, p, caption);
            if (onion)
            {
                for (int i = p.OnionBefore; i >= 1; i--)
                {
                    int f = frame - i * p.OnionStep;
                    if (f >= 1) Subject(dc, p, f, OnionPast, 0.55 - 0.4 * (i - 1) / Math.Max(1, p.OnionBefore));
                }
                for (int i = p.OnionAfter; i >= 1; i--)
                {
                    int f = frame + i * p.OnionStep;
                    if (f <= p.Frames) Subject(dc, p, f, OnionFuture, 0.55 - 0.4 * (i - 1) / Math.Max(1, p.OnionAfter));
                }
            }
            Subject(dc, p, frame, null, 1);
            dc.Pop();
        }
        group.Freeze();
        var img = new DrawingImage(group);
        img.Freeze();
        return img;
    }

    /// <summary>A Library preview: the subject on its own, centered on a plain backdrop.</summary>
    public static DrawingImage LibraryPreview(Project p)
    {
        double size = SubjectSize(p) * 1.5;
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, size * 1.6, size));
            var copy = PoseAt(p, p.Playhead) with { X = 0, Y = 0, Rotation = 0, Squash = 1, Scale = 1 };
            DrawSubject(dc, p, new Point(size * 0.8, size * (p.Subject == SubjectKind.Fox ? 0.58 : 0.5)), SubjectSize(p), copy, null);
        }
        group.Freeze();
        var img = new DrawingImage(group);
        img.Freeze();
        return img;
    }

    // ===== Scenes =====

    private static void Scene(DrawingContext dc, Project p, bool caption)
    {
        double w = p.Width, h = p.Height, unit = Math.Min(w, h);
        var sky = new LinearGradientBrush(ParseColor(p.SkyTop), ParseColor(p.SkyBottom), 90);
        sky.Freeze();
        dc.DrawRectangle(sky, null, new Rect(0, 0, w, h));
        var ground = ParseColor(p.Ground);

        switch (p.Subject)
        {
            case SubjectKind.Fox:
                dc.DrawEllipse(Alpha(Color.FromRgb(255, 246, 214), 230), null, new Point(w * 0.78, h * 0.24), unit * 0.09, unit * 0.09);
                Hills(dc, w, h, h * 0.62, Mix(ground, ParseColor(p.SkyBottom), 0.55), 3, unit * 0.06);
                Hills(dc, w, h, h * 0.70, Mix(ground, ParseColor(p.SkyBottom), 0.25), 5, unit * 0.04);
                var rnd = new Random(7);
                for (int i = 0; i < 9; i++)
                {
                    double x = w * (0.04 + i * 0.12 + rnd.NextDouble() * 0.04), size = unit * (0.16 + rnd.NextDouble() * 0.1);
                    Pine(dc, x, h * 0.76, size, Mix(ground, Colors.Black, 0.25 + rnd.NextDouble() * 0.15));
                }
                dc.DrawRectangle(Solid(p.Ground), null, new Rect(0, h * 0.75, w, h * 0.25));
                dc.DrawRectangle(Alpha(Mix(ground, Colors.Black, 0.2), 255), null, new Rect(0, h * 0.75, w, unit * 0.012));
                break;

            case SubjectKind.Ball:
                // A floor with perspective lines and a back wall.
                dc.DrawRectangle(Solid(p.Ground), null, new Rect(0, h * 0.86, w, h * 0.14));
                var line = new Pen(Alpha(Mix(ground, Colors.Black, 0.25), 160), unit * 0.004);
                line.Freeze();
                dc.DrawLine(line, new Point(0, h * 0.86), new Point(w, h * 0.86));
                for (int i = -6; i <= 16; i++)
                    dc.DrawLine(line, new Point(w * i / 10.0, h * 0.86), new Point(w * (0.5 + (i / 10.0 - 0.5) * 1.8), h));
                var grid = new Pen(Alpha(Color.FromRgb(120, 150, 190), 45), unit * 0.002);
                grid.Freeze();
                for (double y = h * 0.1; y < h * 0.86; y += unit * 0.1) dc.DrawLine(grid, new Point(0, y), new Point(w, y));
                for (double x = 0; x < w; x += unit * 0.1) dc.DrawLine(grid, new Point(x, 0), new Point(x, h * 0.86));
                break;

            case SubjectKind.Star:
                // A bakery ad: a loaf on a counter, the headline and a button.
                dc.DrawEllipse(Alpha(Color.FromRgb(255, 214, 150), 70), null, new Point(w * 0.3, h * 0.55), unit * 0.6, unit * 0.45);
                dc.DrawRectangle(Solid(p.Ground), null, new Rect(0, h * 0.80, w, h * 0.2));
                Loaf(dc, new Point(w * 0.27, h * 0.72), unit * 0.42);
                Croissant(dc, new Point(w * 0.62, h * 0.77), unit * 0.22);
                if (caption) Title(dc, p.Caption, p.Subcaption, new Point(w * 0.06, h * 0.08), unit * 0.12, TextAlignment.Left, w * 0.75);
                Pill(dc, "See the menu", new Rect(w * 0.56, h * 0.86, w * 0.38, h * 0.1), ParseColor("#E0642F"));
                break;

            default:
                // Space: stars, a ringed planet and the moon's edge, with the menu buttons.
                var srnd = new Random(42);
                for (int i = 0; i < 90; i++)
                {
                    double r = unit * (0.002 + srnd.NextDouble() * 0.004);
                    dc.DrawEllipse(Alpha(Colors.White, (byte)(80 + srnd.Next(170))), null, new Point(w * srnd.NextDouble(), h * srnd.NextDouble() * 0.9), r, r);
                }
                var planet = new RadialGradientBrush(Color.FromRgb(255, 150, 120), Color.FromRgb(150, 60, 120)) { GradientOrigin = new Point(0.3, 0.3) };
                planet.Freeze();
                dc.DrawEllipse(planet, null, new Point(w * 0.14, h * 0.24), unit * 0.09, unit * 0.09);
                var ring = new Pen(Alpha(Color.FromRgb(255, 210, 160), 180), unit * 0.008);
                ring.Freeze();
                dc.PushTransform(new RotateTransform(-18, w * 0.14, h * 0.24));
                dc.DrawEllipse(null, ring, new Point(w * 0.14, h * 0.24), unit * 0.16, unit * 0.035);
                dc.Pop();
                dc.DrawEllipse(Solid(p.Ground), null, new Point(w * 0.5, h * 1.75), w * 0.9, h * 0.9);
                if (caption) Title(dc, p.Caption, null, new Point(w * 0.06, h * 0.12), unit * 0.14, TextAlignment.Left, w * 0.5);
                Pill(dc, "PLAY", new Rect(w * 0.06, h * 0.46, w * 0.2, h * 0.09), ParseColor("#E0642F"));
                Pill(dc, "OPTIONS", new Rect(w * 0.06, h * 0.58, w * 0.2, h * 0.09), ParseColor("#4E7BE8"));
                if (caption && !string.IsNullOrEmpty(p.Subcaption))
                    Text(dc, p.Subcaption, new Point(w * 0.06, h * 0.74), unit * 0.04, Alpha(Colors.White, 200), FontWeights.SemiBold);
                break;
        }
    }

    private static void Hills(DrawingContext dc, double w, double h, double y, Color color, int bumps, double height)
    {
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(new Point(0, h), true, true);
            ctx.LineTo(new Point(0, y), false, false);
            for (int i = 0; i < bumps; i++)
            {
                double x0 = w * i / bumps, x1 = w * (i + 1) / bumps;
                ctx.QuadraticBezierTo(new Point((x0 + x1) / 2, y - height * (i % 2 == 0 ? 1.4 : 0.8)), new Point(x1, y), true, true);
            }
            ctx.LineTo(new Point(w, h), false, false);
        }
        g.Freeze();
        dc.DrawGeometry(Solid(Hex(color)), null, g);
    }

    private static void Pine(DrawingContext dc, double x, double baseY, double size, Color color)
    {
        dc.DrawRectangle(Solid(Hex(Mix(color, Color.FromRgb(90, 60, 40), 0.6))), null, new Rect(x - size * 0.04, baseY - size * 0.18, size * 0.08, size * 0.2));
        for (int i = 0; i < 3; i++)
        {
            double top = baseY - size * (0.45 + i * 0.25), half = size * (0.3 - i * 0.07);
            dc.DrawGeometry(Solid(Hex(color)), null, Poly(new Point(x, top - size * 0.2), new Point(x + half, top + size * 0.12), new Point(x - half, top + size * 0.12)));
        }
    }

    private static void Loaf(DrawingContext dc, Point c, double s)
    {
        var crust = new RadialGradientBrush(Color.FromRgb(236, 170, 92), Color.FromRgb(160, 84, 34)) { GradientOrigin = new Point(0.4, 0.3) };
        crust.Freeze();
        dc.DrawEllipse(crust, null, c, s * 0.5, s * 0.26);
        var score = new Pen(Alpha(Color.FromRgb(255, 226, 170), 220), s * 0.025) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        score.Freeze();
        for (int i = -1; i <= 1; i++)
            dc.DrawLine(score, new Point(c.X + i * s * 0.2 - s * 0.07, c.Y + s * 0.08), new Point(c.X + i * s * 0.2 + s * 0.07, c.Y - s * 0.1));
    }

    private static void Croissant(DrawingContext dc, Point c, double s)
    {
        var fill = Solid("#D98E3E");
        for (int i = -2; i <= 2; i++)
        {
            double r = s * (0.22 - Math.Abs(i) * 0.04);
            dc.DrawEllipse(i % 2 == 0 ? fill : Solid("#C27A30"), null, new Point(c.X + i * s * 0.17, c.Y - (2 - Math.Abs(i)) * s * 0.05), r, r * 0.75);
        }
    }

    private static void Pill(DrawingContext dc, string label, Rect r, Color color)
    {
        dc.DrawRoundedRectangle(Solid(Hex(color)), null, r, r.Height / 2, r.Height / 2);
        var ft = Formatted(label, r.Height * 0.42, Brushes.White, FontWeights.Bold);
        if (ft.Width > r.Width * 0.86) ft.SetFontSize(r.Height * 0.42 * r.Width * 0.86 / ft.Width);
        dc.DrawText(ft, new Point(r.X + (r.Width - ft.Width) / 2, r.Y + (r.Height - ft.Height) / 2));
    }

    private static void Title(DrawingContext dc, string title, string? subtitle, Point at, double size, TextAlignment align, double maxWidth)
    {
        if (string.IsNullOrEmpty(title)) return;
        var ft = Formatted(title, size, Brushes.White, FontWeights.Black);
        if (ft.Width > maxWidth) ft.SetFontSize(size * maxWidth / ft.Width);
        dc.DrawText(ft, at);
        if (!string.IsNullOrEmpty(subtitle))
            Text(dc, subtitle, new Point(at.X, at.Y + ft.Height * 1.02), size * 0.36, Alpha(Colors.White, 220), FontWeights.SemiBold);
    }

    private static void Text(DrawingContext dc, string text, Point at, double size, Brush brush, FontWeight weight) =>
        dc.DrawText(Formatted(text, size, brush, weight), at);

    private static FormattedText Formatted(string text, double size, Brush brush, FontWeight weight) =>
        new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, weight, FontStretches.Normal), size, brush, 1.0);

    // ===== Subjects =====

    private static void Subject(DrawingContext dc, Project p, int frame, Color? tint, double opacity)
    {
        var pose = PoseAt(p, frame);
        var c = new Point(p.Width * pose.X, p.Height * pose.Y);
        if (opacity < 1) dc.PushOpacity(opacity);
        if (tint == null && p.Subject == SubjectKind.Ball)
        {
            // Contact shadow on the floor, smaller when the ball is high.
            double lift = (0.80 - pose.Y) / 0.58;
            double r = SubjectSize(p) * (0.55 - 0.25 * lift);
            dc.DrawEllipse(Alpha(Colors.Black, (byte)(70 - 40 * lift)), null, new Point(c.X, p.Height * 0.87), r, r * 0.18);
        }
        DrawSubject(dc, p, c, SubjectSize(p) * pose.Scale, pose, tint);
        if (opacity < 1) dc.Pop();
    }

    private static void DrawSubject(DrawingContext dc, Project p, Point c, double s, Pose pose, Color? tint)
    {
        Brush B(string hex) => tint is Color t ? Alpha(t, 255) : Solid(hex);
        Brush BC(Color col) => tint is Color t ? Alpha(t, 255) : Solid(Hex(col));
        var main = ParseColor(p.SubjectColor);
        if (pose.Rotation != 0) dc.PushTransform(new RotateTransform(pose.Rotation, c.X, c.Y));
        switch (p.Subject)
        {
            case SubjectKind.Ball:
            {
                double rx = s / 2 / Math.Sqrt(pose.Squash), ry = s / 2 * pose.Squash;
                var center = new Point(c.X, c.Y + (s / 2 - ry));
                dc.DrawEllipse(BC(main), null, center, rx, ry);
                if (tint == null)
                {
                    dc.DrawEllipse(Alpha(Mix(main, Colors.Black, 0.35), 120), null, new Point(center.X + rx * 0.12, center.Y + ry * 0.18), rx * 0.82, ry * 0.75);
                    dc.DrawEllipse(BC(main), null, new Point(center.X - rx * 0.06, center.Y - ry * 0.06), rx * 0.86, ry * 0.84);
                    dc.DrawEllipse(Alpha(Colors.White, 200), null, new Point(center.X - rx * 0.36, center.Y - ry * 0.4), rx * 0.2, ry * 0.13);
                }
                break;
            }
            case SubjectKind.Fox:
            {
                double swing = Math.Sin(pose.Phase) * 24;
                var dark = Mix(main, Colors.Black, 0.35);
                // Tail
                dc.PushTransform(new RotateTransform(-25 + Math.Sin(pose.Phase) * 8, c.X - s * 0.3, c.Y - s * 0.05));
                dc.DrawEllipse(BC(main), null, new Point(c.X - s * 0.48, c.Y - s * 0.14), s * 0.22, s * 0.09);
                dc.DrawEllipse(B("#FFF6EC"), null, new Point(c.X - s * 0.64, c.Y - s * 0.17), s * 0.07, s * 0.05);
                dc.Pop();
                // Back legs, body, front legs
                Leg(dc, new Point(c.X - s * 0.18, c.Y + s * 0.05), s, -swing, BC(dark));
                Leg(dc, new Point(c.X + s * 0.2, c.Y + s * 0.05), s, swing, BC(dark));
                dc.DrawEllipse(BC(main), null, new Point(c.X, c.Y - s * 0.02), s * 0.32, s * 0.17);
                dc.DrawEllipse(B("#FFF6EC"), null, new Point(c.X + s * 0.18, c.Y + s * 0.04), s * 0.12, s * 0.09);
                Leg(dc, new Point(c.X - s * 0.12, c.Y + s * 0.06), s, swing, BC(main));
                Leg(dc, new Point(c.X + s * 0.26, c.Y + s * 0.06), s, -swing, BC(main));
                // Head with ears and snout
                var head = new Point(c.X + s * 0.38, c.Y - s * 0.22);
                dc.DrawGeometry(BC(main), null, Poly(new Point(head.X - s * 0.1, head.Y - s * 0.06), new Point(head.X - s * 0.07, head.Y - s * 0.28), new Point(head.X + s * 0.02, head.Y - s * 0.1)));
                dc.DrawGeometry(BC(main), null, Poly(new Point(head.X + s * 0.02, head.Y - s * 0.08), new Point(head.X + s * 0.1, head.Y - s * 0.28), new Point(head.X + s * 0.14, head.Y - s * 0.04)));
                dc.DrawEllipse(BC(main), null, head, s * 0.15, s * 0.13);
                dc.DrawGeometry(B("#FFF6EC"), null, Poly(new Point(head.X + s * 0.02, head.Y + s * 0.02), new Point(head.X + s * 0.3, head.Y + s * 0.06), new Point(head.X + s * 0.04, head.Y + s * 0.12)));
                dc.DrawEllipse(B("#2A1A15"), null, new Point(head.X + s * 0.29, head.Y + s * 0.06), s * 0.025, s * 0.025);
                dc.DrawEllipse(B("#2A1A15"), null, new Point(head.X + s * 0.06, head.Y - s * 0.03), s * 0.022, s * 0.026);
                break;
            }
            case SubjectKind.Star:
            {
                if (tint == null)
                {
                    var glow = new RadialGradientBrush(Color.FromArgb(170, main.R, main.G, main.B), Color.FromArgb(0, main.R, main.G, main.B));
                    glow.Freeze();
                    dc.DrawEllipse(glow, null, c, s * 0.8, s * 0.8);
                }
                var pts = new Point[10];
                for (int i = 0; i < 10; i++)
                {
                    double a = -Math.PI / 2 + i * Math.PI / 5, r = i % 2 == 0 ? s * 0.5 : s * 0.2;
                    pts[i] = new Point(c.X + r * Math.Cos(a), c.Y + r * Math.Sin(a));
                }
                dc.DrawGeometry(BC(main), null, Poly(pts));
                if (tint == null) dc.DrawEllipse(Alpha(Colors.White, 230), null, c, s * 0.07, s * 0.07);
                break;
            }
            default:
            {
                double bw = s * 0.26, bh = s * 0.62;
                // Flame (flickers by frame)
                if (tint == null)
                {
                    double flick = 0.8 + 0.2 * Math.Abs(Math.Sin(pose.Phase * 1.7));
                    dc.DrawEllipse(Solid("#FF8A2A"), null, new Point(c.X, c.Y + bh * 0.62), bw * 0.34, bh * 0.36 * flick);
                    dc.DrawEllipse(Solid("#FFE06A"), null, new Point(c.X, c.Y + bh * 0.55), bw * 0.2, bh * 0.22 * flick);
                }
                // Fins
                var fin = BC(ParseColor("#E2453C"));
                dc.DrawGeometry(fin, null, Poly(new Point(c.X - bw / 2, c.Y + bh * 0.1), new Point(c.X - bw * 1.05, c.Y + bh * 0.5), new Point(c.X - bw / 2, c.Y + bh * 0.45)));
                dc.DrawGeometry(fin, null, Poly(new Point(c.X + bw / 2, c.Y + bh * 0.1), new Point(c.X + bw * 1.05, c.Y + bh * 0.5), new Point(c.X + bw / 2, c.Y + bh * 0.45)));
                // Body and nose
                dc.DrawRoundedRectangle(BC(main), null, new Rect(c.X - bw / 2, c.Y - bh / 2, bw, bh), bw * 0.4, bw * 0.4);
                dc.DrawGeometry(fin, null, Poly(new Point(c.X - bw / 2, c.Y - bh * 0.36), new Point(c.X, c.Y - bh * 0.86), new Point(c.X + bw / 2, c.Y - bh * 0.36)));
                if (tint == null)
                {
                    var rim = new Pen(Solid("#9AA6C8"), bw * 0.07);
                    rim.Freeze();
                    dc.DrawEllipse(Solid("#5CC8F0"), rim, new Point(c.X, c.Y - bh * 0.12), bw * 0.24, bw * 0.24);
                }
                break;
            }
        }
        if (pose.Rotation != 0) dc.Pop();
    }

    private static void Leg(DrawingContext dc, Point hip, double s, double angle, Brush brush)
    {
        dc.PushTransform(new RotateTransform(angle, hip.X, hip.Y));
        dc.DrawRoundedRectangle(brush, null, new Rect(hip.X - s * 0.035, hip.Y, s * 0.07, s * 0.26), s * 0.03, s * 0.03);
        dc.Pop();
    }

    private static Geometry Poly(params Point[] pts)
    {
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(pts[0], true, true);
            for (int i = 1; i < pts.Length; i++) ctx.LineTo(pts[i], true, true);
        }
        g.Freeze();
        return g;
    }

    private static Brush Alpha(Color c, byte a)
    {
        var b = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B));
        b.Freeze();
        return b;
    }

    public static Color Mix(Color a, Color b, double t) => Color.FromRgb(
        (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

    public static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
}
