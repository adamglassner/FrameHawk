using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using FrameHawk.Models;
using FrameHawk.Services;

namespace FrameHawk.Views;

/// <summary>Home: greeting with quick actions, recent documents, new-document presets, what's in this preview and what's
/// coming next.</summary>
public sealed class HomeView : UserControl
{
    public HomeView()
    {
        var root = new StackPanel();
        root.Children.Add(Hero());

        root.Children.Add(SectionHeader("Recent documents", "All documents", () => MainWindow.Instance?.GoTo("projects")));
        var recent = SampleProjects.Recent.Take(4).ToList();
        var cards = new UniformGrid { Columns = recent.Count, Margin = new Thickness(0, 0, -14, 22) };
        foreach (var p in recent) cards.Children.Add(ProjectsView.ProjectCard(p, 150).Also(c => c.Margin = new Thickness(0, 0, 14, 0)));
        root.Children.Add(cards);

        var mid = new Grid { Margin = new Thickness(0, 0, 0, 18) };
        mid.ColumnDefinitions.Add(new ColumnDefinition());
        mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        mid.ColumnDefinitions.Add(new ColumnDefinition());
        mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        mid.ColumnDefinitions.Add(new ColumnDefinition());
        mid.Children.Add(WorksCard().At(0));
        mid.Children.Add(PresetsCard().At(2));
        mid.Children.Add(NextCard().At(4));
        root.Children.Add(mid);
        Content = root;
    }

    private static FrameworkElement Hero()
    {
        var hero = new Border { CornerRadius = new CornerRadius(18), Padding = new Thickness(30, 26, 30, 26), Margin = new Thickness(0, 0, 0, 26) };
        hero.SetResourceReference(Border.BackgroundProperty, "Brush.Hero");
        var dock = new DockPanel();

        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        actions.Children.Add(HeroAction(Ic.Add, "New document", () => Toaster.Soon("Creating a new document")));
        actions.Children.Add(HeroAction(Ic.Brush, "Draw", () => MainWindow.Instance?.GoTo("drawing")));
        actions.Children.Add(HeroAction(Ic.Filmstrip, "Stage", () => MainWindow.Instance?.GoTo("editor")));
        actions.Children.Add(HeroAction(Ic.Export, "Publish", () => MainWindow.Instance?.GoTo("publish")));
        DockPanel.SetDock(actions, Dock.Right);
        dock.Children.Add(actions);

        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        int hour = DateTime.Now.Hour;
        string greeting = hour < 12 ? "Good morning" : hour < 17 ? "Good afternoon" : "Good evening";
        var title = new TextBlock { Text = greeting, FontSize = 30, FontWeight = FontWeights.Bold };
        title.SetResourceReference(TextBlock.FontFamilyProperty, "DisplayFont");
        title.SetResourceReference(TextBlock.ForegroundProperty, "Brush.HeroText");
        text.Children.Add(title);
        var all = SampleProjects.All;
        text.Children.Add(Ui.Text($"{DateTime.Now:dddd, MMMM d}", size: 14, brushKey: "Brush.HeroMuted").Also(t => t.Margin = new Thickness(0, 6, 0, 0)));
        text.Children.Add(Ui.Text($"{all.Length} sample documents · {all.Sum(p => p.Frames)} frames · {all.Sum(p => p.KeyframeCount)} keyframes · {all.Sum(p => p.TweenCount)} tweens", size: 13, brushKey: "Brush.HeroMuted").Also(t => t.Margin = new Thickness(0, 3, 0, 0)));
        dock.Children.Add(text);
        hero.Child = dock;
        return hero;
    }

    private static Button HeroAction(string glyph, string label, Action click)
    {
        var b = new Button { Style = Ui.S("BaseButton"), Width = 112, Padding = new Thickness(8, 12, 8, 10), Margin = new Thickness(8, 0, 0, 0) };
        b.SetResourceReference(BackgroundProperty, "Brush.SidebarCard");
        var sp = new StackPanel();
        sp.Children.Add(Ui.Icon(glyph, 22, "Brush.Highlight").Also(i => i.HorizontalAlignment = HorizontalAlignment.Center));
        sp.Children.Add(Ui.Wrap(label, size: 12.5).Also(t => { t.SetResourceReference(TextBlock.ForegroundProperty, "Brush.HeroText"); t.TextAlignment = TextAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 7, 0, 0); }));
        b.Content = sp;
        b.Click += (_, _) => click();
        System.Windows.Automation.AutomationProperties.SetName(b, label);
        return b;
    }

    private static DockPanel SectionHeader(string title, string? link, Action? onLink)
    {
        var dock = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        if (link != null)
        {
            var b = new Button { Style = Ui.S("LinkButton"), Content = link };
            b.Click += (_, _) => onLink?.Invoke();
            DockPanel.SetDock(b, Dock.Right);
            dock.Children.Add(b);
        }
        dock.Children.Add(new TextBlock { Text = title, Style = Ui.S("CardTitle"), VerticalAlignment = VerticalAlignment.Center });
        return dock;
    }

    private static Button Row(string glyph, string title, string subtitle, string right, Action click)
    {
        var b = new Button { Style = Ui.S("BaseButton"), HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(-10, 0, -10, 0) };
        var row = new DockPanel();
        row.Children.Add(Ui.Icon(glyph, 16, "Brush.Accent").Also(i => { i.Margin = new Thickness(0, 0, 11, 0); DockPanel.SetDock(i, Dock.Left); }));
        row.Children.Add(Ui.Text(right, muted: true, size: 12).Also(x => { x.Margin = new Thickness(10, 0, 0, 0); DockPanel.SetDock(x, Dock.Right); }));
        var texts = new StackPanel();
        texts.Children.Add(Ui.Text(title, size: 13.5));
        texts.Children.Add(Ui.Text(subtitle, muted: true, size: 11.5));
        row.Children.Add(texts);
        b.Content = row;
        b.Click += (_, _) => click();
        System.Windows.Automation.AutomationProperties.SetName(b, title);
        return b;
    }

    private static FrameworkElement WorksCard()
    {
        var sp = new StackPanel();
        sp.Children.Add(Ui.CardHeader(Ic.Check, "In this preview", "SHELL"));
        foreach (var p in SampleProjects.All)
        {
            var target = p;
            sp.Children.Add(Row(Ic.Filmstrip, p.Title, $"{p.Kind} · {p.FormatText}", p.FramesText, () => MainWindow.Instance?.OpenProject(target)));
        }
        sp.Children.Add(Row(Ic.Folder, "Documents", "Every sample document and the new-document presets", "", () => MainWindow.Instance?.GoTo("projects")));
        return Ui.Card(sp);
    }

    private static FrameworkElement PresetsCard()
    {
        var sp = new StackPanel();
        sp.Children.Add(Ui.CardHeader(Ic.Add, "New document", null, new Button { Style = Ui.S("LinkButton"), Content = "All sizes" }
            .Also(b => b.Click += (_, _) => MainWindow.Instance?.GoTo("projects"))));
        foreach (var p in ProjectsView.Presets.Skip(1).Take(5))
        {
            string feature = $"New {p.Name} documents";
            sp.Children.Add(Row(p.Glyph, p.Name, $"{p.Width} × {p.Height} · {p.Note}", "Soon", () => Toaster.Soon(feature)));
        }
        return Ui.Card(sp);
    }

    private static FrameworkElement NextCard()
    {
        var sp = new StackPanel();
        sp.Children.Add(Ui.CardHeader(Ic.Sparkle, "Coming to FrameHawk"));
        foreach (var m in ModuleCatalog.Sidebar.Where(m => m.IsComingSoon).Take(5))
        {
            var key = m.Key;
            sp.Children.Add(Row(m.Glyph, m.Title, m.Tagline, "", () => MainWindow.Instance?.GoTo(key)));
        }
        return Ui.Card(sp);
    }
}
