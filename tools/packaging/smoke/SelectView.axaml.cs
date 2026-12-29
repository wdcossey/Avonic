using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Smoke;

/// <summary>Two selects whose options are <see cref="Shop"/>'s.</summary>
public partial class SelectView : UserControl
{
    public SelectView() => AvaloniaXamlLoader.Load(this);
}

/// <summary>A view model with the options of a select, which only compiled bindings read.</summary>
public sealed class Shop
{
    public Shop() => Size = Sizes[0];

    public ObservableCollection<Size> Sizes { get; } = [new("s", "Small", true), new("l", "Large", false)];

    public string? Code { get; set; } = "l";

    public Size? Size { get; set; }
}

/// <summary>One of <see cref="Shop"/>'s sizes.</summary>
public sealed record Size(string Code, string Text, bool InStock);
