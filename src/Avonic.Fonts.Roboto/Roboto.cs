using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Fonts;

namespace Avonic.Fonts;

/// <summary>
/// Makes the plain family name <c>Roboto</c> resolve to the Roboto files this assembly embeds (Roboto 3.015, static and
/// unhinted, at 400, 500 and 700), so that the theme's <c>Avonic.FontFamily</c> (<c>Roboto, Helvetica Neue, sans-serif</c>)
/// finds them unchanged. The theme and the components don't ship Roboto, as Ionic doesn't; this package is opt-in.
/// </summary>
public static class Roboto
{
    /// <summary>The collection's key, for <c>fonts:Avonic.Roboto#Roboto</c>.</summary>
    public static readonly Uri CollectionKey = new("fonts:Avonic.Roboto", UriKind.Absolute);

    /// <summary>Where the files are embedded in this assembly.</summary>
    public static readonly Uri Source = new("avares://Avonic.Fonts.Roboto/Fonts/Roboto", UriKind.Absolute);

    /// <summary>
    /// Registers the files as a font collection and maps <c>Roboto</c> to it. In Avalonia 12.1 a mapping is
    /// applied before the system's fonts are asked, so an installed Roboto doesn't win over these files.
    /// It's also the default family, as Ionic sets its font on <c>html</c>: text outside Avonic's controls, such
    /// as a plain <c>TextBlock</c>, is Roboto too, and measures the same on every machine.
    /// This replaces any <see cref="FontManagerOptions"/> the app set before.
    /// </summary>
    /// <param name="builder">The app's builder, where it's configured (<c>Program.cs</c> on a desktop).</param>
    /// <returns>The same builder, for chaining.</returns>
    public static AppBuilder WithRoboto(this AppBuilder builder) =>
        builder
            .With(new FontManagerOptions
            {
                DefaultFamilyName = CollectionKey + "#Roboto",
                FontFamilyMappings = new Dictionary<string, FontFamily>
                {
                    ["Roboto"] = new FontFamily(CollectionKey + "#Roboto"),
                },
            })
            .ConfigureFonts(fonts => fonts.AddFontCollection(new EmbeddedFontCollection(CollectionKey, Source)));
}
