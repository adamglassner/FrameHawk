namespace FrameHawk.Models;

/// <summary>Four made-up sample documents so the shell has something to show. The characters, people, places and
/// businesses are invented.</summary>
public static class SampleProjects
{
    // Layer outline colors, like Animate's.
    private const string Coral = "#E0642F", Blue = "#4E7BE8", Violet = "#8A63E0", Rose = "#D9547A", Mango = "#E8A23A",
        Sea = "#2FA39A", Lime = "#6FA83A", Slate = "#6B7A8F", Sand = "#C9A36B", Red = "#D63A3A";

    public static readonly Project PipWalk = Build(new Project
    {
        Title = "Pip the fox: walk cycle", FileName = "Pip walk cycle.fhanim", Kind = "Character", Color = Coral,
        Platform = "HTML5 Canvas", Width = 1920, Height = 1080, Fps = 24, Frames = 96, Playhead = 14,
        SkyTop = "#FFB677", SkyBottom = "#FFE9C7", Ground = "#7DA35A", Subject = SubjectKind.Fox, SubjectColor = "#E8692C",
        Starred = true, LastOpened = DateTime.Now.AddMinutes(-25),
        Description = "A cartoon fox walking through a forest: a parented rig with classic-tweened head and body, frame-by-frame legs and arms, a shape-tweened tail and parallax trees.",
        Selection = new("pip_body", "Pip body", LibraryKind.MovieClip, 812, 540, 296, 318, ["Drop Shadow"]),
    }, p =>
    {
        AddLibrary(p, ("Characters", LibraryKind.Folder, 0, "6 items", Slate, false),
            ("Pip body", LibraryKind.MovieClip, 1, "24 frames", Coral, true), ("Pip head", LibraryKind.Graphic, 1, "3 frames", Coral, true),
            ("Pip arm", LibraryKind.Graphic, 2, "12 frames", Coral, true), ("Pip legs", LibraryKind.Graphic, 1, "8 frames", Coral, true),
            ("Pip tail", LibraryKind.Graphic, 1, "Shape", Mango, true), ("Pip blink", LibraryKind.MovieClip, 1, "6 frames", Coral, true),
            ("Pine tree", LibraryKind.Graphic, 9, "1 frame", Lime, false), ("Forest backdrop.png", LibraryKind.Bitmap, 1, "3840 × 2160", Sea, false),
            ("Footsteps.wav", LibraryKind.Sound, 1, "0:04 · 44.1 kHz", Blue, false));
        AddScriptLayer(p, "Actions", LayerKind.Actions, Slate, (1, 95, SpanKind.Blank, null, "// Pip walk loop\nthis.walkSpeed = 4;"), (96, 1, SpanKind.Blank, null, "this.gotoAndPlay(\"walk\");"));
        AddLayer(p, "Labels", LayerKind.Labels, Red, spans: [Label(1, 24, "walk_in"), Label(25, 48, "walk"), Label(73, 24, "wave")]);
        AddLayer(p, "Pip", LayerKind.Folder, Coral);
        AddLayer(p, "Head", LayerKind.Normal, Coral, inFolder: true, parent: "Body", spans:
            [Tween(1, 12, SpanKind.ClassicTween, "Classic Ease"), Tween(13, 12, SpanKind.ClassicTween, "Classic Ease"), Tween(25, 24, SpanKind.ClassicTween, "Sine In Out"), Tween(49, 24, SpanKind.ClassicTween, "Sine In Out"), Key(73, 24)]);
        AddLayer(p, "Front arm", LayerKind.Normal, Rose, inFolder: true, parent: "Body", spans: FrameByFrame(1, 96, 2));
        AddLayer(p, "Body", LayerKind.Normal, Coral, inFolder: true, spans: [Motion(1, 96, 24, 48, 72)]);
        AddLayer(p, "Legs", LayerKind.Normal, Violet, inFolder: true, parent: "Body", spans: FrameByFrame(1, 96, 3));
        AddLayer(p, "Tail", LayerKind.Normal, Mango, inFolder: true, parent: "Body", spans: [Tween(1, 48, SpanKind.ShapeTween, "Quad In Out"), Tween(49, 48, SpanKind.ShapeTween, "Quad In Out")]);
        AddLayer(p, "Walk path", LayerKind.Guide, Sand, spans: [Key(1, 96)]);
        AddLayer(p, "Trees (parallax)", LayerKind.Normal, Lime, spans: [Tween(1, 96, SpanKind.ClassicTween, "None")]);
        AddLayer(p, "Forest backdrop", LayerKind.Normal, Sea, locked: true, spans: [Key(1, 96)]);
        AddLayer(p, "Footsteps.wav", LayerKind.Audio, Blue, spans: [Key(1, 96)]);
    });

    public static readonly Project BouncingBall = Build(new Project
    {
        Title = "Bouncing ball lesson", FileName = "Bouncing ball.fhanim", Kind = "Lesson", Color = Red,
        Platform = "Video & GIF", Width = 1280, Height = 720, Fps = 24, Frames = 48, Playhead = 18, OnionBefore = 4, OnionAfter = 4, OnionStep = 2,
        SkyTop = "#DCEBFA", SkyBottom = "#F8FBFF", Ground = "#B7C4D2", Subject = SubjectKind.Ball, SubjectColor = "#E2453C",
        Shared = true, LastOpened = DateTime.Now.AddHours(-5),
        Description = "The classic first animation exercise: a ball that falls, squashes on contact and bounces back up, with eased classic tweens, a shape-tweened shadow and an arc guide.",
        Selection = new("ball", "Ball", LibraryKind.Graphic, 520, 300, 120, 120, []),
    }, p =>
    {
        AddLibrary(p, ("Ball", LibraryKind.Graphic, 1, "3 frames", Red, false), ("Ball (squashed)", LibraryKind.Graphic, 2, "1 frame", Red, false),
            ("Shadow", LibraryKind.Graphic, 1, "Shape", Slate, false), ("Floor grid", LibraryKind.Bitmap, 1, "1280 × 720", Slate, false),
            ("Boing.wav", LibraryKind.Sound, 2, "0:01 · 48 kHz", Blue, false), ("Lesson font", LibraryKind.Font, 1, "Segoe UI Bold", Violet, false));
        AddLayer(p, "Notes", LayerKind.Labels, Red, spans: [Label(1, 12, "drop"), Label(13, 14, "contact"), Label(27, 22, "apex")]);
        AddLayer(p, "Ball", LayerKind.Normal, Red, spans:
            [Tween(1, 12, SpanKind.ClassicTween, "Quad In"), Key(13, 2), Tween(15, 12, SpanKind.ClassicTween, "Quad Out"), Tween(27, 12, SpanKind.ClassicTween, "Quad In"), Key(39, 2), Tween(41, 8, SpanKind.ClassicTween, "Quad Out")]);
        AddLayer(p, "Arc guide", LayerKind.Guide, Sand, spans: [Key(1, 48)]);
        AddLayer(p, "Shadow", LayerKind.Normal, Slate, spans: [Tween(1, 12, SpanKind.ShapeTween, "Quad In"), Tween(13, 14, SpanKind.ShapeTween, "Quad Out"), Tween(27, 22, SpanKind.ShapeTween, "Quad In Out")]);
        AddLayer(p, "Reference grid", LayerKind.Guide, Blue, hidden: true, spans: [Key(1, 48)]);
        AddLayer(p, "Floor", LayerKind.Normal, Sea, locked: true, spans: [Key(1, 48)]);
        AddLayer(p, "Boing.wav", LayerKind.Audio, Blue, spans: [Blank(1, 12), Key(13, 26), Key(39, 10)]);
    });

    public static readonly Project BakeryBanner = Build(new Project
    {
        Title = "Lumen Bakery web banner", FileName = "Lumen Bakery 300x250.fhanim", Kind = "Banner", Color = Mango,
        Platform = "HTML5 Canvas", Width = 300, Height = 250, Fps = 24, Frames = 120, Playhead = 40, OnionBefore = 2, OnionAfter = 2, OnionStep = 4,
        SkyTop = "#7A3E1D", SkyBottom = "#E9A35C", Ground = "#5A2C14", Subject = SubjectKind.Star, SubjectColor = "#FFD45A",
        Caption = "Fresh at 7 AM", Subcaption = "Lumen Bakery · Oak Street",
        Starred = true, Shared = true, LastOpened = DateTime.Now.AddDays(-1).AddHours(-2),
        Description = "A five-second ad banner for a made-up bakery: a masked photo slow-zooms, the headline slides in, a sparkle twinkles and a \"See the menu\" button pops up, published as HTML5 Canvas.",
        Selection = new("sparkle", "Sparkle", LibraryKind.MovieClip, 228, 54, 40, 40, ["Glow"], "Brightness 20%", "Add"),
    }, p =>
    {
        AddLibrary(p, ("CTA button", LibraryKind.Button, 1, "Up · Over · Down · Hit", Coral, false), ("Sparkle", LibraryKind.MovieClip, 1, "12 frames", Mango, false),
            ("Croissant", LibraryKind.Graphic, 1, "1 frame", Sand, false), ("Lumen logo", LibraryKind.Graphic, 1, "1 frame", Mango, false),
            ("Bread photo.jpg", LibraryKind.Bitmap, 1, "1200 × 1000", Sand, false), ("Headline font", LibraryKind.Font, 2, "Georgia Bold", Violet, false));
        AddScriptLayer(p, "Actions", LayerKind.Actions, Slate, (1, 119, SpanKind.Blank, null, "this.loops = (this.loops || 0) + 1;"), (120, 1, SpanKind.Blank, null, "if (this.loops >= 3) this.stop();"));
        AddLayer(p, "Labels", LayerKind.Labels, Red, spans: [Label(1, 30, "intro"), Label(31, 60, "offer"), Label(91, 30, "cta")]);
        AddLayer(p, "CTA button", LayerKind.Normal, Coral, spans: [Blank(1, 90), Motion(91, 30, 100, 110)]);
        AddLayer(p, "Headline", LayerKind.Normal, Violet, spans: [Blank(1, 30), Tween(31, 20, SpanKind.ClassicTween, "Back Out"), Key(51, 70)]);
        AddLayer(p, "Sparkle", LayerKind.Normal, Mango, spans: [Motion(1, 120, 30, 60, 90)]);
        AddLayer(p, "Croissant", LayerKind.Normal, Sand, spans: [Tween(1, 30, SpanKind.ClassicTween, "Quad Out"), Key(31, 90)]);
        AddLayer(p, "Logo", LayerKind.Normal, Mango, spans: [Key(1, 120)]);
        AddLayer(p, "Photo mask", LayerKind.Mask, Rose, locked: true, spans: [Key(1, 120)]);
        AddLayer(p, "Bread photo", LayerKind.Masked, Sand, locked: true, spans: [Tween(1, 120, SpanKind.ClassicTween, "None")]);
        AddLayer(p, "Background", LayerKind.Normal, Slate, locked: true, spans: [Key(1, 120)]);
    });

    public static readonly Project RocketMenu = Build(new Project
    {
        Title = "Rocket Ranger title menu", FileName = "Rocket Ranger menu.fhanim", Kind = "Interactive", Color = Blue,
        Platform = "HTML5 Canvas", Width = 1280, Height = 720, Fps = 30, Frames = 60, Playhead = 22, OnionBefore = 3, OnionAfter = 2, OnionStep = 3,
        SkyTop = "#070B24", SkyBottom = "#25205A", Ground = "#3A2E78", Subject = SubjectKind.Rocket, SubjectColor = "#F2F4FA",
        Caption = "ROCKET RANGER", Subcaption = "Press Start",
        LastOpened = DateTime.Now.AddDays(-3),
        Description = "The animated title menu for a made-up browser game: the rocket flies in, the camera eases into place and Play and Options buttons wired up with JavaScript slide on.",
        Selection = new("rocket_mc", "Rocket", LibraryKind.MovieClip, 640, 300, 180, 260, ["Glow", "Bevel"]),
    }, p =>
    {
        p.Scenes.Add("Credits");
        AddLibrary(p, ("Buttons", LibraryKind.Folder, 0, "2 items", Slate, false), ("Play button", LibraryKind.Button, 1, "Up · Over · Down · Hit", Coral, true),
            ("Options button", LibraryKind.Button, 1, "Up · Over · Down · Hit", Coral, true), ("Rocket", LibraryKind.MovieClip, 1, "8 frames", Blue, false),
            ("Rocket flame", LibraryKind.MovieClip, 1, "4 frames", Mango, false), ("Star field", LibraryKind.Graphic, 2, "1 frame", Violet, false),
            ("Title logo", LibraryKind.Graphic, 1, "1 frame", Sea, false), ("Menu music.mp3", LibraryKind.Sound, 1, "1:12 · 44.1 kHz", Blue, false));
        AddScriptLayer(p, "Actions", LayerKind.Actions, Slate, (1, 30, SpanKind.Blank, null, "// intro plays once"), (31, 30, SpanKind.Blank, null, "this.stop();\nthis.playBtn.on(\"click\", startGame);"));
        AddLayer(p, "Labels", LayerKind.Labels, Red, spans: [Label(1, 30, "intro"), Label(31, 30, "menu")]);
        AddLayer(p, "Camera", LayerKind.Camera, Slate, spans: [Tween(1, 30, SpanKind.ClassicTween, "Cubic Out"), Key(31, 30)]);
        AddLayer(p, "Play button", LayerKind.Normal, Coral, spans: [Blank(1, 30), Tween(31, 10, SpanKind.ClassicTween, "Back Out"), Key(41, 20)]);
        AddLayer(p, "Options button", LayerKind.Normal, Coral, spans: [Blank(1, 34), Tween(35, 10, SpanKind.ClassicTween, "Back Out"), Key(45, 16)]);
        AddLayer(p, "Title", LayerKind.Normal, Sea, spans: [Motion(1, 30, 10, 20), Key(31, 30)]);
        AddLayer(p, "Rocket", LayerKind.Normal, Blue, spans: [Motion(1, 60, 15, 30, 45)]);
        AddLayer(p, "Rocket flame", LayerKind.Normal, Mango, parent: "Rocket", spans: FrameByFrame(1, 60, 2));
        AddLayer(p, "Stars (far)", LayerKind.Normal, Violet, spans: [Tween(1, 60, SpanKind.ClassicTween, "None")]);
        AddLayer(p, "Space background", LayerKind.Normal, Slate, locked: true, spans: [Key(1, 60)]);
        AddLayer(p, "Menu music.mp3", LayerKind.Audio, Blue, spans: [Key(1, 60)]);
    });

    public static readonly Project[] All = [PipWalk, BouncingBall, BakeryBanner, RocketMenu];

    /// <summary>Most recently opened first.</summary>
    public static IEnumerable<Project> Recent => All.OrderByDescending(p => p.LastOpened);

    private static Project Build(Project p, Action<Project> fill)
    {
        fill(p);
        return p;
    }

    private static void AddLibrary(Project p, params (string Name, LibraryKind Kind, int Uses, string Detail, string Color, bool InFolder)[] items)
    {
        foreach (var i in items) p.Library.Add(new LibraryItem { Name = i.Name, Kind = i.Kind, Uses = i.Uses, Detail = i.Detail, Color = i.Color, InFolder = i.InFolder });
    }

    private static FrameSpan Key(int start, int length) => new() { Start = start, Length = length };
    private static FrameSpan Blank(int start, int length) => new() { Start = start, Length = length, Kind = SpanKind.Blank };
    private static FrameSpan Tween(int start, int length, SpanKind kind, string ease) => new() { Start = start, Length = length, Kind = kind, Ease = ease };
    private static FrameSpan Motion(int start, int length, params int[] keys) => new() { Start = start, Length = length, Kind = SpanKind.MotionTween, Ease = "None", PropertyKeys = keys };
    private static FrameSpan Label(int start, int length, string label) => new() { Start = start, Length = length, Kind = SpanKind.Blank, Label = label };

    /// <summary>Frame-by-frame animation: a new keyframe every <paramref name="every"/> frames.</summary>
    private static FrameSpan[] FrameByFrame(int start, int end, int every)
    {
        var spans = new List<FrameSpan>();
        for (int f = start; f <= end; f += every) spans.Add(Key(f, Math.Min(every, end - f + 1)));
        return [.. spans];
    }

    private static void AddScriptLayer(Project p, string name, LayerKind kind, string color, params (int Start, int Length, SpanKind Kind, string? Label, string? Script)[] spans)
    {
        var layer = new Layer { Name = name, Kind = kind, Color = color };
        foreach (var s in spans) layer.Spans.Add(new FrameSpan { Start = s.Start, Length = s.Length, Kind = s.Kind, Label = s.Label, Script = s.Script });
        p.Layers.Add(layer);
    }

    private static void AddLayer(Project p, string name, LayerKind kind, string color, bool inFolder = false, string? parent = null, bool locked = false, bool hidden = false, FrameSpan[]? spans = null)
    {
        var layer = new Layer { Name = name, Kind = kind, Color = color, InFolder = inFolder, Parent = parent, Locked = locked, Hidden = hidden };
        if (spans != null) layer.Spans.AddRange(spans);
        p.Layers.Add(layer);
    }
}
