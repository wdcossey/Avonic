using Avalonia;
using Avalonia.Controls;
using Avalonia.Reactive;
using Avalonia.Styling;

namespace Avonic.Components.Overlays;

/// <summary>
/// An element's theme variant, for an overlay shown outside its place to follow (#390). An element that leaves its tree inherits none,
/// so its variant goes null, which would make an overlay that's still open, or on its way out, light: this keeps the last one it had.
/// </summary>
internal sealed class LastThemeVariant(StyledElement element) : IObservable<ThemeVariant>
{
    public IDisposable Subscribe(IObserver<ThemeVariant> observer) =>
        element.GetObservable(ThemeVariantScope.ActualThemeVariantProperty).Subscribe(new AnonymousObserver<ThemeVariant?>(variant =>
        {
            if (variant is not null)
            {
                observer.OnNext(variant);
            }
        }));
}
