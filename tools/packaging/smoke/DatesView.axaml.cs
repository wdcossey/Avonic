using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Smoke;

public partial class DatesView : UserControl
{
    public DatesView() => AvaloniaXamlLoader.Load(this);
}

/// <summary>What <see cref="DatesView"/> binds: a date and time, a day and a time.</summary>
public sealed class DatesModel
{
    public DateTime When { get; set; } = new(2023, 6, 15, 13, 47, 0);

    public DateOnly From { get; set; } = new(2023, 6, 10);

    public TimeOnly? At { get; set; }
}
