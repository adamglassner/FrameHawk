using InputKey = System.Windows.Input.Key;

namespace FrameHawk.Models;

/// <summary>A tool in the Tools panel. In the shell every tool can be picked, but working with it is coming soon.</summary>
public sealed class ToolInfo
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string Glyph { get; init; }
    /// <summary>Single-key shortcut (V for Selection, Y for the Paint Brush, like Animate). None for tools without one.</summary>
    public InputKey Shortcut { get; init; } = InputKey.None;
    public string Hint { get; init; } = "";

    public string Tooltip => Shortcut == InputKey.None ? $"{Name}\n{Hint}" : $"{Name} ({Shortcut})\n{Hint}";
}

public static class Tools
{
    public static readonly ToolInfo Selection = new() { Key = "select", Name = "Selection", Glyph = Ic.Cursor, Shortcut = InputKey.V, Hint = "Select, move and reshape objects on the stage." };

    /// <summary>In the Tools panel's order, top to bottom, two to a row.</summary>
    public static readonly IReadOnlyList<ToolInfo> All =
    [
        Selection,
        new() { Key = "subselect", Name = "Subselection", Glyph = Ic.Select, Shortcut = InputKey.A, Hint = "Select and drag the anchor points and handles of a path." },
        new() { Key = "transform", Name = "Free Transform", Glyph = Ic.Resize, Shortcut = InputKey.Q, Hint = "Scale, rotate and skew objects, and move their transformation point." },
        new() { Key = "warp", Name = "Asset Warp", Glyph = Ic.Pin, Shortcut = InputKey.W, Hint = "Pin a drawing or bitmap and bend it like a puppet." },
        new() { Key = "lasso", Name = "Lasso", Glyph = Ic.Lasso, Shortcut = InputKey.L, Hint = "Draw around part of a shape to select it." },
        new() { Key = "pen", Name = "Pen", Glyph = Ic.Pen, Shortcut = InputKey.P, Hint = "Draw precise straight and curved paths." },
        new() { Key = "text", Name = "Text", Glyph = Ic.Text, Shortcut = InputKey.T, Hint = "Click the stage to add static, dynamic or input text." },
        new() { Key = "line", Name = "Line", Glyph = Ic.Curves, Shortcut = InputKey.N, Hint = "Drag to draw straight lines." },
        new() { Key = "rect", Name = "Rectangle", Glyph = Ic.Square, Shortcut = InputKey.R, Hint = "Draw rectangles and rounded rectangles as shapes or objects." },
        new() { Key = "oval", Name = "Oval", Glyph = Ic.Circle, Shortcut = InputKey.O, Hint = "Draw ovals, circles, pie wedges and rings." },
        new() { Key = "pencil", Name = "Pencil", Glyph = Ic.Pencil, Shortcut = InputKey.None, Hint = "Draw freehand lines, straightened or smoothed (Shift+Y)." },
        new() { Key = "brush", Name = "Paint Brush", Glyph = Ic.Brush, Shortcut = InputKey.Y, Hint = "Paint vector strokes with art, pattern and pressure brushes." },
        new() { Key = "fluid", Name = "Fluid Brush", Glyph = Ic.Paint, Shortcut = InputKey.B, Hint = "Paint filled strokes that thin and thicken with pressure and speed." },
        new() { Key = "width", Name = "Width", Glyph = Ic.Slip, Shortcut = InputKey.U, Hint = "Drag along a stroke to make it thicker or thinner in places." },
        new() { Key = "bone", Name = "Bone", Glyph = Ic.Person, Shortcut = InputKey.M, Hint = "Link symbols or a shape with bones for inverse kinematics." },
        new() { Key = "bucket", Name = "Paint Bucket", Glyph = Ic.Bucket, Shortcut = InputKey.K, Hint = "Fill enclosed areas with the fill color, and close gaps." },
        new() { Key = "ink", Name = "Ink Bottle", Glyph = Ic.Drop, Shortcut = InputKey.S, Hint = "Change the color and style of strokes." },
        new() { Key = "eyedropper", Name = "Eyedropper", Glyph = Ic.Eyedropper, Shortcut = InputKey.I, Hint = "Pick up a fill or stroke color from the stage." },
        new() { Key = "eraser", Name = "Eraser", Glyph = Ic.Eraser, Shortcut = InputKey.E, Hint = "Erase fills, strokes or both, with the faucet for whole areas." },
        new() { Key = "camera", Name = "Camera", Glyph = Ic.Camera, Shortcut = InputKey.C, Hint = "Pan, zoom and rotate the virtual camera." },
        new() { Key = "hand", Name = "Hand", Glyph = Ic.Hand, Shortcut = InputKey.H, Hint = "Drag to move around the stage (or hold Space)." },
        new() { Key = "zoom", Name = "Zoom", Glyph = Ic.ZoomIn, Shortcut = InputKey.Z, Hint = "Click to zoom in, Alt+click to zoom out." },
    ];

    public static ToolInfo? Find(string key) => All.FirstOrDefault(t => t.Key == key);
    public static ToolInfo? ForKey(InputKey key) => key == InputKey.None ? null : All.FirstOrDefault(t => t.Shortcut == key);
}
