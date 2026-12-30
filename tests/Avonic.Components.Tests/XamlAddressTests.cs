using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Metadata;
using Avonic.Components.Animation;
using Avonic.Components.Behaviors;
using Avonic.Components.Controls;
using Avonic.Themes;

namespace Avonic.Components.Tests;

/// <summary>
/// One XAML namespace for Avonic (#459): <c>xmlns:av="https://github.com/wdcossey/Avonic"</c>, in place of a <c>using:</c> for each
/// .NET namespace, so that an app's XAML survives a type moving from one to another.
/// </summary>
public class XamlAddressTests
{
    /// <summary>Part of every app's XAML: changing it, even its case, breaks them all.</summary>
    private const string Address = "https://github.com/wdcossey/Avonic";

    private static readonly Assembly[] Libraries = [typeof(AvonicButton).Assembly, typeof(AvonicTheme).Assembly];

    /// <summary>What each assembly has under the address. A namespace can be added, but never taken away.</summary>
    [Fact]
    public void The_Address_Has_The_Namespaces_Xaml_Uses()
    {
        Assert.Equal(
            ["Avonic.Components", "Avonic.Components.Animation", "Avonic.Components.Behaviors", "Avonic.Components.Controls"],
            Namespaces(typeof(AvonicButton).Assembly));
        Assert.Equal(["Avonic.Themes"], Namespaces(typeof(AvonicTheme).Assembly));

        // The rest, left out on purpose: XAML has no use for them. A new namespace has to be put on one side or the other.
        Assert.Equal(
            ["Avonic.Components.Gestures", "Avonic.Components.Overlays"],
            Libraries.SelectMany(a => a.GetExportedTypes().Select(t => t.Namespace!).Distinct().Except(Namespaces(a)))
                .Where(n => n.StartsWith("Avonic", StringComparison.Ordinal)).Order());
    }

    /// <summary>An editor that adds the address by itself uses this prefix, the one the docs, the sample and the starter have.</summary>
    [Fact]
    public void Editors_Are_Given_The_Prefix_Av() => Assert.All(Libraries, assembly =>
    {
        var prefix = Assert.Single(assembly.GetCustomAttributes<XmlnsPrefixAttribute>());
        Assert.Equal((Address, "av"), (prefix.XmlNamespace, prefix.Prefix));
    });

    /// <summary>
    /// A name in XAML is looked for in each namespace under its address, and the first type found is taken, with no warning for
    /// another of the same name: an app then gets the wrong one, or crashes when it starts, as the field for an <c>x:Name</c> can be
    /// of one type and the element of the other. An internal type is found too, and hides a public one from an app, which can't
    /// use it. (All three tried with small assemblies, on Avalonia 12.1.4.) A markup extension's name is with and without its
    /// <c>Extension</c>, as XAML has it.
    /// </summary>
    [Fact]
    public void No_Other_Type_Under_The_Address_Has_A_Public_Types_Name()
    {
        var types = Libraries.SelectMany(a => a.GetTypes().Where(t => !t.IsNested && Namespaces(a).Contains(t.Namespace))).ToList();
        Assert.Contains(typeof(AvonicButton), types);
        Assert.Contains(typeof(AvonicTheme), types);

        // CubicBezier and CubicBezierExtension, in one namespace, are told apart as they were with `using:`.
        var clashes = types.GroupBy(t => t.Name.EndsWith("Extension", StringComparison.Ordinal) ? t.Name[..^"Extension".Length] : t.Name)
            .Where(g => g.Any(t => t.IsPublic) && g.Select(t => t.Namespace).Distinct().Count() > 1)
            .Select(g => string.Join(" and ", g.Select(t => t.FullName)));

        Assert.Empty(clashes);
    }

    /// <summary>In one file, the address and the <c>using:</c> form of each namespace give the same type.</summary>
    [AvaloniaTheory]
    [InlineData(typeof(AvonicComponentsStyles))]
    [InlineData(typeof(AvonicAnimation))]
    [InlineData(typeof(Activatable))]
    [InlineData(typeof(AvonicButton))]
    [InlineData(typeof(AvonicTheme))]
    public void The_Address_And_Using_Give_The_Same_Type(Type type)
    {
        var usage = Assert.IsType<Border>(Usage(type.Namespace!));

        Assert.Equal(type, usage.Tag);
        Assert.Equal(type, usage.DataContext);
    }

    [AvaloniaFact]
    public void Elements_Attached_Properties_Extensions_And_Selectors_Work_Through_The_Address()
    {
        var page = Assert.IsType<Border>(Usage("Page"));

        Assert.Equal(CssBoxShadow.Parse("0 0 10px red"), page.BoxShadow);
        Assert.IsType<CubicBezierEasing>(page.Tag);
        Assert.Equal(2, FlexRow.GetFlex(page));

        // The selector's av|AvonicNote is the type of <c:AvonicNote> too.
        using var scene = new Scene(page);
        var notes = Assert.IsType<StackPanel>(page.Child).Children;
        Assert.Equal(2, notes.Count);
        Assert.All(notes, note => Assert.Equal("styled", Assert.IsType<AvonicNote>(note).Tag));
    }

    private static IEnumerable<string> Namespaces(Assembly assembly) => assembly.GetCustomAttributes<XmlnsDefinitionAttribute>()
        .Where(d => d.XmlNamespace == Address).Select(d => d.ClrNamespace).Order(StringComparer.Ordinal);

    private static object? Usage(string key)
    {
        var usage = new ResourceInclude(new Uri("avares://Avonic.Components.Tests/"))
        {
            Source = new Uri("avares://Avonic.Components.Tests/XamlAddressUsage.axaml"),
        };
        Assert.True(usage.TryGetResource(key, null, out var value), key);
        return value;
    }
}
