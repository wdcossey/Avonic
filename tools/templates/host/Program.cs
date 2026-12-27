using System.Reflection;
using System.Runtime.Loader;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;

namespace TemplateHost;

/// <summary>
/// Starts one app a template made, through the <c>Program.BuildAvaloniaApp()</c> of its built desktop head, in a headless Skia
/// window, and goes through it as its user would. tools/templates/smoke.cs runs it once for each app:
/// <c>Host &lt;head.dll&gt; &lt;namespace&gt; &lt;title&gt; &lt;folder it saves in&gt; app|blank roboto|system &lt;page or -&gt; [frames folder]</c>.
/// </summary>
public static class Program
{
    private static readonly List<string> Failures = [];

    public static int Main(string[] args)
    {
        var (dll, root, title, folder, isBlank, hasRoboto, added) =
            (Path.GetFullPath(args[0]), args[1], args[2], args[3], args[4] == "blank", args[5] == "roboto", args[6]);
        var frames = args.Length > 7 ? args[7] : null;

        // The app's own assemblies, and Avonic.Fonts.Roboto if it has it, from its folder; Avalonia and Avonic are this app's, the same packages.
        AssemblyLoadContext.Default.Resolving += (context, name) =>
        {
            var file = Path.Combine(Path.GetDirectoryName(dll)!, name.Name + ".dll");
            return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
        };

        var program = AssemblyLoadContext.Default.LoadFromAssemblyPath(dll).GetType($"{root}.Desktop.Program", throwOnError: true)!;
        var builder = (AppBuilder)program.GetMethod("BuildAvaloniaApp", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
        var log = new Warnings();
        Logger.Sink = log;
        var lifetime = new ClassicDesktopStyleApplicationLifetime { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        builder.UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithLifetime(lifetime);
        Logger.Sink = log;

        var window = lifetime.MainWindow ?? throw new InvalidOperationException("The app made no main window.");
        window.Show();
        Pump();
        Check($"the window's title is {title}", window.Title == title);
        Check("the app is in an AvonicApp", window.GetVisualDescendants().OfType<AvonicApp>().Any());
        Check("the home page shows", WaitFor(() => Page(window, "HomePage")));
        Frame(window, frames, $"{folder}-home");

        var family = FontManager.Current.DefaultFontFamily.ToString();
        Check(hasRoboto ? "Roboto is Avonic.Fonts.Roboto's" : "the font is the system's, not Avonic.Fonts.Roboto's",
            family.Contains("Avonic.Roboto", StringComparison.Ordinal) == hasRoboto &&
            File.Exists(Path.Combine(Path.GetDirectoryName(dll)!, "Avonic.Fonts.Roboto.dll")) == hasRoboto);

        if (isBlank)
        {
            Click(window.GetVisualDescendants().OfType<AvonicButton>().Single(b => AutomationProperties.GetName(b) == "Settings"));
        }
        else
        {
            var tabs = window.GetVisualDescendants().OfType<AvonicTabs>().Single();
            _ = tabs.Select("tasks");
            Check("the tasks' tab shows its page, with tasks", WaitFor(() => Page(window, "TasksPage") &&
                window.GetVisualDescendants().OfType<AvonicItemSliding>().Any()));
            Frame(window, frames, $"{folder}-tasks");
            _ = tabs.Select("settings");
        }

        Check("the settings show", WaitFor(() => Page(window, "SettingsPage")));
        Check("the settings have a back button only where they're pushed",
            window.GetVisualDescendants().OfType<AvonicBackButton>().Any(b => b.IsEffectivelyVisible) == isBlank);
        var settings = window.GetVisualDescendants().OfType<UserControl>().Single(p => p.GetType().Name == "SettingsPage").DataContext!;
        settings.GetType().GetProperty("Theme")!.SetValue(settings, "dark");
        Check("Dark turns the app dark", WaitFor(() => Application.Current!.ActualThemeVariant == ThemeVariant.Dark &&
            window.Background is ISolidColorBrush { Color: { R: < 64, G: < 64, B: < 64 } }));
        Frame(window, frames, $"{folder}-settings");

        // JsonStore.AppFolderName, and that the settings went there.
        var store = settings.GetType().Assembly.GetType($"{root}.Services.JsonStore", throwOnError: true)!;
        var saved = (string)store.GetProperty("DefaultFolder")!.GetValue(null)!;
        Check($"the settings are saved in a folder named {folder}", Path.GetFileName(saved) == folder && File.Exists(Path.Combine(saved, "settings.json")));

        Click(window.GetVisualDescendants().OfType<AvonicItem>().Single(i => i.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "About")));
        Check("About shows, with the app's title and version", WaitFor(() => Page(window, "AboutPage") && Text(window, title) && Text(window, "Version 1.0.0")));
        Check(hasRoboto ? "About credits Roboto" : "About credits no Roboto", Text(window, "SIL Open Font License 1.1. The font.") == hasRoboto);

        if (added != "-")
        {
            var views = settings.GetType().Assembly;
            var page = (Control)Activator.CreateInstance(views.GetType($"{root}.Views.{added}Page", throwOnError: true)!)!;
            page.DataContext = Activator.CreateInstance(views.GetType($"{root}.ViewModels.{added}ViewModel", throwOnError: true)!);
            _ = window.GetVisualDescendants().OfType<AvonicNav>().First(n => n.IsEffectivelyVisible).Push(page);
            Check($"avonic-page's {added}Page shows, its title from its view model", WaitFor(() => Page(window, $"{added}Page") &&
                page.GetVisualDescendants().OfType<AvonicTitle>().Any(t => t.GetVisualDescendants().OfType<TextBlock>().Any(b => b.Text == added))));
            Frame(window, frames, $"{folder}-{added}");
        }

        Check($"nothing went wrong in a binding or a layout{string.Concat(log.Lines.Select(l => "\n      " + l))}", log.Lines.Count == 0);
        window.Close();
        Pump();
        Console.WriteLine(Failures.Count == 0 ? $"  {title}: all checks passed" : $"  {title}: {Failures.Count} failed");
        return Failures.Count == 0 ? 0 : 1;
    }

    private static void Check(string what, bool ok)
    {
        Console.WriteLine($"  {(ok ? "ok  " : "FAIL")} {what}");
        if (!ok) Failures.Add(what);
    }

    private static bool Page(Window window, string type) =>
        window.GetVisualDescendants().OfType<UserControl>().Any(p => p.GetType().Name == type && p is { IsEffectivelyVisible: true, Bounds: { Width: > 0, Height: > 0 } });

    private static bool Text(Window window, string text) =>
        window.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text && t.IsEffectivelyVisible);

    /// <summary>The control's own Click, a button's or an item's.</summary>
    private static void Click(Control control) =>
        control.RaiseEvent(new RoutedEventArgs(control is AvonicItem ? AvonicItem.ClickEvent : AvonicButton.ClickEvent));

    /// <summary>Time passes, as a page's transition runs on the clock, until it's so, for ten seconds at most.</summary>
    private static bool WaitFor(Func<bool> isSo)
    {
        for (var until = DateTime.UtcNow.AddSeconds(10); DateTime.UtcNow < until; Thread.Sleep(15))
        {
            Pump();
            if (isSo())
            {
                // The rest of the transition.
                for (var i = 0; i < 40; i++, Thread.Sleep(10)) Pump();
                return isSo();
            }
        }

        return false;
    }

    private static void Pump()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>What the window draws: more than a blank page. Kept as a picture when a folder is given.</summary>
    private static void Frame(Window window, string? frames, string name)
    {
        using var frame = window.CaptureRenderedFrame();
        var colours = new HashSet<uint>();
        if (frame is not null)
        {
            using var pixels = frame.Lock();
            for (var y = 0; y < pixels.Size.Height; y += 2)
            {
                for (var x = 0; x < pixels.Size.Width; x += 2)
                {
                    colours.Add((uint)System.Runtime.InteropServices.Marshal.ReadInt32(pixels.Address, y * pixels.RowBytes + x * 4));
                }
            }
        }

        Check($"{name} draws", colours.Count > 20);
        if (frames is not null) frame?.Save(Path.Combine(frames, name + ".png"), PngBitmapEncoderOptions.Default);
    }

    /// <summary>What Avalonia logs as a warning or worse, all areas.</summary>
    private sealed class Warnings : ILogSink
    {
        public List<string> Lines { get; } = [];

        public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning;

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Lines.Add($"[{area}] {messageTemplate} ({source})");

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) =>
            Lines.Add($"[{area}] {messageTemplate} {string.Join(", ", propertyValues)} ({source})");
    }
}
