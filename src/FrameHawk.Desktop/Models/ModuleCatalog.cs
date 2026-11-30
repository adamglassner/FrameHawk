namespace FrameHawk.Models;

/// <summary>
/// Every section of FrameHawk. Home, Stage and Documents have their own preview pages; everything else uses the
/// generic ComingSoonView built from this data. Add a module here and it appears in the sidebar automatically.
/// </summary>
public static class ModuleCatalog
{
    public static readonly ModuleInfo Home = new()
    {
        Key = "home", Title = "Home", Glyph = Ic.Home, IsComingSoon = false,
        Tagline = "Recent documents, new-document presets and what's in this preview.",
    };

    public static readonly ModuleInfo Editor = new()
    {
        Key = "editor", Title = "Stage", Glyph = Ic.Filmstrip, IsComingSoon = false,
        Tagline = "The workspace: Tools, the stage with onion skins, Properties, the Library and the timeline.",
    };

    public static readonly ModuleInfo Projects = new()
    {
        Key = "projects", Title = "Documents", Glyph = Ic.Folder, IsComingSoon = false,
        Tagline = "Every document you've worked on, plus presets for new ones.",
    };

    public static readonly IReadOnlyList<ModuleInfo> Sidebar =
    [
        Home,
        Editor,
        Projects,
        new()
        {
            Key = "drawing", Title = "Drawing & paint", Glyph = Ic.Brush,
            Tagline = "Vector drawing with brushes, shapes, the pen and color.",
            Description = "Draw straight onto the stage in vector: pressure- and tilt-sensitive paint and fluid brushes, art and pattern brushes, the pencil, pen, line, rectangle, oval and polystar tools, and the width tool for hand-drawn strokes. Merge or object drawing modes, gradients and bitmap fills, swatches and color themes, and a light table for tracing round it out. Art can come over from PixelHawk and VectorHawk too.",
            PrimaryAction = "New drawing",
            Kpis = ["Shapes", "Brushes", "Swatches"],
            Columns = ["Brush or swatch", "Kind", "Used in", "Changed"],
            Features =
            [
                "Paint and fluid brushes with pressure and tilt",
                "Art, pattern and custom vector brushes",
                "Pen, pencil, line, rectangle, oval and polystar",
                "Width tool for variable-width strokes",
                "Merge and object drawing modes",
                "Linear and radial gradients, bitmap fills",
                "Swatches, color themes and the eyedropper",
                "Import from VectorHawk, PixelHawk, SVG and PSD",
            ],
        },
        new()
        {
            Key = "symbols", Title = "Symbols & library", Glyph = Ic.Stack,
            Tagline = "Movie clips, graphics and buttons you can reuse.",
            Description = "Turn any drawing into a symbol and reuse it across the document: movie clips with their own timelines, graphic symbols that play in step with the main timeline (with frame pickers for lip sync and expressions), and buttons with up, over, down and hit states. Edit in place, swap symbols, keep them tidy in Library folders, share them between documents and save favorites to the Assets panel.",
            PrimaryAction = "New symbol",
            Kpis = ["Symbols", "Instances", "Folders"],
            Columns = ["Name", "Type", "Use count", "Changed"],
            Features =
            [
                "Movie clip, graphic and button symbols",
                "Nested timelines and edit-in-place",
                "Frame picker for graphic symbols",
                "Swap symbols and break apart",
                "Library folders, search and use counts",
                "Shared libraries between documents",
                "Assets panel with ready-made props and characters",
            ],
        },
        new()
        {
            Key = "tweens", Title = "Tweens & easing", Glyph = Ic.Keyframe,
            Tagline = "Classic, motion and shape tweens with eases.",
            Description = "Let FrameHawk fill in the frames between keyframes: classic tweens for symbols, motion tweens that keyframe each property on its own, and shape tweens that morph one drawing into another with shape hints. Shape the movement with ease presets or your own curves, follow motion guides with orient-to-path, and fine-tune every property in the motion editor. The Stage page already shows the sample tweens on the timeline.",
            PrimaryAction = "Create tween",
            Kpis = ["Tweens", "Eases", "Guides"],
            Columns = ["Tween", "Layer", "Frames", "Ease"],
            Features =
            [
                "Classic tweens",
                "Motion tweens with property keyframes",
                "Shape tweens with shape hints",
                "Ease presets and custom ease curves",
                "Motion editor with a graph for each property",
                "Motion guides with orient to path",
                "Copy and paste motion",
                "Save motion as a preset",
            ],
        },
        new()
        {
            Key = "framebyframe", Title = "Frame-by-frame", Glyph = Ic.Images,
            Tagline = "Hand-drawn animation with onion skins and a light table.",
            Description = "Draw animation one frame at a time the traditional way: add keyframes and blank keyframes with F6 and F7, see earlier frames in blue and later ones in green with onion skinning, trace with the light table, flip back and forth through frames, convert a span to keyframes, and set how long each drawing holds (on ones, twos or threes).",
            PrimaryAction = "Add keyframe",
            Kpis = ["Keyframes", "Drawings", "Holds"],
            Columns = ["Frame", "Layer", "Drawing", "Changed"],
            Features =
            [
                "Keyframes, blank keyframes and frames (F6, F7, F5)",
                "Onion skin with past and future colors",
                "Onion skin outlines and adjustable range",
                "Light table and reference layers",
                "Animate on ones, twos or threes",
                "Convert to keyframes and reverse frames",
                "Flip between frames with the comma and period keys",
            ],
        },
        new()
        {
            Key = "rigging", Title = "Character rigging", Glyph = Ic.Person,
            Tagline = "Bones, layer parenting, asset warp and lip sync.",
            Description = "Rig characters so they're quick to pose: parent layers so a forearm follows the upper arm, link symbols or shapes with bones for inverse kinematics, bend drawings and bitmaps with Asset Warp pins, and swap mouth shapes automatically to match a voice track with auto lip-sync. The Pip sample already uses layer parenting.",
            PrimaryAction = "New rig",
            Kpis = ["Rigs", "Bones", "Parented layers"],
            Columns = ["Rig", "Character", "Type", "Changed"],
            Features =
            [
                "Layer parenting",
                "Bone tool with inverse kinematics",
                "Asset Warp pins for drawings and bitmaps",
                "Joint limits and springs",
                "Auto lip-sync from a voice track",
                "Character libraries and pose presets",
            ],
        },
        new()
        {
            Key = "camera", Title = "Camera & depth", Glyph = Ic.Camera,
            Tagline = "A virtual camera, layer depth and 3D rotation.",
            Description = "Frame your scene with a virtual camera that pans, zooms and rotates, push layers back and forth with layer depth for natural parallax, and rotate movie clips in 3D. Tween the camera like any other layer, attach layers so they stay put on screen, and add color effects and filters to the camera view.",
            PrimaryAction = "Add camera",
            Kpis = ["Cameras", "Depth layers", "3D clips"],
            Columns = ["Camera or layer", "Scene", "Depth", "Changed"],
            Features =
            [
                "Virtual camera: pan, zoom and rotate",
                "Layer depth for parallax",
                "Attach layers to the camera",
                "3D rotation and translation for movie clips",
                "Camera color effects and filters",
            ],
        },
        new()
        {
            Key = "sound", Title = "Sound & lip sync", Glyph = Ic.Music,
            Tagline = "Music, voices and sound effects on the timeline.",
            Description = "Put sounds on their own layers and see the waveform in the frames, sync them as stream (locked to the frames, for lip sync and music) or event sounds (for clicks and pops), loop them, trim them and fade them in and out. Recordings can go across from WaveHawk, and voice tracks drive auto lip-sync.",
            PrimaryAction = "Import sound",
            Kpis = ["Sounds", "Sound layers", "Voice tracks"],
            Columns = ["Sound", "Layer", "Sync", "Length"],
            Features =
            [
                "Sound layers with waveforms",
                "Stream and event sync",
                "Loop, trim, fade and volume envelopes",
                "Scrub audio while moving the playhead",
                "Auto lip-sync",
                "Send to and from WaveHawk",
            ],
        },
        new()
        {
            Key = "code", Title = "Interactivity & code", Glyph = Ic.Code,
            Tagline = "Buttons, actions and JavaScript for interactive work.",
            Description = "Make animations people can click and play: write JavaScript on keyframes in the Actions panel (the little \"a\" on the timeline), use code snippets to wire buttons, stop and go to frame labels, add components like video players and form controls, and preview it in the browser with Test Movie. Good for games, e-learning and interactive ads.",
            PrimaryAction = "Add action",
            Kpis = ["Scripts", "Buttons", "Labels"],
            Columns = ["Script", "Frame", "Layer", "Changed"],
            Features =
            [
                "Actions panel with JavaScript and code hints",
                "Code snippets for buttons, timelines and events",
                "Frame labels and gotoAndPlay",
                "Components: video player, buttons and forms",
                "Test Movie in the browser (Ctrl+Enter)",
                "Debugging with the console",
            ],
        },
        new()
        {
            Key = "publish", Title = "Publish & export", Glyph = Ic.Export,
            Tagline = "HTML5 Canvas, video, GIFs, sprite sheets and more.",
            Description = "Publish to HTML5 Canvas for the web and ad networks, export MP4 and ProRes video, animated GIFs and WebP, PNG sequences and sprite sheets for games, SVG and Lottie for apps, and WebGL glTF. Publish settings are saved per document, and a finished animation can go straight to ClipHawk or FlowHawk.",
            PrimaryAction = "Publish",
            Kpis = ["Published", "Exports", "Profiles"],
            Columns = ["Output", "Document", "Format", "Published"],
            Features =
            [
                "HTML5 Canvas with ad-network templates",
                "MP4 (H.264) and ProRes video",
                "Animated GIF and WebP",
                "PNG sequences and sprite sheets",
                "SVG and Lottie",
                "WebGL glTF",
                "Publish profiles per document",
                "Send to ClipHawk and FlowHawk",
            ],
        },
    ];

    public static readonly ModuleInfo Settings = new()
    {
        Key = "settings", Title = "Settings", Glyph = Ic.Settings,
        Tagline = "Appearance, drawing, timeline, shortcuts and more.",
        Description = "Choose light or dark mode, pen and tablet pressure settings, drawing preferences (smoothing, snapping, connect lines), timeline options like frame size, span-based selection and onion skin colors, auto-save and recovery, default document settings, keyboard shortcuts (with an Adobe Animate layout) and make FrameHawk the default app for its documents.",
        PrimaryAction = "Save",
        Columns = ["Setting", "Value"],
        Features =
        [
            "Light, dark or match Windows",
            "Pen and tablet pressure",
            "Drawing smoothing and snapping",
            "Timeline frame size and onion skin colors",
            "Auto-save and document recovery",
            "Default document settings",
            "Keyboard shortcuts with an Adobe Animate layout",
            "Default app for FrameHawk documents",
        ],
    };

    public static IEnumerable<ModuleInfo> All => Sidebar.Append(Settings);

    public static ModuleInfo? Find(string key) => All.FirstOrDefault(m => m.Key == key);
}
