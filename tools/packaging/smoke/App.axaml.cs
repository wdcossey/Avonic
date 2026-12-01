using Avalonia;
using Avalonia.Markup.Xaml;

namespace Smoke;

public class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);
}
