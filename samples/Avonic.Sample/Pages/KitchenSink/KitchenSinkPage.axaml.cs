using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avonic.Components.Behaviors;
using Avonic.Components.Controls;

namespace Avonic.Sample.Pages.KitchenSink;

/// <summary>
/// Every component on one page, in its usual states, to look through for what's off (#293). The toolbar turns on the dark
/// palette, right to left, and a colour for every component that takes one.
/// </summary>
[SamplePage("kitchen sink", Order = 1)]
public partial class KitchenSinkPage : UserControl
{
    // Merged into the application's resources while it's on, as an app does (the theme doesn't merge it itself), so that what
    // opens in an overlay turns dark too.
    private static readonly ResourceInclude DarkPalette = new(new Uri("avares://Avonic.Sample/"))
    {
        Source = new Uri("avares://Avonic.Themes/Tokens/Palettes/Dark.axaml"),
    };

    // The components the colour picker has set: only those whose section gives them no colour of their own, and "none" clears
    // only these.
    private readonly HashSet<AvaloniaObject> _coloured = [];

    public KitchenSinkPage()
    {
        InitializeComponent();
        BuildHeadingsAndJumpList();
        ColorSelect.IonChange += (_, e) => ApplyColor(e.Value as string);
        DetachedFromVisualTree += (_, _) => SetDark(false);
    }

    /// <summary>The sections, in order.</summary>
    public IEnumerable<KitchenSinkSection> SectionControls => Sections.Children.OfType<KitchenSinkSection>();

    private void BuildHeadingsAndJumpList()
    {
        foreach (var section in SectionControls.ToArray())
        {
            var heading = new AvonicListHeader { Content = section.Title, Classes = { "kitchen-sink-heading" } };
            Sections.Children.Insert(Sections.Children.IndexOf(section), heading);

            var chip = new AvonicChip { Items = { section.Title } };
            AutomationProperties.SetName(chip, $"Jump to {section.Title}");
            chip.Click += (_, _) => JumpTo(heading);
            JumpList.Children.Add(chip);
        }
    }

    private void JumpTo(Control heading)
    {
        if (heading.TranslatePoint(default, Sections) is { } at)
            _ = PageContent.ScrollToPoint(null, at.Y, 300);
    }

    private void OnDarkClick(object? sender, RoutedEventArgs e) =>
        SetDark(!(Application.Current?.Resources.MergedDictionaries.Contains(DarkPalette) ?? false));

    private void SetDark(bool dark)
    {
        if (Application.Current is not { } app)
            return;
        var merged = app.Resources.MergedDictionaries;
        if (dark && !merged.Contains(DarkPalette))
            merged.Add(DarkPalette);
        else if (!dark)
            merged.Remove(DarkPalette);
        SetOn(DarkButton, dark);
    }

    private void OnRtlClick(object? sender, RoutedEventArgs e)
    {
        var rtl = PageContent.FlowDirection != FlowDirection.RightToLeft;
        PageContent.FlowDirection = rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        SetOn(RtlButton, rtl);
    }

    // A switch that's on is a solid button; off, the toolbar's own clear fill comes back.
    private static void SetOn(AvonicButton button, bool on)
    {
        if (on)
            button.Fill = ButtonFill.Solid;
        else
            button.ClearValue(AvonicButton.FillProperty);
    }

    /// <summary>
    /// Sets <paramref name="color"/> on every component in the sections that takes a <c>color</c>, or with "none" or null
    /// clears what this set before.
    /// </summary>
    public void ApplyColor(string? color)
    {
        if (color is "none")
            color = null;
        foreach (var section in SectionControls)
            foreach (var target in section.GetLogicalDescendants().OfType<AvaloniaObject>().Where(TakesColor))
            {
                if (!_coloured.Contains(target) && target.IsSet(ColorPalette.ColorProperty))
                    continue; // the section's own colour stays
                if (color is null)
                {
                    target.ClearValue(ColorPalette.ColorProperty);
                    _coloured.Remove(target);
                }
                else
                {
                    target.SetValue(ColorPalette.ColorProperty, color);
                    _coloured.Add(target);
                }
            }
    }

    private static bool TakesColor(AvaloniaObject target) =>
        AvaloniaPropertyRegistry.Instance.GetRegistered(target)
            .Any(p => p.Name == ColorPalette.ColorProperty.Name && p.PropertyType == typeof(string));
}
