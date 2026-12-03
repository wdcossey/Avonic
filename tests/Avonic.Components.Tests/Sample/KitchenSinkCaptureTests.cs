using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avonic.Components.Controls;
using Avonic.Sample.Pages.KitchenSink;

namespace Avonic.Components.Tests.Sample;

/// <summary>
/// Each section of the sample's kitchen sink (#293) alone, 390 wide and as tall as it is, at a scale of 2, in light, dark and
/// right to left, each in an <see cref="AvonicApp"/> and an <see cref="AvonicContent"/>, as <c>tools/kitchen-sink/compare.js</c> puts beside Ionic's. With <c>AVONIC_KITCHEN_SINK_DIR</c> set they're
/// saved there as <c>&lt;section&gt;-&lt;light|dark|rtl&gt;.png</c>; without it, each still has to render, and to have its
/// Ionic markup in <c>tools/kitchen-sink/sections/</c>.
/// </summary>
public class KitchenSinkCaptureTests
{
    private const double Width = 390;

    public static readonly string[] Variants = ["light", "dark", "rtl"];

    /// <summary>Every section type in the sample, by its key (its type name without <c>Section</c>, in lower case).</summary>
    public static IEnumerable<Type> SectionTypes() =>
        typeof(KitchenSinkSection).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(KitchenSinkSection)) && !type.IsAbstract);

    public static TheoryData<string, string> Sections()
    {
        var data = new TheoryData<string, string>();
        foreach (var type in SectionTypes())
            foreach (var variant in Variants)
                data.Add(type.Name, variant);
        return data;
    }

    [AvaloniaTheory]
    [MemberData(nameof(Sections))]
    public void Section(string typeName, string variant) => PreviewCaptureTests.Staged(dark: variant == "dark", clock =>
    {
        var type = SectionTypes().Single(t => t.Name == typeName);
        var section = (KitchenSinkSection)Activator.CreateInstance(type)!;
        Assert.False(string.IsNullOrWhiteSpace(section.Title), $"{typeName} has no Title");
        Assert.True(File.Exists(IonicMarkup(section)), $"{typeName} has no Ionic markup at {IonicMarkup(section)}");

        // In an AvonicApp and an AvonicContent, as on the page and as Ionic's is in ion-app and ion-content: the app gives text the
        // browser's 16 px and the content its colour and background.
        var root = new AvonicApp
        {
            Content = new AvonicContent { Content = section },
            FlowDirection = variant == "rtl" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
        };
        var pictures = new PreviewCaptureTests.Pictures(root);
        using var scene = new Scene(root, Width, 844);
        // The content's scroller measures the section at its full height: the window is made that tall.
        scene.Window.Height = Math.Ceiling(Math.Max(section.DesiredSize.Height, 48));

        var frame = PreviewCaptureTests.Capture(scene, clock, pictures);

        Assert.Equal(Width, section.Bounds.Width);
        Save(frame, $"{section.Key}-{variant}.png");
    });

    /// <summary>Every section in the page is one of the sample's section types, and every type is in the page.</summary>
    [AvaloniaFact]
    public void The_page_holds_every_section() => PreviewCaptureTests.Staged(dark: false, _ =>
    {
        var page = new KitchenSinkPage();
        Assert.Equal(
            SectionTypes().Select(t => t.Name).Order(),
            page.SectionControls.Select(s => s.GetType().Name).Order());
    });

    private static string IonicMarkup(KitchenSinkSection section) =>
        Path.Combine(RepoRoot.Path, "tools", "kitchen-sink", "sections", section.Key + ".html");

    private static void Save(WriteableBitmap frame, string name)
    {
        if (Environment.GetEnvironmentVariable("AVONIC_KITCHEN_SINK_DIR") is { Length: > 0 } dir)
        {
            var path = Path.Combine(Path.IsPathRooted(dir) ? dir : Path.Combine(RepoRoot.Path, dir), name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            frame.Save(path, PngBitmapEncoderOptions.Default);
        }
    }
}
