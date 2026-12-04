using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using System.Text.RegularExpressions;
using Avonic.Components.Controls;
using Avonic.Components.Overlays;
using Avonic.Sample.Pages.KitchenSink;

namespace Avonic.Components.Tests.Sample;

/// <summary>
/// Each section of the sample's kitchen sink (#293) alone, 390 wide and as tall as it is, at a scale of 2, in light, dark and
/// right to left, each in an <see cref="AvonicApp"/> and an <see cref="AvonicContent"/>, as <c>tools/kitchen-sink/compare.js</c> puts beside Ionic's. With <c>AVONIC_KITCHEN_SINK_DIR</c> set they're
/// saved there as <c>&lt;section&gt;-&lt;light|dark|rtl&gt;.png</c>; without it, each still has to render, and to have its
/// Ionic markup in <c>tools/kitchen-sink/sections/</c>. A section's openers (<see cref="KitchenSinkSection.OpensProperty"/>,
/// <c>data-opens</c> in its markup) are each clicked on the page at the phone's size, 390 × 844, and saved as
/// <c>&lt;section&gt;-&lt;opens&gt;-&lt;variant&gt;.png</c> once what opened has settled.
/// </summary>
public partial class KitchenSinkCaptureTests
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

    /// <summary>Every opener in a section's Ionic markup (<c>data-opens</c>), with each variant.</summary>
    public static TheoryData<string, string, string> Openers()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var type in SectionTypes())
            foreach (var opens in IonicOpeners(type))
                foreach (var variant in Variants)
                    data.Add(type.Name, opens, variant);
        return data;
    }

    /// <summary>
    /// The opener clicked, on the page at the phone's size with the section at the top of its content, as compare.js clicks
    /// Ionic's: an overlay is presented, or the menu is open, and the frame is saved once it has settled.
    /// </summary>
    [AvaloniaTheory]
    [MemberData(nameof(Openers))]
    public void Opened(string typeName, string opens, string variant) => PreviewCaptureTests.Staged(dark: variant == "dark", clock =>
    {
        var section = (KitchenSinkSection)Activator.CreateInstance(SectionTypes().Single(t => t.Name == typeName))!;
        var root = new AvonicApp
        {
            Content = new AvonicContent { Content = section },
            FlowDirection = variant == "rtl" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
        };
        var pictures = new PreviewCaptureTests.Pictures(root);
        using var scene = new Scene(root, Width, 844);
        // At the capture's scale before the click, as the pointer stays at its pixel when the scale changes.
        scene.Window.SetRenderScaling(2);
        PreviewCaptureTests.Settle(scene, clock, pictures);

        var opener = Assert.Single(Openers(section), c => KitchenSinkSection.GetOpens(c) == opens);
        var centre = opener.TranslatePoint(new Point(opener.Bounds.Width / 2, opener.Bounds.Height / 2), scene.Window)!.Value;
        scene.Window.MouseDown(centre, MouseButton.Left);
        scene.Window.MouseUp(centre, MouseButton.Left);
        // Then away to the corner, over no control: Chromium's phone has no hover (any-hover: none), and a mouse left on the
        // opener would hover it.
        scene.Window.MouseMove(default);

        var frame = PreviewCaptureTests.Capture(scene, clock, pictures);

        var shown = scene.Window.GetVisualDescendants().OfType<AvonicOverlay>().Any(o => o.Parent is OverlayHost && o.IsShown);
        var menuOpen = section.GetVisualDescendants().OfType<AvonicMenu>().Any(m => m.IsOpen());
        Assert.True(shown || menuOpen, $"A click on {opens} opened nothing");
        Save(frame, $"{section.Key}-{opens}-{variant}.png");
    });

    /// <summary>A section's openers in its XAML are the same, in the same order, as those in its Ionic markup.</summary>
    [AvaloniaFact]
    public void Openers_match_the_Ionic_markup() => PreviewCaptureTests.Staged(dark: false, _ =>
    {
        foreach (var type in SectionTypes())
        {
            var section = (KitchenSinkSection)Activator.CreateInstance(type)!;
            using var scene = new Scene(new AvonicApp { Content = new AvonicContent { Content = section } }, Width, 844);
            Assert.Equal(IonicOpeners(type), Openers(section).Select(c => KitchenSinkSection.GetOpens(c)!).ToList());
        }
    });

    /// <summary>The controls in a laid out section that open an overlay, in visual order.</summary>
    private static List<Control> Openers(KitchenSinkSection section) =>
        section.GetVisualDescendants().OfType<Control>().Where(c => KitchenSinkSection.GetOpens(c) is not null).ToList();

    private static List<string> IonicOpeners(Type type)
    {
        var key = type.Name.Replace("Section", "").ToLowerInvariant();
        var file = Path.Combine(RepoRoot.Path, "tools", "kitchen-sink", "sections", key + ".html");
        return File.Exists(file) ? DataOpens().Matches(File.ReadAllText(file)).Select(m => m.Groups[1].Value).ToList() : [];
    }

    [GeneratedRegex("data-opens=\"([^\"]+)\"")]
    private static partial Regex DataOpens();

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
