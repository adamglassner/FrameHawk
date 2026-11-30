using System.IO;
using System.Windows;
using System.Windows.Threading;
using FrameHawk.Models;
using FrameHawk.Views;

namespace FrameHawk.Services;

/// <summary>
/// <c>FrameHawk.exe --self-test &lt;file&gt;</c>: checks timecode and the sample documents (frame spans inside the
/// timeline and in order, property keyframes inside their tweens, labels, library, onion skin), then opens every page in
/// light and dark mode and every document (checking every layer, span and keyframe is drawn on the timeline), picks every
/// tool, flips the Properties tabs and tries the Documents filters. Writes PASS/FAIL lines to the file and exits with the
/// number of failures. Used by CI.
/// </summary>
public static class SelfTest
{
    public static string? OutputFile { get; set; }
    public static bool IsRunning => OutputFile != null;

    private static readonly List<string> Lines = [];
    private static int _failures;

    public static void RecordUnhandled(Exception ex) => Fail("unhandled", new Exception(ex.ToString().Replace(Environment.NewLine, " | ")));

    /// <summary>Each line goes to the file straight away, so a hang or crash still leaves a trail in CI.</summary>
    private static void Write(string line)
    {
        Lines.Add(line);
        try { File.AppendAllText(OutputFile!, line + Environment.NewLine); } catch { /* best effort */ }
    }

    private static void Pass(string what) => Write($"PASS  {what}");

    private static void Fail(string what, Exception ex)
    {
        _failures++;
        Write($"FAIL  {what}: {ex.GetType().Name}: {ex.Message}");
    }

    /// <summary>Called at startup: clears the output file and, if the run hangs, writes what it was doing and exits.</summary>
    public static void StartWatchdog()
    {
        try { File.WriteAllText(OutputFile!, ""); } catch { /* best effort */ }
        _watchdog = new System.Threading.Timer(_ =>
        {
            try { File.AppendAllText(OutputFile!, $"FAIL  watchdog: still running after 4 minutes (last step: {_current})" + Environment.NewLine); } catch { }
            Environment.Exit(99);
        }, null, TimeSpan.FromMinutes(4), Timeout.InfiniteTimeSpan);
    }

    private static System.Threading.Timer? _watchdog;
    private static volatile string _current = "starting up";

    private static async Task Check(string what, Func<Task> action)
    {
        _current = what;
        try { await action(); Pass(what); }
        catch (Exception ex) { Fail(what, ex); }
    }

    private static Task Check(string what, Action action) => Check(what, () => { action(); return Task.CompletedTask; });

    private static void Expect(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static Task Idle() => Application.Current.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle).Task;

    private static async Task<EditorView> Open(MainWindow window, Project project)
    {
        window.OpenProject(project);
        await Idle();
        var view = window.CurrentPage as EditorView ?? throw new InvalidOperationException("Stage page not shown");
        Expect(view.Project == project, $"opened {project.Title} but the Stage page shows {view.Project.Title}");
        return view;
    }

    public static async Task<int> RunAsync(MainWindow window)
    {
        Write($"FrameHawk {App.VersionText} self-test, {DateTime.Now:yyyy-MM-dd h:mm tt}");

        await Check("timecode", () =>
        {
            Expect(Timecode.TimeOf(1, 24) == 0 && Timecode.TimeOf(25, 24) == 1, "frame times");
            Expect(Timecode.Seconds(2.5) == "2.5s" && Timecode.Seconds(4) == "4.0s", Timecode.Seconds(2.5));
            Expect(Timecode.Full(83.5, 30) == "0:01:23:15", Timecode.Full(83.5, 30));
            Expect(Timecode.Short(136) == "2:16" && Timecode.Short(3725) == "1:02:05", "short timecode");
        });

        foreach (var p in SampleProjects.All)
            await Check($"{p.Title}: sample data", () =>
            {
                Expect(p.Library.Count >= 5, "the Library needs at least 5 items");
                Expect(p.Library.Any(i => i.IsSymbol), "no symbols in the Library");
                Expect(p.Layers.Count >= 5, "needs at least 5 layers");
                Expect(p.Frames > 1 && p.Playhead >= 1 && p.Playhead <= p.Frames, $"{p.Frames} frames, playhead on {p.Playhead}");
                Expect(p.OnionStep >= 1 && p.OnionBefore >= 0 && p.OnionAfter >= 0, "onion skin settings");
                foreach (var l in p.Layers)
                {
                    Expect(l.Kind != LayerKind.Folder || l.Spans.Count == 0, $"{l.Name}: a folder layer can't have frames");
                    int next = 1;
                    foreach (var s in l.Spans)
                    {
                        Expect(s.Length >= 1 && s.Start >= next, $"{l.Name}: span at frame {s.Start} overlaps the one before");
                        Expect(s.End <= p.Frames, $"{l.Name}: span {s.Start}–{s.End} runs past frame {p.Frames}");
                        Expect(s.PropertyKeys.All(k => k > s.Start && k <= s.End), $"{l.Name}: a property keyframe is outside its tween");
                        Expect(s.PropertyKeys.Length == 0 || s.Kind == SpanKind.MotionTween, $"{l.Name}: property keyframes on a span that isn't a motion tween");
                        next = s.End + 1;
                    }
                    if (l.Parent != null) Expect(p.Layers.Any(o => o.Name == l.Parent && o != l), $"{l.Name}: parent {l.Parent} isn't a layer");
                }
                Expect(p.KeyframeCount > 0 && p.TweenCount > 0, "no keyframes or tweens");
                Expect(p.Labels.Any(), "no frame labels");
                Expect(p.Selection == null || p.Library.Any(i => i.Name == p.Selection.Symbol), "the selected instance's symbol isn't in the Library");
                Expect(Views.FrameArt.Stage(p, p.Playhead, onion: true).Width > 0, "no stage drawing");
                for (int f = 1; f <= p.Frames; f++)
                {
                    var pose = Views.FrameArt.PoseAt(p, f);
                    Expect(pose.X > -0.2 && pose.X < 1.2 && pose.Y > -0.2 && pose.Y < 1.2, $"subject leaves the stage on frame {f}");
                }
            });

        await Check("every tool has a unique key, icon, hint and shortcut", () =>
        {
            Expect(Tools.All.Select(t => t.Key).Distinct().Count() == Tools.All.Count, "duplicate tool keys");
            var keys = Tools.All.Select(t => t.Shortcut).Where(k => k != System.Windows.Input.Key.None).ToList();
            Expect(keys.Distinct().Count() == keys.Count, "two tools share a shortcut");
            Expect(!keys.Contains(System.Windows.Input.Key.J), "J is object drawing mode");
            Expect(Tools.All.All(t => !string.IsNullOrEmpty(t.Glyph) && !string.IsNullOrEmpty(t.Hint)), "a tool is missing its icon or hint");
        });

        foreach (var mode in new[] { AppTheme.Light, AppTheme.Dark })
        {
            App.ApplyTheme(mode);
            foreach (var module in ModuleCatalog.All)
                await Check($"{mode}: open {module.Title}", async () =>
                {
                    window.GoTo(module.Key, force: true);
                    await Idle();
                    Expect(window.CurrentPage != null, "no page");
                });

            foreach (var p in SampleProjects.All)
                await Check($"{mode}: Stage shows {p.Title}", async () =>
                {
                    var view = await Open(window, p);
                    await Idle();
                    Expect(view.PixelsPerFrame > 0, "the timeline wasn't laid out");
                    Expect(view.LayersShown == p.LayerCount, $"{view.LayersShown} layers drawn, expected {p.LayerCount}");
                    Expect(view.SpansShown == p.Layers.Sum(l => l.Spans.Count), $"{view.SpansShown} spans drawn");
                    Expect(view.KeyframesShown == p.KeyframeCount, $"{view.KeyframesShown} keyframes drawn, expected {p.KeyframeCount}");
                    Expect(view.ShownLayer != null && view.ShownSpan != null, "no frame for the Properties panel");
                });
        }

        await Check("Stage: switching theme redraws the timeline", async () =>
        {
            var view = await Open(window, SampleProjects.BakeryBanner);
            App.ApplyTheme(AppTheme.Light);
            await Idle();
            Expect(view.KeyframesShown == SampleProjects.BakeryBanner.KeyframeCount, "keyframes missing after the theme change");
        });

        await Check("Stage: every tool can be picked", async () =>
        {
            var editor = await Open(window, SampleProjects.PipWalk);
            foreach (var t in Tools.All)
            {
                editor.SelectTool(t.Key);
                await Idle();
                Expect(editor.Tool == t, $"picked {t.Name} but {editor.Tool.Name} is active");
            }
            editor.SelectTool("select");
        });

        await Check("Stage: Properties tabs", async () =>
        {
            var editor = await Open(window, SampleProjects.RocketMenu);
            foreach (var tab in new[] { "Frame", "Doc", "Object" })
            {
                editor.ShowPropertiesTab(tab);
                await Idle();
                Expect(editor.PropertiesTab == tab, $"asked for {tab}, showing {editor.PropertiesTab}");
            }
        });

        await Check("Documents: filters", async () =>
        {
            window.GoTo("projects", force: true);
            await Idle();
            var view = window.CurrentPage as ProjectsView ?? throw new InvalidOperationException("Documents not shown");
            Expect(view.Shown.Count() == SampleProjects.All.Length, "All doesn't show every document");
            view.SetFilter("Starred");
            Expect(view.Shown.All(p => p.Starred) && view.Shown.Any(), "Starred filter");
            view.SetFilter("Banner");
            Expect(view.Shown.Single() == SampleProjects.BakeryBanner, "Banner filter");
            view.SetFilter("Character");
            Expect(view.Shown.Single() == SampleProjects.PipWalk, "Character filter");
        });

        Write(_failures == 0 ? "All checks passed." : $"{_failures} check(s) failed.");
        _watchdog?.Dispose();
        return _failures;
    }
}
