using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using FrameHawk.Models;
using FrameHawk.Services;

namespace FrameHawk.Views;

/// <summary>
/// The Stage workspace, laid out like Adobe Animate: open documents as tabs, the Tools panel on the left, the stage in
/// the middle (scene and symbol bar, pasteboard, onion skins, the selected object's bounding box and the motion guide),
/// Properties (Object, Frame and Doc tabs) and the Library on the right, and the timeline underneath with layers, the
/// frame grid, keyframes, tweens, frame labels, actions, onion-skin range and the playhead. The sample documents are
/// shown; drawing, playback and animating are coming soon.
/// </summary>
public sealed class EditorView : UserControl
{
    private const double RulerHeight = 30, LayerHeight = 24, HeaderWidth = 290;

    /// <summary>The tool stays picked when you switch documents, like in Animate.</summary>
    private static string _lastTool = "select";
    private static string _lastPropertiesTab = "Object";

    public Project Project { get; }
    public ToolInfo Tool { get; private set; }
    /// <summary>The layer whose frame is shown on the Properties panel's Frame tab: the first drawing layer with a tween.</summary>
    public Layer? ShownLayer { get; }
    /// <summary>Which Properties tab is showing: "Object", "Frame" or "Doc".</summary>
    public string PropertiesTab { get; private set; } = _lastPropertiesTab;
    /// <summary>Timeline zoom: the width of one frame cell, in pixels (fits the whole timeline in the window).</summary>
    public double PixelsPerFrame { get; private set; }
    /// <summary>How many layer rows, frame spans and keyframes are drawn on the timeline (for the self-test).</summary>
    public int LayersShown { get; private set; }
    public int SpansShown { get; private set; }
    public int KeyframesShown { get; private set; }

    private readonly Canvas _timeline = new() { ClipToBounds = true };
    private readonly ContentControl _properties = new() { Focusable = false };
    private readonly Dictionary<string, RadioButton> _toolButtons = [];
    private readonly Dictionary<string, RadioButton> _propertyTabs = [];
    private readonly TextBlock _toolHint = new() { TextWrapping = TextWrapping.Wrap, FontSize = 11, LineHeight = 14, Margin = new Thickness(2, 8, 2, 0) };

    public EditorView(Project project)
    {
        Project = project;
        Tool = Tools.Find(_lastTool) ?? Tools.Selection;
        ShownLayer = project.Layers.FirstOrDefault(l => l.Kind == LayerKind.Normal && l.Spans.Any(s => s.IsTween && s.Start <= project.Playhead && s.End >= project.Playhead))
            ?? project.Layers.FirstOrDefault(l => l.Kind == LayerKind.Normal && l.Spans.Count > 0)
            ?? project.Layers.FirstOrDefault();
        Focusable = true;

        var root = new DockPanel();
        root.SetResourceReference(BackgroundProperty, "Brush.Workspace");
        root.Children.Add(TabsBar().Also(t => DockPanel.SetDock(t, Dock.Top)));
        root.Children.Add(StatusBar().Also(t => DockPanel.SetDock(t, Dock.Bottom)));

        var main = new Grid { Margin = new Thickness(8) };
        main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.35, GridUnitType.Star), MinHeight = 300 });
        main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
        main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star), MinHeight = 220 });

        var top = new Grid();
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(300) });
        top.Children.Add(ToolsPanel().At(0));
        top.Children.Add(StagePanel().At(2));
        var right = new Grid();
        right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.25, GridUnitType.Star) });
        right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
        right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        right.Children.Add(PropertiesPanel().At(0, 0));
        right.Children.Add(LibraryPanel().At(0, 2));
        top.Children.Add(right.At(4));
        main.Children.Add(top.At(0, 0));
        main.Children.Add(TimelinePanel().At(0, 2));
        root.Children.Add(main);
        Content = root;

        SelectTool(Tool.Key, announce: false);
        ShowPropertiesTab(PropertiesTab);

        // The frame grid's colors come from the theme, so redraw it when light/dark changes.
        void Redraw(object? s, EventArgs e) => DrawTimeline();
        Loaded += (_, _) => App.ThemeChanged += Redraw;
        Unloaded += (_, _) => App.ThemeChanged -= Redraw;
    }

    // ===== Layout helpers =====

    private static Border Pane(UIElement child, Thickness? padding = null)
    {
        var b = new Border { Child = child, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Padding = padding ?? new Thickness(12), ClipToBounds = true };
        b.SetResourceReference(Border.BackgroundProperty, "Brush.Panel");
        b.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        return b;
    }

    private static DockPanel PanelHeader(string glyph, string title, UIElement? right = null, string? pill = null)
    {
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        if (right != null) { DockPanel.SetDock(right, Dock.Right); head.Children.Add(right); }
        head.Children.Add(Ui.Icon(glyph, 14, "Brush.Accent").Also(i => { i.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(i, Dock.Left); }));
        var title_ = new StackPanel { Orientation = Orientation.Horizontal };
        title_.Children.Add(Ui.Text(title, size: 13, weight: FontWeights.SemiBold).Also(t => t.TextTrimming = TextTrimming.CharacterEllipsis));
        if (pill != null) title_.Children.Add(Ui.Pill(pill).Also(p => p.Margin = new Thickness(8, 0, 0, 0)));
        head.Children.Add(title_);
        return head;
    }

    private static TextBlock Mono(string text, double size = 13, string? brushKey = null, bool muted = false) =>
        Ui.Text(text, muted: muted, size: size, weight: FontWeights.SemiBold, brushKey: brushKey).Also(t => t.FontFamily = new FontFamily("Consolas"));

    private static TextBlock Section(string text) => new TextBlock { Text = text, Style = Ui.S("SectionLabel"), Margin = new Thickness(0, 12, 0, 6) };

    private static Button Small(Button b)
    {
        b.MinWidth = 26; b.MinHeight = 26; b.Padding = new Thickness(4);
        if (b.Content is StackPanel { Children.Count: > 0 } sp && sp.Children[0] is TextBlock tb) tb.FontSize = 13;
        return b;
    }

    // ===== Tabs =====

    private FrameworkElement TabsBar()
    {
        var bar = new DockPanel { LastChildFill = false };
        var border = new Border { Child = bar, Padding = new Thickness(10, 8, 12, 0), BorderThickness = new Thickness(0, 0, 0, 1) };
        border.SetResourceReference(Border.BackgroundProperty, "Brush.PanelHeader");
        border.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");

        var right = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        right.Children.Add(Ui.ToolButton("Undo", Ic.Undo, "Undo (Ctrl+Z)"));
        right.Children.Add(Ui.ToolButton("Redo", Ic.Redo, "Redo (Ctrl+Y)"));
        right.Children.Add(Ui.Separator());
        var workspace = new Button { Style = Ui.S("BaseButton"), Content = Ui.Chip("Workspace: Animator", Ic.Apps), Tag = "Switching workspaces", ToolTip = "Animator, Designer, Developer, Essentials and your own layouts" };
        workspace.Click += (s, _) => Toaster.Soon(s);
        right.Children.Add(workspace);
        right.Children.Add(Ui.SoonButton("Test Movie", Ic.Play, "Test", "GhostButton", "Test the animation in the browser (Ctrl+Enter)").Also(b => { b.Margin = new Thickness(8, 0, 0, 0); b.Padding = new Thickness(12, 6, 14, 6); }));
        right.Children.Add(Ui.SoonButton("Publishing", Ic.Export, "Publish", "PrimaryButton", "Publish with the document's settings (Shift+F12)").Also(b => { b.Margin = new Thickness(8, 0, 0, 0); b.Padding = new Thickness(12, 6, 14, 6); }));
        DockPanel.SetDock(right, Dock.Right);
        bar.Children.Add(right);

        foreach (var p in SampleProjects.All)
        {
            bool current = p == Project;
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Ui.Icon(Ic.Filmstrip, 12, current ? "Brush.Accent" : "Brush.TextMuted").Also(i => i.Margin = new Thickness(0, 0, 8, 0)));
            row.Children.Add(Ui.Text(p.FileName.Replace(".fhanim", ""), size: 12.5, weight: current ? FontWeights.SemiBold : FontWeights.Normal, muted: !current));
            var tab = new Border
            {
                Child = row, Padding = new Thickness(14, 8, 16, 8), Margin = new Thickness(0, 0, 4, 0), CornerRadius = new CornerRadius(9, 9, 0, 0),
                Cursor = current ? null : Cursors.Hand, BorderThickness = new Thickness(1, 1, 1, 0),
                ToolTip = $"{p.FileName}\n{p.Platform} · {p.FormatText} · {p.FramesText}",
            };
            if (current)
            {
                tab.SetResourceReference(Border.BackgroundProperty, "Brush.Panel");
                tab.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
            }
            else
            {
                tab.Background = Brushes.Transparent;
                tab.BorderBrush = Brushes.Transparent;
                var target = p;
                tab.MouseLeftButtonUp += (_, _) => MainWindow.Instance?.OpenProject(target);
            }
            System.Windows.Automation.AutomationProperties.SetName(tab, p.Title);
            bar.Children.Add(tab);
        }
        return border;
    }

    // ===== Tools panel =====

    private FrameworkElement ToolsPanel()
    {
        var sp = new StackPanel();
        sp.Children.Add(Ui.Text("TOOLS", size: 10.5, weight: FontWeights.SemiBold, muted: true).Also(t => { t.Margin = new Thickness(2, 0, 0, 6); }));
        var grid = new UniformGrid { Columns = 2 };
        foreach (var t in Tools.All)
        {
            var rb = new RadioButton { GroupName = "StageTools", ToolTip = t.Tooltip, Style = ToolRadioStyle(), Content = t.Glyph, Margin = new Thickness(1) };
            var tool = t;
            rb.Checked += (_, _) => { if (Tool != tool) SelectTool(tool.Key); };
            System.Windows.Automation.AutomationProperties.SetName(rb, t.Name);
            _toolButtons[t.Key] = rb;
            grid.Children.Add(rb);
        }
        sp.Children.Add(grid);
        sp.Children.Add(Ui.Separator(vertical: false).Also(s => s.Margin = new Thickness(0, 8, 0, 8)));

        // Stroke and fill colors, overlapping like Animate's.
        var colors = new Grid { Width = 64, Height = 54, HorizontalAlignment = HorizontalAlignment.Center, Cursor = Cursors.Hand, Background = Brushes.Transparent, ToolTip = "Stroke color (outline) and fill color", Tag = "Picking stroke and fill colors" };
        var fill = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(6), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Background = FrameArt.Solid(Project.SubjectColor), BorderThickness = new Thickness(2) };
        fill.SetResourceReference(Border.BorderBrushProperty, "Brush.Panel");
        var stroke = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(6), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, BorderThickness = new Thickness(6), BorderBrush = FrameArt.Solid("#2A1A15"), Background = Brushes.Transparent };
        colors.Children.Add(stroke);
        colors.Children.Add(fill);
        colors.MouseLeftButtonUp += (s, _) => Toaster.Soon(s);
        sp.Children.Add(colors);
        var swaps = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
        swaps.Children.Add(Small(Ui.ToolButton("Swapping colors", Ic.Sync, "Swap stroke and fill colors")));
        swaps.Children.Add(Small(Ui.ToolButton("No color", Ic.Dismiss, "No color")));
        sp.Children.Add(swaps);
        var modes = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        modes.Children.Add(Small(Ui.ToolButton("Object drawing mode", Ic.Square, "Object drawing mode (J)")));
        modes.Children.Add(Small(Ui.ToolButton("Snap to objects", Ic.Target, "Snap to objects")));
        sp.Children.Add(modes);
        _toolHint.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        sp.Children.Add(_toolHint);
        return Pane(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = sp, Focusable = false }, new Thickness(8, 10, 8, 10));
    }

    // ===== Stage =====

    private FrameworkElement StagePanel()
    {
        var dock = new DockPanel();

        // Edit bar: scenes and symbols you're inside, then stage zoom and options.
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var headRight = new StackPanel { Orientation = Orientation.Horizontal };
        headRight.Children.Add(Small(Ui.ToolButton("Editing scenes", Ic.Movies, $"Edit scene ({Project.Scenes.Count} {(Project.Scenes.Count == 1 ? "scene" : "scenes")})")));
        headRight.Children.Add(Small(Ui.ToolButton("Editing symbols", Ic.Stack, "Edit symbols")));
        headRight.Children.Add(Small(Ui.ToolButton("Centering the stage", Ic.Fit, "Center the stage")));
        headRight.Children.Add(Small(Ui.ToolButton("Clipping content outside the stage", Ic.Crop, "Clip content outside the stage")));
        headRight.Children.Add(Ui.Chip("Fit in window", Ic.ZoomIn).Also(c => c.Margin = new Thickness(6, 0, 0, 0)));
        DockPanel.SetDock(headRight, Dock.Right);
        head.Children.Add(headRight);
        head.Children.Add(Ui.Icon(Ic.Movies, 14, "Brush.Accent").Also(i => { i.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(i, Dock.Left); }));
        var crumbs = new StackPanel { Orientation = Orientation.Horizontal };
        crumbs.Children.Add(Ui.Text(Project.Scenes[0], size: 13, weight: FontWeights.SemiBold));
        crumbs.Children.Add(Ui.Pill(Project.Platform.ToUpperInvariant()).Also(p => p.Margin = new Thickness(10, 0, 0, 0)));
        if (Project.Selection is { } sel)
            crumbs.Children.Add(Ui.Text($"·  {sel.InstanceName} selected", size: 12, muted: true).Also(t => { t.Margin = new Thickness(10, 0, 0, 0); t.VerticalAlignment = VerticalAlignment.Center; }));
        head.Children.Add(crumbs);
        DockPanel.SetDock(head, Dock.Top);
        dock.Children.Add(head);

        // The pasteboard with the stage on it, the onion skins, the motion guide and the selected object's box.
        var pasteboard = new Border { CornerRadius = new CornerRadius(8), ClipToBounds = true };
        pasteboard.SetResourceReference(Border.BackgroundProperty, "Brush.Pasteboard");
        double w = Project.Width, h = Project.Height, unit = Math.Min(w, h), margin = unit * 0.16;
        var stage = new Grid { Width = w, Height = h, Margin = new Thickness(margin) };
        stage.Children.Add(new Border { Background = Brushes.Transparent, Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = unit * 0.05, ShadowDepth = unit * 0.008, Opacity = 0.35 } }.Also(b => b.Background = FrameArt.Solid(Project.SkyBottom)));
        stage.Children.Add(new Image { Source = FrameArt.Stage(Project, Project.Playhead, onion: true), Stretch = Stretch.Fill });
        stage.Children.Add(MotionGuide(unit));
        stage.Children.Add(SelectionBox(unit));
        var picture = new Viewbox { Stretch = Stretch.Uniform, Margin = new Thickness(6), Child = new Grid { Children = { stage } } };
        RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.HighQuality);
        var grid = new Grid();
        grid.Children.Add(picture);
        var badge = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(10), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Background = new SolidColorBrush(Color.FromArgb(170, 0, 0, 0)) };
        var badgeRow = new StackPanel { Orientation = Orientation.Horizontal };
        badgeRow.Children.Add(new TextBlock { Text = $"Frame {Project.Playhead} · {Project.SizeText}  ", Foreground = Brushes.White, FontSize = 11 });
        badgeRow.Children.Add(new TextBlock { Text = "■ ", Foreground = new SolidColorBrush(FrameArt.OnionPast), FontSize = 11 });
        badgeRow.Children.Add(new TextBlock { Text = "earlier  ", Foreground = Brushes.White, FontSize = 11 });
        badgeRow.Children.Add(new TextBlock { Text = "■ ", Foreground = new SolidColorBrush(FrameArt.OnionFuture), FontSize = 11 });
        badgeRow.Children.Add(new TextBlock { Text = "later (onion skin)", Foreground = Brushes.White, FontSize = 11 });
        badge.Child = badgeRow;
        grid.Children.Add(badge);
        pasteboard.Child = grid;
        dock.Children.Add(pasteboard);
        return Pane(dock);
    }

    /// <summary>The motion guide (a dotted path through the subject's positions), as Animate shows a guide layer's path.</summary>
    private FrameworkElement MotionGuide(double unit)
    {
        var canvas = new Canvas { IsHitTestVisible = false };
        if (!Project.Layers.Any(l => l.Kind == LayerKind.Guide)) return canvas;
        var fig = new PathFigure();
        for (int f = 1; f <= Project.Frames; f++)
        {
            var pose = FrameArt.PoseAt(Project, f);
            var pt = new Point(Project.Width * pose.X, Project.Height * pose.Y);
            if (f == 1) fig.StartPoint = pt; else fig.Segments.Add(new LineSegment(pt, true));
        }
        var path = new System.Windows.Shapes.Path
        {
            Data = new PathGeometry([fig]), Stroke = new SolidColorBrush(Color.FromArgb(200, 120, 90, 230)),
            StrokeThickness = unit / 260, StrokeDashArray = new DoubleCollection { 1, 2.5 }, StrokeDashCap = PenLineCap.Round,
        };
        canvas.Children.Add(path);
        return canvas;
    }

    /// <summary>The selected object's bounding box with its transform handles and transformation point.</summary>
    private FrameworkElement SelectionBox(double unit)
    {
        var canvas = new Canvas { IsHitTestVisible = false };
        var r = FrameArt.SubjectBounds(Project, Project.Playhead);
        var blue = new SolidColorBrush(Color.FromRgb(40, 150, 255));
        var box = new Rectangle { Width = r.Width, Height = r.Height, Stroke = blue, StrokeThickness = unit / 450 };
        Canvas.SetLeft(box, r.X); Canvas.SetTop(box, r.Y);
        canvas.Children.Add(box);
        double hs = unit / 70;
        foreach (double fx in new[] { 0, 0.5, 1 })
            foreach (double fy in new[] { 0, 0.5, 1 })
            {
                if (fx == 0.5 && fy == 0.5) continue;
                var handle = new Rectangle { Width = hs, Height = hs, Fill = Brushes.White, Stroke = blue, StrokeThickness = unit / 600 };
                Canvas.SetLeft(handle, r.X + r.Width * fx - hs / 2); Canvas.SetTop(handle, r.Y + r.Height * fy - hs / 2);
                canvas.Children.Add(handle);
            }
        var pivot = new Ellipse { Width = hs * 1.3, Height = hs * 1.3, Fill = Brushes.White, Stroke = blue, StrokeThickness = unit / 500 };
        Canvas.SetLeft(pivot, r.X + r.Width / 2 - hs * 0.65); Canvas.SetTop(pivot, r.Y + r.Height / 2 - hs * 0.65);
        canvas.Children.Add(pivot);
        return canvas;
    }

    // ===== Properties =====

    private FrameworkElement PropertiesPanel()
    {
        var dock = new DockPanel();
        dock.Children.Add(PanelHeader(Ic.Options, "Properties").Also(h => DockPanel.SetDock(h, Dock.Top)));
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        foreach (var name in new[] { "Object", "Frame", "Doc" })
        {
            var rb = new RadioButton { Style = Ui.S("ChipRadio"), Content = name, GroupName = "PropertiesTabs", Margin = new Thickness(0, 0, 6, 0) };
            var key = name;
            rb.Checked += (_, _) => { if (PropertiesTab != key || _properties.Content == null) ShowPropertiesTab(key); };
            _propertyTabs[name] = rb;
            tabs.Children.Add(rb);
        }
        DockPanel.SetDock(tabs, Dock.Top);
        dock.Children.Add(tabs);
        dock.Children.Add(Ui.Wrap("Editing properties is coming soon.", muted: true, size: 11, lineHeight: 15).Also(t => { DockPanel.SetDock(t, Dock.Bottom); t.Margin = new Thickness(0, 8, 0, 0); }));
        dock.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _properties, Focusable = false });
        return Pane(dock);
    }

    public void ShowPropertiesTab(string tab)
    {
        PropertiesTab = tab is "Frame" or "Doc" ? tab : "Object";
        _lastPropertiesTab = PropertiesTab;
        if (_propertyTabs.TryGetValue(PropertiesTab, out var rb) && rb.IsChecked != true) rb.IsChecked = true;
        _properties.Content = PropertiesTab switch
        {
            "Frame" => FrameProperties(),
            "Doc" => DocProperties(),
            _ => ObjectProperties(),
        };
    }

    private static FrameworkElement Row(string name, string value, string? glyph = null, string? tip = null)
    {
        var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3), ToolTip = tip };
        if (glyph != null) row.Children.Add(Ui.Icon(glyph, 12, "Brush.TextMuted").Also(i => { i.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(i, Dock.Left); }));
        row.Children.Add(Ui.Text(value, size: 12, brushKey: "Brush.Link").Also(t => { DockPanel.SetDock(t, Dock.Right); t.FontFamily = new FontFamily("Consolas"); t.TextTrimming = TextTrimming.CharacterEllipsis; t.MaxWidth = 150; }));
        row.Children.Add(Ui.Text(name, size: 12).Also(t => t.TextTrimming = TextTrimming.CharacterEllipsis));
        return row;
    }

    private static FrameworkElement Pair(string a, string av, string b, string bv)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.Children.Add(Row(a, av).At(0));
        g.Children.Add(Row(b, bv).At(2));
        return g;
    }

    private FrameworkElement ObjectProperties()
    {
        var sp = new StackPanel();
        if (Project.Selection is not { } s)
        {
            sp.Children.Add(Ui.Text("Nothing selected on the stage.", muted: true, size: 12));
            return sp;
        }
        var item = Project.Library.FirstOrDefault(i => i.Name == s.Symbol);
        var title = new DockPanel { Margin = new Thickness(0, 6, 0, 4) };
        var chip = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(7), Margin = new Thickness(0, 0, 10, 0), Background = FrameArt.Solid(item?.Color ?? Project.SubjectColor) };
        chip.Child = Ui.Icon(item?.Glyph ?? Ic.Filmstrip, 14).Also(i => { i.Foreground = Brushes.White; i.HorizontalAlignment = HorizontalAlignment.Center; });
        DockPanel.SetDock(chip, Dock.Left);
        title.Children.Add(chip);
        var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        names.Children.Add(Ui.Text(s.InstanceName, size: 13, weight: FontWeights.SemiBold));
        names.Children.Add(Ui.Text($"{(item?.KindText ?? s.Kind.ToString())} instance of “{s.Symbol}”", muted: true, size: 11).Also(t => t.TextTrimming = TextTrimming.CharacterEllipsis));
        title.Children.Add(names);
        sp.Children.Add(title);

        sp.Children.Add(Section("POSITION AND SIZE"));
        sp.Children.Add(Pair("X", $"{s.X:0.0}", "Y", $"{s.Y:0.0}"));
        sp.Children.Add(Pair("W", $"{s.Width:0.0}", "H", $"{s.Height:0.0}"));
        sp.Children.Add(Section("COLOR EFFECT AND BLENDING"));
        sp.Children.Add(Row("Color effect", s.ColorEffect, Ic.Color));
        sp.Children.Add(Row("Blending", s.Blend, Ic.Layers));
        if (s.Kind == LibraryKind.Graphic) sp.Children.Add(Row("Looping", "Loop · frame 1", Ic.Repeat));

        sp.Children.Add(new DockPanel { Margin = new Thickness(0, 12, 0, 6) }.Also(d =>
        {
            d.Children.Add(Ui.Pill().Also(p => DockPanel.SetDock(p, Dock.Right)));
            d.Children.Add(new TextBlock { Text = "FILTERS", Style = Ui.S("SectionLabel"), Margin = new Thickness(0) });
        }));
        if (s.Filters.Length == 0) sp.Children.Add(Ui.Text("No filters on this instance.", muted: true, size: 12));
        foreach (var f in s.Filters)
        {
            var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
            row.Children.Add(Ui.Icon(Ic.Sparkle, 12, "Brush.Accent").Also(i => { i.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(i, Dock.Left); }));
            row.Children.Add(Ui.Skeleton(60, 8).Also(k => DockPanel.SetDock(k, Dock.Right)));
            row.Children.Add(Ui.Text(f, size: 12));
            sp.Children.Add(row);
        }
        return sp;
    }

    /// <summary>The span under the playhead on the shown layer.</summary>
    public FrameSpan? ShownSpan => ShownLayer?.Spans.FirstOrDefault(s => s.Start <= Project.Playhead && s.End >= Project.Playhead) ?? ShownLayer?.Spans.FirstOrDefault();

    private FrameworkElement FrameProperties()
    {
        var sp = new StackPanel();
        var layer = ShownLayer;
        var span = ShownSpan;
        if (layer == null || span == null)
        {
            sp.Children.Add(Ui.Text("No frame selected.", muted: true, size: 12));
            return sp;
        }
        var title = new DockPanel { Margin = new Thickness(0, 6, 0, 4) };
        title.Children.Add(Ui.Dot(layer.Color, 9).Also(d => { d.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(d, Dock.Left); }));
        var names = new StackPanel();
        names.Children.Add(Ui.Text($"{layer.Name} · frame {Project.Playhead}", size: 13, weight: FontWeights.SemiBold));
        names.Children.Add(Ui.Text($"{span.KindText}, frames {span.Start}–{span.End}", muted: true, size: 11));
        title.Children.Add(names);
        sp.Children.Add(title);

        sp.Children.Add(Section("LABEL"));
        sp.Children.Add(Row("Name", Project.Labels.LastOrDefault(l => l.Frame <= Project.Playhead).Name ?? "None", Ic.Flag));
        sp.Children.Add(Section("TWEENING"));
        sp.Children.Add(Row("Tween", span.IsTween ? span.KindText : "None", Ic.Keyframe));
        if (span.IsTween)
        {
            sp.Children.Add(Row("Ease", span.Ease ?? "None", Ic.Curves));
            if (span.Kind == SpanKind.ClassicTween)
            {
                sp.Children.Add(Row("Rotate", "Auto", Ic.Rotate));
                sp.Children.Add(Row("Snap · Sync · Scale", "On", Ic.Check));
            }
            if (span.Kind == SpanKind.MotionTween) sp.Children.Add(Row("Property keyframes", span.PropertyKeys.Length.ToString(), Ic.Keyframe, string.Join(", ", span.PropertyKeys.Select(k => $"frame {k}"))));
            if (span.Kind == SpanKind.ShapeTween) sp.Children.Add(Row("Blend", "Distributive", Ic.Shapes));
        }
        if (layer.Parent != null) sp.Children.Add(Row("Parent layer", layer.Parent, Ic.Link));
        sp.Children.Add(Section("SOUND"));
        var sound = Project.Layers.FirstOrDefault(l => l.Kind == LayerKind.Audio);
        sp.Children.Add(Row("Sound", sound?.Name ?? "None", Ic.Music));
        if (sound != null) sp.Children.Add(Row("Sync", "Stream · loop", Ic.Repeat));
        return sp;
    }

    private FrameworkElement DocProperties()
    {
        var sp = new StackPanel();
        sp.Children.Add(Section("DOCUMENT"));
        sp.Children.Add(Row("Type", Project.Platform, Ic.Document));
        sp.Children.Add(Row("Stage size", Project.SizeText, Ic.Frame));
        sp.Children.Add(Row("Frame rate", $"{Project.Fps:0.00} fps", Ic.Speed));
        var color = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
        color.Children.Add(Ui.Icon(Ic.ColorFill, 12, "Brush.TextMuted").Also(i => { i.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(i, Dock.Left); }));
        color.Children.Add(new Border { Width = 28, Height = 16, CornerRadius = new CornerRadius(4), Background = FrameArt.Solid(Project.SkyBottom), BorderThickness = new Thickness(1) }
            .Also(b => { b.SetResourceReference(Border.BorderBrushProperty, "Brush.Border"); DockPanel.SetDock(b, Dock.Right); }));
        color.Children.Add(Ui.Text("Stage color", size: 12));
        sp.Children.Add(color);
        sp.Children.Add(Section("TIMELINE"));
        sp.Children.Add(Row("Length", $"{Project.FramesText} · {Project.DurationText}", Ic.Timer));
        sp.Children.Add(Row("Scenes", string.Join(", ", Project.Scenes), Ic.Movies));
        sp.Children.Add(Row("Layers", Project.LayerCount.ToString(), Ic.Layers));
        sp.Children.Add(Row("Keyframes", Project.KeyframeCount.ToString(), Ic.Keyframe));
        sp.Children.Add(Row("Tweens", Project.TweenCount.ToString(), Ic.Transition));
        sp.Children.Add(Section("PUBLISH"));
        sp.Children.Add(Row("Profile", "Default", Ic.Export));
        sp.Children.Add(new Button { Style = Ui.S("LinkButton"), Content = "Publish settings…", Tag = "Publish settings", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 0) }
            .Also(b => b.Click += (s, _) => Toaster.Soon(s)));
        return sp;
    }

    // ===== Library =====

    private FrameworkElement LibraryPanel()
    {
        var dock = new DockPanel();
        dock.Children.Add(PanelHeader(Ic.Stack, "Library", Ui.Text($"{Project.Library.Count} items", muted: true, size: 11.5)).Also(h => DockPanel.SetDock(h, Dock.Top)));

        // Preview of the selected symbol, like the top of Animate's Library panel.
        var preview = new Border { Height = 74, CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 0, 8), ClipToBounds = true };
        preview.SetResourceReference(Border.BackgroundProperty, "Brush.SurfaceAlt");
        preview.Child = new Image { Source = FrameArt.LibraryPreview(Project), Stretch = Stretch.Uniform, Margin = new Thickness(6), ToolTip = Project.Selection?.Symbol };
        DockPanel.SetDock(preview, Dock.Top);
        dock.Children.Add(preview);
        dock.Children.Add(Ui.SearchBox("Search library…").Also(s => { DockPanel.SetDock(s, Dock.Top); s.Margin = new Thickness(0, 0, 0, 6); }));

        var foot = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        foot.Children.Add(Small(Ui.ToolButton("New symbols", Ic.Add, "New symbol (Ctrl+F8)")));
        foot.Children.Add(Small(Ui.ToolButton("Library folders", Ic.Folder, "New folder")));
        foot.Children.Add(Small(Ui.ToolButton("Symbol properties", Ic.Info, "Properties")));
        foot.Children.Add(Small(Ui.ToolButton("Deleting library items", Ic.Delete, "Delete")));
        DockPanel.SetDock(foot, Dock.Bottom);
        dock.Children.Add(foot);

        var list = new StackPanel();
        foreach (var item in Project.Library) list.Children.Add(LibraryRow(item));
        dock.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = list, Focusable = false });
        return Pane(dock);
    }

    private Button LibraryRow(LibraryItem m)
    {
        var row = new DockPanel { Margin = new Thickness(m.InFolder ? 16 : 0, 0, 0, 0) };
        var chip = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 9, 0), Background = FrameArt.Solid(m.Color) };
        chip.Child = Ui.Icon(m.Glyph, 11).Also(i => { i.Foreground = Brushes.White; i.HorizontalAlignment = HorizontalAlignment.Center; });
        DockPanel.SetDock(chip, Dock.Left);
        row.Children.Add(chip);
        row.Children.Add(Ui.Text(m.Kind == LibraryKind.Folder ? m.Detail : m.Uses > 0 ? $"×{m.Uses}" : "unused", muted: true, size: 11).Also(t => { DockPanel.SetDock(t, Dock.Right); t.Margin = new Thickness(6, 0, 0, 0); t.VerticalAlignment = VerticalAlignment.Center; }));
        row.Children.Add(Ui.Text(m.Name, size: 12.5, weight: m.Name == Project.Selection?.Symbol ? FontWeights.SemiBold : FontWeights.Normal).Also(t => { t.TextTrimming = TextTrimming.CharacterEllipsis; t.VerticalAlignment = VerticalAlignment.Center; }));
        string feature = m.IsSymbol ? "Editing symbols" : m.Kind == LibraryKind.Folder ? "Library folders" : "Previewing library items";
        var b = new Button { Style = Ui.S("BaseButton"), Content = row, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(6, 4, 6, 4), Tag = feature, ToolTip = $"{m.Name}\n{m.KindText} · {m.Detail}" + (m.Kind == LibraryKind.Folder ? "" : $" · used {m.Uses}×") };
        b.Click += (s, _) => Toaster.Soon(s);
        System.Windows.Automation.AutomationProperties.SetName(b, m.Name);
        return b;
    }

    // ===== Timeline =====

    private FrameworkElement TimelinePanel()
    {
        var dock = new DockPanel();

        // Toolbar: playback, current frame / rate / time, onion skin, frame and tween commands, view options.
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var view = new StackPanel { Orientation = Orientation.Horizontal };
        view.Children.Add(Ui.ToolButton("The camera", Ic.Camera, "Add camera"));
        view.Children.Add(Ui.ToolButton("Layer depth", Ic.Cube, "Layer depth"));
        view.Children.Add(Ui.ToolButton("Layer parenting view", Ic.Link, "Show parenting view"));
        view.Children.Add(Ui.Separator());
        view.Children.Add(Ui.ToolButton("Zooming the timeline", Ic.ZoomOut, "Smaller frames"));
        view.Children.Add(Ui.ToolButton("Zooming the timeline", Ic.ZoomIn, "Bigger frames"));
        view.Children.Add(Ui.ToolButton("Fitting the timeline", Ic.FitWidth, "Fit all frames"));
        DockPanel.SetDock(view, Dock.Right);
        head.Children.Add(view);

        var left = new StackPanel { Orientation = Orientation.Horizontal };
        left.Children.Add(Ui.Icon(Ic.Filmstrip, 14, "Brush.Accent").Also(i => { i.Margin = new Thickness(0, 0, 8, 0); i.VerticalAlignment = VerticalAlignment.Center; }));
        left.Children.Add(Ui.Text("Timeline", size: 13, weight: FontWeights.SemiBold).Also(t => { t.Margin = new Thickness(0, 0, 12, 0); t.VerticalAlignment = VerticalAlignment.Center; }));
        left.Children.Add(Ui.ToolButton("Going to the first frame", Ic.Previous, "First frame (Shift+,)"));
        left.Children.Add(Ui.ToolButton("Stepping back a frame", Ic.StepBack, "Previous frame (,)"));
        var play = Ui.SoonButton("Playing the timeline", Ic.Play, null, "PrimaryButton", "Play (Enter)");
        play.Padding = new Thickness(10, 6, 10, 6);
        play.Margin = new Thickness(4, 0, 4, 0);
        left.Children.Add(play);
        left.Children.Add(Ui.ToolButton("Stepping forward a frame", Ic.StepForward, "Next frame (.)"));
        left.Children.Add(Ui.ToolButton("Going to the last frame", Ic.Next, "Last frame (Shift+.)"));
        left.Children.Add(Ui.ToolButton("Looping playback", Ic.Repeat, "Loop"));
        left.Children.Add(Ui.Separator());
        left.Children.Add(Mono(Project.Playhead.ToString(), 14, "Brush.Accent").Also(t => { t.VerticalAlignment = VerticalAlignment.Center; t.ToolTip = "Current frame"; t.Margin = new Thickness(4, 0, 10, 0); }));
        left.Children.Add(Ui.Text($"{Project.Fps:0.00} fps", size: 12, muted: true).Also(t => { t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(0, 0, 10, 0); }));
        left.Children.Add(Ui.Text(Timecode.Seconds(Timecode.TimeOf(Project.Playhead, Project.Fps)), size: 12, muted: true).Also(t => { t.VerticalAlignment = VerticalAlignment.Center; t.ToolTip = "Elapsed time"; }));
        left.Children.Add(Ui.Separator());
        left.Children.Add(Ui.ToolButton("Onion skin settings", Ic.Images, "Onion skin (on): earlier frames blue, later frames green"));
        left.Children.Add(Ui.ToolButton("Onion skin outlines", Ic.Shapes, "Onion skin outlines"));
        left.Children.Add(Ui.ToolButton("Editing multiple frames", Ic.Stack, "Edit multiple frames"));
        left.Children.Add(Ui.Separator());
        left.Children.Add(Ui.ToolButton("Inserting keyframes", Ic.Keyframe, "Insert keyframe (F6)"));
        left.Children.Add(Ui.ToolButton("Inserting blank keyframes", Ic.Circle, "Insert blank keyframe (F7)"));
        left.Children.Add(Ui.ToolButton("Inserting frames", Ic.Add, "Insert frame (F5)"));
        left.Children.Add(Ui.SoonButton("Creating tweens", Ic.Transition, "Tween", "GhostButton", "Create a classic, motion or shape tween").Also(b => { b.Padding = new Thickness(10, 5, 12, 5); b.Margin = new Thickness(6, 0, 0, 0); }));
        head.Children.Add(new ScrollViewer { Content = left, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false });
        DockPanel.SetDock(head, Dock.Top);
        dock.Children.Add(head);

        // Layer buttons under the layer list.
        var foot = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
        var layerButtons = new StackPanel { Orientation = Orientation.Horizontal };
        layerButtons.Children.Add(Small(Ui.ToolButton("New layers", Ic.LayerAdd, "New layer")));
        layerButtons.Children.Add(Small(Ui.ToolButton("Layer folders", Ic.Folder, "New folder")));
        layerButtons.Children.Add(Small(Ui.ToolButton("Deleting layers", Ic.Delete, "Delete layer")));
        DockPanel.SetDock(layerButtons, Dock.Left);
        foot.Children.Add(layerButtons);
        var legend = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        foreach (var (key, label) in new[] { ("Brush.ClassicTween", "Classic tween"), ("Brush.MotionTween", "Motion tween"), ("Brush.ShapeTween", "Shape tween") })
        {
            legend.Children.Add(new Border { Width = 14, Height = 10, CornerRadius = new CornerRadius(2), Margin = new Thickness(12, 0, 5, 0) }.Also(b => b.SetResourceReference(Border.BackgroundProperty, key)));
            legend.Children.Add(Ui.Text(label, muted: true, size: 11));
        }
        foot.Children.Add(legend);
        DockPanel.SetDock(foot, Dock.Bottom);
        dock.Children.Add(foot);

        // Layer list + the frame grid, scrolling together.
        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(HeaderWidth) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var headers = new StackPanel();
        headers.Children.Add(ColumnHeaders());
        foreach (var l in Project.Layers) headers.Children.Add(LayerHeader(l));
        body.Children.Add(headers.At(0));
        _timeline.Height = RulerHeight + Project.Layers.Count * LayerHeight;
        _timeline.VerticalAlignment = VerticalAlignment.Top;
        _timeline.SetResourceReference(Panel.BackgroundProperty, "Brush.Timeline");
        _timeline.SizeChanged += (_, e) => { if (e.WidthChanged) DrawTimeline(); };
        body.Children.Add(_timeline.At(1));
        var frame = new Border { CornerRadius = new CornerRadius(8), ClipToBounds = true, BorderThickness = new Thickness(1), Child = body };
        frame.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        frame.SetResourceReference(Border.BackgroundProperty, "Brush.Timeline");
        dock.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = frame, Focusable = false });
        return Pane(dock, new Thickness(12, 10, 12, 10));
    }

    private static Grid LayerColumns()
    {
        var g = new Grid();
        foreach (double w in new double[] { 1, 26, 26, 30 })
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = w == 1 ? new GridLength(1, GridUnitType.Star) : new GridLength(w) });
        return g;
    }

    private FrameworkElement ColumnHeaders()
    {
        var g = LayerColumns();
        var border = new Border { Height = RulerHeight, Padding = new Thickness(8, 0, 4, 0), BorderThickness = new Thickness(0, 0, 1, 1), Child = g };
        border.SetResourceReference(Border.BackgroundProperty, "Brush.Ruler");
        border.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        g.Children.Add(Ui.Text(Project.Scenes[0], size: 11, brushKey: "Brush.RulerText").Also(t => t.VerticalAlignment = VerticalAlignment.Center).At(0));
        g.Children.Add(Ui.Icon(Ic.Eye, 12, "Brush.RulerText").Also(i => { i.HorizontalAlignment = HorizontalAlignment.Center; i.ToolTip = "Show or hide all layers"; }).At(1));
        g.Children.Add(Ui.Icon(Ic.Lock, 12, "Brush.RulerText").Also(i => { i.HorizontalAlignment = HorizontalAlignment.Center; i.ToolTip = "Lock or unlock all layers"; }).At(2));
        g.Children.Add(Ui.Icon(Ic.Square, 12, "Brush.RulerText").Also(i => { i.HorizontalAlignment = HorizontalAlignment.Center; i.ToolTip = "Show all layers as outlines"; }).At(3));
        return border;
    }

    private FrameworkElement LayerHeader(Layer l)
    {
        var g = LayerColumns();
        bool current = l == ShownLayer;
        string tip = $"{l.Name}\n{l.KindText}" + (l.Parent != null ? $" · parent: {l.Parent}" : "") + $"\n{l.KeyframeCount} keyframes" + (l.TweenCount > 0 ? $", {l.TweenCount} tweens" : "");
        var border = new Border { Height = LayerHeight, Padding = new Thickness(8, 0, 4, 0), BorderThickness = new Thickness(0, 1, 1, 0), Child = g, ToolTip = tip };
        border.SetResourceReference(Border.BackgroundProperty, current ? "Brush.RowSelected" : l.Kind == LayerKind.Folder ? "Brush.TrackAlt" : "Brush.TrackHeader");
        border.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");

        var name = new DockPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(l.InFolder ? 18 : 0, 0, 6, 0) };
        if (l.Kind == LayerKind.Folder) name.Children.Add(Ui.Icon(Ic.ChevronDown, 9, "Brush.TextMuted").Also(i => { i.Margin = new Thickness(0, 0, 5, 0); DockPanel.SetDock(i, Dock.Left); }));
        name.Children.Add(Ui.Icon(l.Glyph, 12, current ? "Brush.Accent" : "Brush.TextMuted").Also(i => { i.Margin = new Thickness(0, 0, 7, 0); DockPanel.SetDock(i, Dock.Left); }));
        if (l.Parent != null) name.Children.Add(Ui.Icon(Ic.Link, 10, "Brush.TextMuted").Also(i => { i.ToolTip = $"Parent: {l.Parent}"; i.Margin = new Thickness(4, 0, 0, 0); DockPanel.SetDock(i, Dock.Right); }));
        name.Children.Add(Ui.Text(l.Name, size: 12, weight: current || l.Kind == LayerKind.Folder ? FontWeights.SemiBold : FontWeights.Normal).Also(t => t.TextTrimming = TextTrimming.CharacterEllipsis));
        g.Children.Add(name.At(0));

        Button Switch(string feature, string glyph, string tipText, bool on)
        {
            var b = Ui.ToolButton(feature, glyph, tipText);
            b.MinWidth = 22; b.MinHeight = 20; b.Padding = new Thickness(2); b.HorizontalAlignment = HorizontalAlignment.Center;
            if (b.Content is StackPanel { Children.Count: > 0 } sp && sp.Children[0] is TextBlock tb)
            {
                tb.FontSize = 11;
                if (!on) tb.Opacity = 0.3;
            }
            return b;
        }
        g.Children.Add(Switch("Hiding layers", l.Hidden ? Ic.EyeOff : Ic.Eye, l.Hidden ? "Hidden" : "Visible", l.Hidden).At(1));
        g.Children.Add(Switch("Locking layers", l.Locked ? Ic.Lock : Ic.Unlock, l.Locked ? "Locked" : "Unlocked", l.Locked).At(2));
        var outline = new Border { Width = 12, Height = 12, BorderThickness = new Thickness(2), BorderBrush = FrameArt.Solid(l.Color), CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, ToolTip = "Layer outline color", Cursor = Cursors.Hand, Tag = "Outline view", Background = Brushes.Transparent };
        outline.MouseLeftButtonUp += (s, _) => Toaster.Soon(s);
        g.Children.Add(outline.At(3));
        return border;
    }

    private Brush Res(string key) => (Brush)(TryFindResource(key) ?? Application.Current.TryFindResource(key) ?? Brushes.Gray);

    /// <summary>Lays out the frame ruler, onion skin range, frame grid, frame spans (keyframes, tweens, labels, actions,
    /// sounds) and the playhead to fit every frame in the timeline's width.</summary>
    public void DrawTimeline()
    {
        _timeline.Children.Clear();
        double width = _timeline.ActualWidth;
        if (width <= 0) return;
        double pad = 4;
        PixelsPerFrame = (width - pad * 2) / Math.Max(Project.Frames, 1);
        double ppf = PixelsPerFrame;
        double X(int frame) => pad + (frame - 1) * ppf;

        // Ruler
        var ruler = new Border { Width = width, Height = RulerHeight, BorderThickness = new Thickness(0, 0, 0, 1) };
        ruler.SetResourceReference(Border.BackgroundProperty, "Brush.Ruler");
        ruler.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        _timeline.Children.Add(ruler);

        // Onion skin range on the ruler: blue before the playhead, green after.
        int onionStart = Math.Max(1, Project.Playhead - Project.OnionBefore * Project.OnionStep), onionEnd = Math.Min(Project.Frames, Project.Playhead + Project.OnionAfter * Project.OnionStep);
        var past = new Rectangle { Width = Math.Max(0, X(Project.Playhead) - X(onionStart)), Height = 5, Fill = new SolidColorBrush(Color.FromArgb(150, FrameArt.OnionPast.R, FrameArt.OnionPast.G, FrameArt.OnionPast.B)), ToolTip = $"Onion skin: {Project.OnionBefore} earlier frames, every {Project.OnionStep}" };
        Canvas.SetLeft(past, X(onionStart)); Canvas.SetTop(past, 1);
        _timeline.Children.Add(past);
        var future = new Rectangle { Width = Math.Max(0, X(onionEnd + 1) - X(Project.Playhead + 1)), Height = 5, Fill = new SolidColorBrush(Color.FromArgb(150, FrameArt.OnionFuture.R, FrameArt.OnionFuture.G, FrameArt.OnionFuture.B)), ToolTip = $"Onion skin: {Project.OnionAfter} later frames, every {Project.OnionStep}" };
        Canvas.SetLeft(future, X(Project.Playhead + 1)); Canvas.SetTop(future, 1);
        _timeline.Children.Add(future);

        // Frame numbers: 1, then every 5 (or 10, 20…) so the labels don't crowd.
        int[] steps = [5, 10, 20, 25, 50, 100];
        int step = steps.FirstOrDefault(s => s * ppf >= 30, 200);
        for (int f = 1; f <= Project.Frames; f++)
        {
            bool labelled = f == 1 || f % step == 0;
            if (!labelled && (ppf < 4 || f % 5 != 0)) continue;
            var tick = new Rectangle { Width = 1, Height = labelled ? 8 : 4 };
            tick.SetResourceReference(Shape.FillProperty, "Brush.RulerText");
            Canvas.SetLeft(tick, X(f) + ppf / 2); Canvas.SetTop(tick, RulerHeight - tick.Height);
            _timeline.Children.Add(tick);
            if (!labelled) continue;
            var label = Ui.Text(f.ToString(), size: 10.5, brushKey: "Brush.RulerText");
            Canvas.SetLeft(label, X(f) + ppf / 2 + 3); Canvas.SetTop(label, 9);
            _timeline.Children.Add(label);
        }

        // Frame grid: a tile of five cells, every fifth one shaded, as in Animate.
        var gridBrush = FrameGridBrush(ppf);

        double y = RulerHeight;
        int layers = 0, spans = 0, keys = 0;
        foreach (var l in Project.Layers)
        {
            var lane = new Rectangle { Width = width - pad, Height = LayerHeight, Fill = l.Kind == LayerKind.Folder ? Res("Brush.TrackAlt") : gridBrush };
            Canvas.SetLeft(lane, pad); Canvas.SetTop(lane, y);
            _timeline.Children.Add(lane);
            var rule = new Rectangle { Width = width, Height = 1 };
            rule.SetResourceReference(Shape.FillProperty, "Brush.Border");
            Canvas.SetTop(rule, y);
            _timeline.Children.Add(rule);
            layers++;

            foreach (var s in l.Spans)
            {
                DrawSpan(l, s, X(s.Start), Math.Max(2, s.Length * ppf), y, ppf);
                spans++;
                keys += s.KeyframeCount;
            }
            y += LayerHeight;
        }
        LayersShown = layers;
        SpansShown = spans;
        KeyframesShown = keys;

        // Playhead: a red line with the frame number on the ruler.
        var line = new Rectangle { Width = 1.5, Height = _timeline.Height - RulerHeight + 6, IsHitTestVisible = false };
        line.SetResourceReference(Shape.FillProperty, "Brush.Playhead");
        Canvas.SetLeft(line, X(Project.Playhead) + ppf / 2 - 0.75); Canvas.SetTop(line, RulerHeight - 6);
        _timeline.Children.Add(line);
        var tag = new Border { CornerRadius = new CornerRadius(4), Padding = new Thickness(5, 1, 5, 1), IsHitTestVisible = false, Child = new TextBlock { Text = Project.Playhead.ToString(), Foreground = Brushes.White, FontSize = 10.5, FontWeight = FontWeights.Bold } };
        tag.SetResourceReference(Border.BackgroundProperty, "Brush.Playhead");
        tag.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(tag, X(Project.Playhead) + ppf / 2 - tag.DesiredSize.Width / 2); Canvas.SetTop(tag, 8);
        _timeline.Children.Add(tag);
    }

    private Brush FrameGridBrush(double ppf)
    {
        var cell = (Brush)Res("Brush.FrameCell");
        var fifth = (Brush)Res("Brush.FrameFifth");
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ppf * 5, LayerHeight));
            dc.DrawRectangle(fifth, null, new Rect(ppf * 4, 0, ppf, LayerHeight));
            if (ppf >= 4)
                for (int i = 1; i <= 5; i++) dc.DrawRectangle(cell, null, new Rect(ppf * i - 1, 0, 1, LayerHeight));
        }
        return new DrawingBrush(group) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, ppf * 5, LayerHeight), ViewportUnits = BrushMappingMode.Absolute, Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top };
    }

    private void DrawSpan(Layer l, FrameSpan s, double x, double w, double y, double ppf)
    {
        string fillKey = s.Kind switch
        {
            SpanKind.ClassicTween => "Brush.ClassicTween",
            SpanKind.MotionTween => "Brush.MotionTween",
            SpanKind.ShapeTween => "Brush.ShapeTween",
            SpanKind.Blank => "Brush.Transparent",
            _ => "Brush.StaticSpan",
        };
        var keyBrush = Res("Brush.KeyDot");
        string tip = $"{l.Name} · {s.KindText} · frames {s.Start}–{s.End}" + (s.Ease != null && s.IsTween ? $" · ease: {s.Ease}" : "") + (s.Label != null ? $"\nLabel: {s.Label}" : "") + (s.Script != null ? $"\nScript:\n{s.Script}" : "");
        var block = new Border
        {
            Width = w, Height = LayerHeight - 1, BorderThickness = new Thickness(1, 0, 1, 0), BorderBrush = new SolidColorBrush(Color.FromArgb(90, 0, 0, 0)),
            ToolTip = tip, Cursor = Cursors.Hand, Tag = s.IsTween ? "Editing tweens" : "Editing frames", Opacity = l.Hidden ? 0.5 : 1,
        };
        block.SetResourceReference(Border.BackgroundProperty, fillKey);
        block.MouseLeftButtonUp += (sender, _) => Toaster.Soon(sender);
        Canvas.SetLeft(block, x); Canvas.SetTop(block, y + 1);
        _timeline.Children.Add(block);

        double dotY = y + LayerHeight - 7, d = Math.Clamp(ppf * 0.55, 4.5, 7);
        double cx = x + Math.Max(ppf, 4) / 2;

        // Sound waveform across sound spans.
        if (l.Kind == LayerKind.Audio && s.Kind != SpanKind.Blank && w > 10)
        {
            var wave = new Polyline { Stroke = new SolidColorBrush(Color.FromArgb(170, 70, 110, 220)), StrokeThickness = 1, IsHitTestVisible = false };
            var rnd = new Random(s.Start * 31 + l.Name.Length);
            for (double px = 3; px < w - 2; px += 2) wave.Points.Add(new Point(x + px, y + LayerHeight / 2 + (rnd.NextDouble() - 0.5) * (LayerHeight - 10) * (px % 4 < 2 ? 1 : -1)));
            _timeline.Children.Add(wave);
        }

        // Tween arrow from the keyframe to the end of the span.
        if (s.Kind is SpanKind.ClassicTween or SpanKind.ShapeTween && w > 12)
        {
            var arrowBrush = new SolidColorBrush(Color.FromArgb(200, 40, 30, 30));
            double ay = y + LayerHeight / 2 - 1, endX = x + w - 4;
            _timeline.Children.Add(new Line { X1 = cx + d / 2 + 2, Y1 = ay, X2 = endX, Y2 = ay, Stroke = arrowBrush, StrokeThickness = 1, IsHitTestVisible = false });
            _timeline.Children.Add(new Polygon { Points = new PointCollection { new(endX, ay), new(endX - 5, ay - 3), new(endX - 5, ay + 3) }, Fill = arrowBrush, IsHitTestVisible = false });
        }

        // Keyframe dot: filled for content, hollow for a blank keyframe.
        bool blank = s.Kind == SpanKind.Blank;
        var dot = new Ellipse { Width = d, Height = d, Fill = blank ? Brushes.Transparent : keyBrush, Stroke = keyBrush, StrokeThickness = 1.2, IsHitTestVisible = false };
        Canvas.SetLeft(dot, cx - d / 2); Canvas.SetTop(dot, dotY - d / 2);
        _timeline.Children.Add(dot);

        // End-of-span marker on held frames.
        if (s.Kind == SpanKind.Static && s.Length > 1 && ppf >= 4)
        {
            var end = new Rectangle { Width = 4, Height = 6, Stroke = keyBrush, StrokeThickness = 1, IsHitTestVisible = false };
            Canvas.SetLeft(end, x + w - ppf / 2 - 2); Canvas.SetTop(end, dotY - 4);
            _timeline.Children.Add(end);
        }

        // Property keyframes inside a motion tween: small diamonds.
        foreach (int k in s.PropertyKeys)
        {
            var diamond = new Rectangle { Width = 6, Height = 6, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new RotateTransform(45), Fill = keyBrush, IsHitTestVisible = false };
            Canvas.SetLeft(diamond, x + (k - s.Start) * ppf + Math.Max(ppf, 4) / 2 - 3); Canvas.SetTop(diamond, dotY - 3);
            _timeline.Children.Add(diamond);
        }

        // Frame label (red flag + name) and actions ("a").
        if (s.Label != null)
        {
            var flag = new Polygon { Points = new PointCollection { new(0, 0), new(8, 3), new(0, 6) }, IsHitTestVisible = false };
            flag.SetResourceReference(Shape.FillProperty, "Brush.Danger");
            Canvas.SetLeft(flag, cx + d / 2 + 2); Canvas.SetTop(flag, y + 4);
            _timeline.Children.Add(flag);
            var text = Ui.Text(s.Label, size: 10.5);
            text.IsHitTestVisible = false;
            text.MaxWidth = Math.Max(0, w - d - 16);
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            Canvas.SetLeft(text, cx + d / 2 + 12); Canvas.SetTop(text, y + 1);
            _timeline.Children.Add(text);
        }
        if (s.Script != null)
        {
            var a = Ui.Text("a", size: 11, weight: FontWeights.Bold, brushKey: "Brush.Accent");
            a.IsHitTestVisible = false;
            Canvas.SetLeft(a, cx - 3); Canvas.SetTop(a, y + 1);
            _timeline.Children.Add(a);
        }
    }

    private FrameworkElement StatusBar()
    {
        var bar = new DockPanel { LastChildFill = false };
        var border = new Border { Child = bar, Padding = new Thickness(14, 6, 14, 6), BorderThickness = new Thickness(0, 1, 0, 0) };
        border.SetResourceReference(Border.BackgroundProperty, "Brush.Panel");
        border.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        bar.Children.Add(Ui.Text($"{Project.Platform} · {Project.FormatText}", size: 12, weight: FontWeights.SemiBold));
        bar.Children.Add(Ui.Separator());
        bar.Children.Add(Ui.Text($"{Project.FramesText} ({Project.DurationText}) · {Project.LayersText} · {Project.KeyframesText} · {Project.TweenCount} tweens · {Project.SymbolCount} symbols", muted: true, size: 12));
        var right = Ui.Text("Preview shell: browse the sample documents. Drawing, playback and animating are coming soon.", muted: true, size: 12);
        DockPanel.SetDock(right, Dock.Right);
        bar.Children.Add(right);
        return border;
    }

    // ===== Tools =====

    public void SelectTool(string key) => SelectTool(key, announce: true);

    private void SelectTool(string key, bool announce)
    {
        var tool = Tools.Find(key) ?? Tools.Selection;
        Tool = tool;
        _lastTool = tool.Key;
        if (_toolButtons.TryGetValue(tool.Key, out var rb) && rb.IsChecked != true) rb.IsChecked = true;
        _toolHint.Text = $"{tool.Name}" + (tool.Shortcut == Key.None ? "" : $" ({tool.Shortcut})") + ": coming soon";
        _toolHint.ToolTip = $"{tool.Name}: {tool.Hint}";
        if (announce && !SelfTest.IsRunning && !Screenshots.IsRunning) Toaster.Soon($"The {tool.Name} tool");
    }

    /// <summary>Tool shortcuts (V, Y, K…) pick tools; Enter, F5–F7 and the comma/period keys say what's coming.</summary>
    public bool HandleKeyDown(KeyEventArgs e)
    {
        if (e.OriginalSource is TextBox || Keyboard.Modifiers is not (ModifierKeys.None or ModifierKeys.Shift)) return false;
        switch (e.Key)
        {
            case Key.Enter:
                if (Keyboard.Modifiers != ModifierKeys.None) return false;
                Toaster.Soon("Playing the timeline");
                return true;
            case Key.F5: Toaster.Soon("Inserting frames"); return true;
            case Key.F6: Toaster.Soon("Inserting keyframes"); return true;
            case Key.F7: Toaster.Soon("Inserting blank keyframes"); return true;
            case Key.OemComma: case Key.OemPeriod:
                Toaster.Soon("Stepping through frames");
                return true;
        }
        if (Keyboard.Modifiers == ModifierKeys.Shift)
        {
            if (e.Key == Key.Y) { SelectTool("pencil"); return true; }
            return false;
        }
        var tool = Tools.ForKey(e.Key);
        if (tool == null) return false;
        SelectTool(tool.Key);
        return true;
    }

    private static Style? _toolStyle;

    /// <summary>A square Tools-panel button: icon, hover tint, accent fill when picked.</summary>
    private static Style ToolRadioStyle()
    {
        if (_toolStyle != null) return _toolStyle;
        var template = new ControlTemplate(typeof(RadioButton));
        var bd = new FrameworkElementFactory(typeof(Border), "bd");
        bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        bd.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        bd.SetValue(FrameworkElement.HeightProperty, 34.0);
        var icon = new FrameworkElementFactory(typeof(TextBlock), "icon");
        icon.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("Content") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        icon.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
        icon.SetValue(TextBlock.FontSizeProperty, 17.0);
        icon.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        icon.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
        icon.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text");
        bd.AppendChild(icon);
        template.VisualTree = bd;

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("Brush.ToolHover"), "bd"));
        template.Triggers.Add(hover);
        var on = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        on.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("Brush.ToolSelected"), "bd"));
        on.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("Brush.ToolSelectedText"), "icon"));
        on.Setters.Add(new Setter(TextBlock.FontFamilyProperty, new DynamicResourceExtension("IconFontFilled"), "icon"));
        template.Triggers.Add(on);

        _toolStyle = new Style(typeof(RadioButton));
        _toolStyle.Setters.Add(new Setter(TemplateProperty, template));
        _toolStyle.Setters.Add(new Setter(CursorProperty, Cursors.Hand));
        _toolStyle.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        return _toolStyle;
    }
}
