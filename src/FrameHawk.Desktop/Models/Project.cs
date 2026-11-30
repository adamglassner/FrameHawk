namespace FrameHawk.Models;

/// <summary>What kind of item sits in the Library, like the item types in Adobe Animate.</summary>
public enum LibraryKind { MovieClip, Graphic, Button, Bitmap, Sound, Font, Video, Folder }

/// <summary>An item in the Library: a symbol (movie clip, graphic or button), a bitmap, a sound, a font, a video or a folder.</summary>
public sealed class LibraryItem
{
    public required string Name { get; init; }
    public required LibraryKind Kind { get; init; }
    /// <summary>How many times the item is used in the document.</summary>
    public int Uses { get; init; }
    /// <summary>"12 frames", "1024 × 768", "0:04 · 44.1 kHz"…</summary>
    public string Detail { get; init; } = "";
    /// <summary>Swatch tint (hex).</summary>
    public string Color { get; init; } = "#E0642F";
    /// <summary>Inside a Library folder (drawn indented).</summary>
    public bool InFolder { get; init; }

    public bool IsSymbol => Kind is LibraryKind.MovieClip or LibraryKind.Graphic or LibraryKind.Button;

    public string Glyph => Kind switch
    {
        LibraryKind.MovieClip => Ic.Filmstrip,
        LibraryKind.Graphic => Ic.Shapes,
        LibraryKind.Button => Ic.Cursor,
        LibraryKind.Bitmap => Ic.Image,
        LibraryKind.Sound => Ic.Music,
        LibraryKind.Font => Ic.Text,
        LibraryKind.Video => Ic.VideoClip,
        _ => Ic.Folder,
    };

    public string KindText => Kind switch
    {
        LibraryKind.MovieClip => "Movie clip",
        _ => Kind.ToString(),
    };
}

/// <summary>What a layer is, like the layer types in Animate's timeline.</summary>
public enum LayerKind { Normal, Folder, Guide, Mask, Masked, Camera, Audio, Actions, Labels }

/// <summary>What fills a run of frames: a static keyframe held over frames, an empty (blank) keyframe, or a tween.</summary>
public enum SpanKind { Static, Blank, ClassicTween, MotionTween, ShapeTween }

/// <summary>A run of frames on a layer. It always starts with a keyframe (blank keyframes are hollow dots).</summary>
public sealed class FrameSpan
{
    /// <summary>First frame, counting from 1 like Animate.</summary>
    public required int Start { get; init; }
    public required int Length { get; init; }
    public SpanKind Kind { get; init; } = SpanKind.Static;
    /// <summary>Frame label on the span's keyframe (Labels layers).</summary>
    public string? Label { get; init; }
    /// <summary>The keyframe has code on it (the little "a" in Animate).</summary>
    public string? Script { get; init; }
    /// <summary>Ease on a tween ("Classic Ease", "Quad In Out"…).</summary>
    public string? Ease { get; init; }
    /// <summary>Property keyframes inside a motion tween (frame numbers), drawn as small diamonds.</summary>
    public int[] PropertyKeys { get; init; } = [];

    public int End => Start + Length - 1;
    public bool IsTween => Kind is SpanKind.ClassicTween or SpanKind.MotionTween or SpanKind.ShapeTween;
    /// <summary>The span's own keyframe plus any property keyframes inside a motion tween.</summary>
    public int KeyframeCount => 1 + PropertyKeys.Length;

    public string KindText => Kind switch
    {
        SpanKind.ClassicTween => "Classic tween",
        SpanKind.MotionTween => "Motion tween",
        SpanKind.ShapeTween => "Shape tween",
        SpanKind.Blank => "Blank keyframe",
        _ => "Keyframe",
    };
}

/// <summary>A timeline layer: its type, outline color, switches and frame spans.</summary>
public sealed class Layer
{
    public required string Name { get; init; }
    public LayerKind Kind { get; init; } = LayerKind.Normal;
    /// <summary>Outline color (hex), shown as the square at the end of the layer row.</summary>
    public string Color { get; init; } = "#E0642F";
    public bool Hidden { get; init; }
    public bool Locked { get; init; }
    /// <summary>Indented under the folder layer above it.</summary>
    public bool InFolder { get; init; }
    /// <summary>Parent layer (layer parenting), or null.</summary>
    public string? Parent { get; init; }
    public List<FrameSpan> Spans { get; } = [];

    public int KeyframeCount => Spans.Sum(s => s.KeyframeCount);
    public int TweenCount => Spans.Count(s => s.IsTween);
    public int LastFrame => Spans.Count == 0 ? 0 : Spans.Max(s => s.End);
    public bool HasArt => Kind is LayerKind.Normal or LayerKind.Masked or LayerKind.Mask or LayerKind.Guide;

    public string Glyph => Kind switch
    {
        LayerKind.Folder => Ic.Folder,
        LayerKind.Guide => Ic.Ruler,
        LayerKind.Mask => Ic.Mask,
        LayerKind.Masked => Ic.Layer,
        LayerKind.Camera => Ic.Camera,
        LayerKind.Audio => Ic.Music,
        LayerKind.Actions => Ic.Code,
        LayerKind.Labels => Ic.Flag,
        _ => Ic.Layer,
    };

    public string KindText => Kind switch
    {
        LayerKind.Normal => "Layer",
        LayerKind.Guide => "Guide layer",
        LayerKind.Mask => "Mask layer",
        LayerKind.Masked => "Masked layer",
        LayerKind.Folder => "Layer folder",
        LayerKind.Camera => "Camera layer",
        LayerKind.Audio => "Sound layer",
        LayerKind.Actions => "Actions layer",
        _ => "Frame labels layer",
    };
}

/// <summary>The object picked on the stage, shown in the Properties panel.</summary>
public sealed record StageSelection(string InstanceName, string Symbol, LibraryKind Kind, double X, double Y, double Width, double Height, string[] Filters, string ColorEffect = "None", string Blend = "Normal");

/// <summary>What's animated on the stage of a sample document (drawn with onion skins in the shell).</summary>
public enum SubjectKind { Fox, Ball, Star, Rocket }

/// <summary>An animation document with its Library and timeline. The shell only shows these; drawing and animating are
/// coming soon.</summary>
public sealed class Project
{
    public required string Title { get; init; }
    public required string FileName { get; init; }
    /// <summary>"Character", "Lesson", "Banner" or "Interactive", used by the Documents filters.</summary>
    public required string Kind { get; init; }
    /// <summary>Document type: "HTML5 Canvas", "Video & GIF"…</summary>
    public string Platform { get; init; } = "HTML5 Canvas";
    public int Width { get; init; } = 1920;
    public int Height { get; init; } = 1080;
    public double Fps { get; init; } = 24;
    /// <summary>Length of the main timeline, in frames.</summary>
    public int Frames { get; init; } = 48;
    public string Color { get; init; } = "#E0642F";
    /// <summary>Stage art: sky gradient (top, bottom) and ground color.</summary>
    public string SkyTop { get; init; } = "#9AD8FF";
    public string SkyBottom { get; init; } = "#E8F7FF";
    public string Ground { get; init; } = "#7FB069";
    public SubjectKind Subject { get; init; } = SubjectKind.Ball;
    public string SubjectColor { get; init; } = "#E0642F";
    /// <summary>Title drawn on the stage (optional).</summary>
    public string Caption { get; init; } = "";
    public string Subcaption { get; init; } = "";
    public bool Starred { get; init; }
    public bool Shared { get; init; }
    public DateTime LastOpened { get; init; }
    public string Description { get; init; } = "";
    /// <summary>Frame the playhead sits on when the document opens (1-based).</summary>
    public int Playhead { get; init; } = 1;
    /// <summary>Onion skin range: frames shown before and after the playhead.</summary>
    public int OnionBefore { get; init; } = 3;
    public int OnionAfter { get; init; } = 3;
    /// <summary>Gap between the onion skins, in frames.</summary>
    public int OnionStep { get; init; } = 2;
    public List<string> Scenes { get; } = ["Scene 1"];
    public List<LibraryItem> Library { get; } = [];
    /// <summary>Layers, top first, as in the timeline.</summary>
    public List<Layer> Layers { get; } = [];
    public StageSelection? Selection { get; init; }

    public int LayerCount => Layers.Count;
    public int KeyframeCount => Layers.Sum(l => l.KeyframeCount);
    public int TweenCount => Layers.Sum(l => l.TweenCount);
    public int SymbolCount => Library.Count(i => i.IsSymbol);
    public IEnumerable<(int Frame, string Name)> Labels =>
        Layers.SelectMany(l => l.Spans).Where(s => s.Label != null).Select(s => (s.Start, s.Label!)).OrderBy(x => x.Start);
    public double Duration => Frames / Fps;
    public bool Vertical => Height > Width;

    public string SizeText => $"{Width} × {Height}";
    public string FormatText => $"{SizeText} · {Fps:0.##} fps";
    public string DurationText => Timecode.Seconds(Duration);
    public string FramesText => $"{Frames} frames";
    public string LayersText => LayerCount == 1 ? "1 layer" : $"{LayerCount} layers";
    public string KeyframesText => KeyframeCount == 1 ? "1 keyframe" : $"{KeyframeCount} keyframes";
}

public static class Timecode
{
    /// <summary>Time of a frame (1-based) in seconds: frame 1 is 0 s.</summary>
    public static double TimeOf(int frame, double fps) => Math.Max(0, frame - 1) / fps;

    /// <summary>"2.5s", like the elapsed time under Animate's timeline.</summary>
    public static string Seconds(double seconds) => $"{Math.Max(0, seconds):0.0}s";

    /// <summary>"0:00:03:14" (hours, minutes, seconds, frames).</summary>
    public static string Full(double seconds, double fps)
    {
        if (seconds < 0) seconds = 0;
        int frames = (int)Math.Round((seconds - Math.Floor(seconds)) * fps);
        int whole = (int)Math.Floor(seconds);
        if (frames >= (int)Math.Round(fps)) { frames = 0; whole++; }
        return $"{whole / 3600}:{whole / 60 % 60:00}:{whole % 60:00}:{frames:00}";
    }

    /// <summary>"0:12" or "1:02:03".</summary>
    public static string Short(double seconds)
    {
        int s = (int)Math.Round(Math.Max(0, seconds));
        return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
    }
}

public static class When
{
    public static string Ago(DateTime d)
    {
        var span = DateTime.Now - d;
        if (span.TotalMinutes < 1) return "Just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} min ago";
        if (d.Date == DateTime.Today) return "Today, " + d.ToString("h:mm tt");
        if (d.Date == DateTime.Today.AddDays(-1)) return "Yesterday, " + d.ToString("h:mm tt");
        if (span.TotalDays < 7) return d.ToString("dddd, h:mm tt");
        return d.Year == DateTime.Today.Year ? d.ToString("MMM d") : d.ToString("MMM d, yyyy");
    }
}
