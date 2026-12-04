using Avalonia;
using Avalonia.Controls;

namespace Avonic.Sample.Pages.KitchenSink;

/// <summary>
/// One section of the kitchen sink: a family of components in their usual states. The page puts a heading before it from
/// <see cref="Title"/>, a chip for it in the jump list, and sets the colour picker's colour on what's inside it.
/// </summary>
public class KitchenSinkSection : UserControl
{
    /// <summary>Defines the <see cref="Title"/> property.</summary>
    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<KitchenSinkSection, string>(nameof(Title), "");

    /// <summary>The section's heading, and its chip in the jump list.</summary>
    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// Defines the attached <c>Opens</c> property: on a control in a section, the overlay a click on it opens, by the same name as
    /// the <c>data-opens</c> attribute on its counterpart in the section's Ionic markup. The capture test and
    /// <c>tools/kitchen-sink/compare.js</c> click each and compare what opens.
    /// </summary>
    public static readonly AttachedProperty<string?> OpensProperty =
        AvaloniaProperty.RegisterAttached<KitchenSinkSection, Control, string?>("Opens");

    /// <summary>The overlay a click on <paramref name="control"/> opens.</summary>
    public static string? GetOpens(Control control) => control.GetValue(OpensProperty);

    /// <summary>Sets the overlay a click on <paramref name="control"/> opens.</summary>
    public static void SetOpens(Control control, string? value) => control.SetValue(OpensProperty, value);

    /// <summary>The same section's file in <c>tools/kitchen-sink/sections/</c>, Ionic's markup for it, without <c>.html</c>.</summary>
    public string Key => GetType().Name.Replace("Section", "").ToLowerInvariant();

    protected override Type StyleKeyOverride => typeof(UserControl);
}
