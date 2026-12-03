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

    /// <summary>The same section's file in <c>tools/kitchen-sink/sections/</c>, Ionic's markup for it, without <c>.html</c>.</summary>
    public string Key => GetType().Name.Replace("Section", "").ToLowerInvariant();

    protected override Type StyleKeyOverride => typeof(UserControl);
}
