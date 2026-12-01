using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Smoke;

public partial class MainView : UserControl
{
    public MainView() => AvaloniaXamlLoader.Load(this);
}
