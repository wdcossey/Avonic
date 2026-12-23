using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avonic.Components.Behaviors;
using Avonic.Components.Controls;
using Avonic.Sample.Pages.KitchenSink;

namespace Avonic.Components.Tests.Sample;

/// <summary>
/// The kitchen sink's toolbar (#293): the colour picker colours what has no colour of its own and gives it back, the dark switch
/// merges the dark palette into the application while the page is shown, and right to left mirrors the sections.
/// </summary>
public class KitchenSinkPageTests
{
    private static void Settle() => Dispatcher.UIThread.RunJobs();

    private static AvonicBadge Badge(KitchenSinkPage page, string text) =>
        page.SectionControls.OfType<TextSection>().Single().GetLogicalDescendants().OfType<AvonicBadge>()
            .First(b => Equals(b.Content, text));

    private static void Click(AvonicButton button)
    {
        button.RaiseEvent(new RoutedEventArgs(AvonicButton.ClickEvent));
        Settle();
    }

    [AvaloniaFact]
    public void The_colour_picker_colours_what_has_no_colour_of_its_own_and_none_gives_it_back() => InstalledTheme.Run(_ =>
    {
        var page = new KitchenSinkPage();
        using var scene = new Scene(page);
        var plain = Badge(page, "22");
        var danger = Badge(page, "99+");

        page.ApplyColor("tertiary");
        Assert.Equal("tertiary", plain.GetValue(ColorPalette.ColorProperty));
        Assert.Equal("danger", danger.GetValue(ColorPalette.ColorProperty));

        page.ApplyColor("success");
        Assert.Equal("success", plain.GetValue(ColorPalette.ColorProperty));

        page.ApplyColor("none");
        Assert.False(plain.IsSet(ColorPalette.ColorProperty));
        Assert.Equal("danger", danger.GetValue(ColorPalette.ColorProperty));
    });

    [AvaloniaFact]
    public void The_dark_switch_turns_the_app_dark_while_the_page_is_shown() => InstalledTheme.Run(_ =>
    {
        var page = new KitchenSinkPage();
        var scene = new Scene(page);
        IBrush? Background() => page.FindResource(page.ActualThemeVariant, "Avonic.BackgroundColorBrush") as IBrush;
        static bool Dark(IBrush? brush) => brush is ISolidColorBrush { Color: var c } && (c.R + c.G + c.B) / 3 < 128;
        Assert.False(Dark(Background()));

        Click(page.FindControl<AvonicButton>("DarkButton")!);
        Assert.True(Dark(Background()));

        Click(page.FindControl<AvonicButton>("DarkButton")!);
        Assert.False(Dark(Background()));

        Click(page.FindControl<AvonicButton>("DarkButton")!);
        scene.Dispose();
        Assert.False(Dark(Application.Current!.FindResource(Application.Current!.ActualThemeVariant, "Avonic.BackgroundColorBrush") as IBrush));
    });

    [AvaloniaFact]
    public void The_rtl_switch_mirrors_the_sections_and_not_the_toolbar() => InstalledTheme.Run(_ =>
    {
        var page = new KitchenSinkPage();
        using var scene = new Scene(page);
        var rtl = page.FindControl<AvonicButton>("RtlButton")!;

        Click(rtl);
        Assert.Equal(FlowDirection.RightToLeft, page.SectionControls.First().FlowDirection);
        Assert.Equal(FlowDirection.LeftToRight, rtl.FlowDirection);

        Click(rtl);
        Assert.Equal(FlowDirection.LeftToRight, page.SectionControls.First().FlowDirection);
    });

    [AvaloniaFact]
    public void Each_section_has_a_heading_and_a_chip() => InstalledTheme.Run(_ =>
    {
        var page = new KitchenSinkPage();
        using var scene = new Scene(page);
        var chips = page.FindControl<StackPanel>("JumpList")!.Children.OfType<AvonicChip>().ToArray();
        var headings = page.FindControl<StackPanel>("Sections")!.Children.OfType<AvonicListHeader>()
            .Where(h => h.Classes.Contains("kitchen-sink-heading"));

        Assert.Equal(page.SectionControls.Select(s => s.Title), chips.Select(c => c.Items.Cast<object>().Single()));
        Assert.Equal(page.SectionControls.Select(s => s.Title), headings.Select(h => h.Content));
    });
}
