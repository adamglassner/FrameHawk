using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using FrameHawk.Models;
using FrameHawk.Services;

namespace FrameHawk.Views;

/// <summary>Documents: every document with filters (all, starred, shared, by kind), shown with a preview frame, plus
/// presets for new documents.</summary>
public sealed class ProjectsView : UserControl
{
    /// <summary>Presets for a new document (name, glyph, width, height, note).</summary>
    public static readonly (string Name, string Glyph, int Width, int Height, string Note)[] Presets =
    [
        ("Custom", Ic.Add, 0, 0, "Any size, frame rate and type"),
        ("Character animation", Ic.Person, 1920, 1080, "HD · 24 fps"),
        ("HTML5 Canvas", Ic.Web, 550, 400, "The classic stage · 24 fps"),
        ("Web banner", Ic.Image, 300, 250, "Medium rectangle · 24 fps"),
        ("Leaderboard ad", Ic.FitWidth, 728, 90, "HTML5 Canvas · 24 fps"),
        ("Square post", Ic.Image, 1080, 1080, "1:1 video or GIF · 24 fps"),
        ("Stories, TikTok, Reels", Ic.Phone, 1080, 1920, "9:16 vertical · 30 fps"),
        ("Animated sticker / GIF", Ic.Sticker, 512, 512, "12 fps · loops"),
        ("Browser game", Ic.Puzzle, 1280, 720, "HTML5 Canvas · 30 fps"),
        ("Broadcast 4K", Ic.Tv, 3840, 2160, "UHD video · 24 fps"),
    ];

    private readonly UniformGrid _grid = new() { Columns = 3, Margin = new Thickness(0, 0, -16, 0) };
    private string _filter = "All";

    public ProjectsView()
    {
        var root = new StackPanel();

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 20) };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        actions.Children.Add(Ui.SoonButton("Opening documents", Ic.FolderOpen, "Open…", "GhostButton", "Open a document (Ctrl+O)").Also(b => b.Margin = new Thickness(0, 0, 8, 0)));
        actions.Children.Add(Ui.SoonButton("Creating a new document", Ic.Add, "New document", "PrimaryButton", "New document (Ctrl+N)"));
        DockPanel.SetDock(actions, Dock.Right);
        header.Children.Add(actions);
        var titles = new StackPanel();
        titles.Children.Add(new TextBlock { Text = "Documents", Style = Ui.S("PageTitle") });
        titles.Children.Add(new TextBlock { Text = $"{SampleProjects.All.Length} sample documents · {SampleProjects.All.Sum(p => p.LayerCount)} layers · {SampleProjects.All.Sum(p => p.KeyframeCount)} keyframes · {SampleProjects.All.Sum(p => p.SymbolCount)} symbols", Style = Ui.S("Muted"), FontSize = 14, Margin = new Thickness(0, 4, 0, 0) });
        header.Children.Add(titles);
        root.Children.Add(header);

        // Filters
        var bar = new DockPanel { Margin = new Thickness(0, 0, 0, 18) };
        bar.Children.Add(Ui.SearchBox("Search documents…", 300).Also(s => { DockPanel.SetDock(s, Dock.Right); }));
        var chips = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var f in new[] { "All", "Starred", "Shared", "Character", "Lesson", "Banner", "Interactive" })
        {
            var rb = new RadioButton { Style = Ui.S("ChipRadio"), Content = f, GroupName = "ProjectFilter", IsChecked = f == "All", Margin = new Thickness(0, 0, 8, 0) };
            var key = f;
            rb.Checked += (_, _) => { _filter = key; Fill(); };
            chips.Children.Add(rb);
        }
        bar.Children.Add(chips);
        root.Children.Add(bar);

        root.Children.Add(_grid);
        Fill();

        // New-document presets
        root.Children.Add(new TextBlock { Text = "Start something new", Style = Ui.S("CardTitle"), Margin = new Thickness(0, 26, 0, 12) });
        var presets = new UniformGrid { Columns = 5, Margin = new Thickness(0, 0, -12, 0) };
        foreach (var p in Presets) presets.Children.Add(PresetCard(p).Also(c => c.Margin = new Thickness(0, 0, 12, 12)));
        root.Children.Add(presets);
        Content = root;
    }

    public IEnumerable<Project> Shown => _filter switch
    {
        "Starred" => SampleProjects.Recent.Where(p => p.Starred),
        "Shared" => SampleProjects.Recent.Where(p => p.Shared),
        "All" => SampleProjects.Recent,
        _ => SampleProjects.Recent.Where(p => p.Kind == _filter),
    };

    public void SetFilter(string filter)
    {
        _filter = filter;
        Fill();
    }

    private void Fill()
    {
        _grid.Children.Clear();
        var shown = Shown.ToList();
        foreach (var p in shown) _grid.Children.Add(ProjectCard(p).Also(c => c.Margin = new Thickness(0, 0, 16, 16)));
        if (shown.Count == 0)
            _grid.Children.Add(Ui.Card(Ui.Text("No documents match this filter.", muted: true)).Also(c => c.Margin = new Thickness(0, 0, 16, 16)));
    }

    /// <summary>A document card: its stage at the playhead (vertical documents are shown upright), title, format, length and layers.</summary>
    public static Button ProjectCard(Project p, double previewHeight = 190)
    {
        var sp = new StackPanel();
        var preview = new Border { Height = previewHeight, CornerRadius = new CornerRadius(10), ClipToBounds = true, Margin = new Thickness(0, 0, 0, 12) };
        preview.SetResourceReference(Border.BackgroundProperty, "Brush.Monitor");
        var pic = new Image { Source = FrameArt.Frame(p), Stretch = Stretch.Uniform, Margin = new Thickness(p.Vertical ? 8 : 0) };
        var grid = new Grid();
        grid.Children.Add(pic);
        var length = new Border { CornerRadius = new CornerRadius(5), Padding = new Thickness(6, 2, 6, 2), Margin = new Thickness(8), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Background = new SolidColorBrush(Color.FromArgb(180, 0, 0, 0)) };
        length.Child = new TextBlock { Text = $"{p.Frames} fr · {p.DurationText}", Foreground = Brushes.White, FontSize = 11, FontWeight = FontWeights.SemiBold };
        grid.Children.Add(length);
        preview.Child = grid;
        sp.Children.Add(preview);

        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        top.Children.Add(Ui.Dot(p.Color, 8).Also(x => { x.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(x, Dock.Left); }));
        if (p.Starred) top.Children.Add(Ui.Icon(Ic.Star, 13, "Brush.Amber", filled: true).Also(i => DockPanel.SetDock(i, Dock.Right)));
        if (p.Shared) top.Children.Add(Ui.Icon(Ic.People, 13, "Brush.TextMuted").Also(i => { DockPanel.SetDock(i, Dock.Right); i.Margin = new Thickness(0, 0, 6, 0); i.ToolTip = "Shared"; }));
        top.Children.Add(Ui.Text($"{p.Kind} · {p.Platform}", muted: true, size: 11.5));
        sp.Children.Add(top);
        sp.Children.Add(Ui.Text(p.Title, size: 14.5, weight: FontWeights.SemiBold));
        sp.Children.Add(Ui.Text(p.FileName, muted: true, size: 11.5).Also(t => t.Margin = new Thickness(0, 2, 0, 10)));
        var foot = new DockPanel();
        foot.Children.Add(Ui.Text(When.Ago(p.LastOpened), muted: true, size: 11.5).Also(t => DockPanel.SetDock(t, Dock.Right)));
        foot.Children.Add(Ui.Text($"{p.FormatText} · {p.LayersText}", size: 11.5, brushKey: "Brush.Accent"));
        sp.Children.Add(foot);

        var button = new Button { Style = Ui.S("CardButton"), Content = new Border { Style = Ui.S("Card"), Padding = new Thickness(14), Child = sp }, ToolTip = p.Description };
        button.Click += (_, _) => MainWindow.Instance?.OpenProject(p);
        System.Windows.Automation.AutomationProperties.SetName(button, p.Title);
        return button;
    }

    private static FrameworkElement PresetCard((string Name, string Glyph, int Width, int Height, string Note) p)
    {
        var sp = new StackPanel();
        // A little outline in the preset's shape.
        double max = 46, w = p.Width == 0 ? max : max * Math.Min(1, p.Width / (double)Math.Max(p.Width, p.Height)), h = p.Height == 0 ? max : max * Math.Min(1, p.Height / (double)Math.Max(p.Width, p.Height));
        var shapeBox = new Grid { Height = 52, Margin = new Thickness(0, 0, 0, 10) };
        var outline = new Border { Width = w, Height = h, CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(2), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
        outline.SetResourceReference(Border.BorderBrushProperty, "Brush.Accent");
        outline.SetResourceReference(Border.BackgroundProperty, "Brush.AccentSoft");
        outline.Child = Ui.Icon(p.Glyph, 14, "Brush.Accent").Also(i => i.HorizontalAlignment = HorizontalAlignment.Center);
        shapeBox.Children.Add(outline);
        sp.Children.Add(shapeBox);
        sp.Children.Add(Ui.Text(p.Name, size: 13, weight: FontWeights.SemiBold));
        sp.Children.Add(Ui.Text(p.Width == 0 ? "Choose settings" : $"{p.Width} × {p.Height}", size: 11.5, brushKey: "Brush.Accent").Also(t => t.Margin = new Thickness(0, 2, 0, 0)));
        sp.Children.Add(Ui.Text(p.Note, muted: true, size: 11.5));
        var b = new Button { Style = Ui.S("CardButton"), Content = new Border { Style = Ui.S("Card"), Padding = new Thickness(14), Child = sp }, Tag = $"New {p.Name} documents" };
        b.Click += (s, _) => Toaster.Soon(s);
        System.Windows.Automation.AutomationProperties.SetName(b, p.Name);
        return b;
    }
}
