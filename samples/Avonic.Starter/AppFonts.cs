using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Fonts;

namespace Avonic.Starter;

/// <summary>
/// Roboto for the theme's <c>Avonic.FontFamily</c> (<c>Roboto, Helvetica Neue, sans-serif</c>), from the files this assembly embeds
/// under <c>Assets/Fonts/Roboto/</c>: the recipe in docs/infra/packaging/PACKAGE.md. Without it, text falls back to the system's font
/// wherever Roboto isn't installed.
/// </summary>
public static class AppFonts
{
    private static readonly Uri Roboto = new("fonts:Avonic.Starter.Roboto", UriKind.Absolute);

    public static AppBuilder WithRoboto(this AppBuilder builder) =>
        builder
            .With(new FontManagerOptions
            {
                // Ionic sets its font on <html>, so text outside Avonic's controls is Roboto too.
                DefaultFamilyName = Roboto + "#Roboto",
                FontFamilyMappings = new Dictionary<string, FontFamily> { ["Roboto"] = new(Roboto + "#Roboto") },
            })
            .ConfigureFonts(fonts => fonts.AddFontCollection(
                new EmbeddedFontCollection(Roboto, new Uri("avares://Avonic.Starter/Assets/Fonts/Roboto", UriKind.Absolute))));
}
