using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Avonic.Components.Controls;
using Avonic.Fonts;
using Avonic.Themes;

namespace Avonic.Components.Tests;

/// <summary>
/// The packages are trimmable (#349, docs/infra/packaging/README.md, "Trimming and AOT"). A trimmed app is run by the
/// packaging smoke run (tools/packaging/pack.cs); these check, in every build, what it depends on.
/// </summary>
public class TrimmingTests
{
    /// <summary>
    /// <c>IsTrimmable</c> marks the assembly, so that an app's trimmer trims it in its default mode (partial, as Android's
    /// Release build has it) and not only with <c>TrimMode=full</c>.
    /// </summary>
    [Theory]
    [InlineData(typeof(AvonicItem))]
    [InlineData(typeof(AvonicTheme))]
    [InlineData(typeof(Roboto))]
    public void Each_Library_Is_Marked_Trimmable(Type typeInIt) =>
        Assert.Contains(typeInIt.Assembly.GetCustomAttributes<AssemblyMetadataAttribute>(), a => a is { Key: "IsTrimmable", Value: "True" });

    /// <summary>
    /// The theme loads its <c>Styles/</c> files by URI, which Avalonia does through the compiled XAML loader its compiler adds to the
    /// assembly, found by name, and an app merges <c>Tokens/Palettes/Dark.axaml</c> and <c>Css/Typography.axaml</c> the same way: each
    /// method that loads one keeps it for a trimmed app, by a <see cref="DynamicDependencyAttribute"/> that has to name the class the
    /// compiler really adds, with the method Avalonia calls. A trimmed app without it doesn't start (measured on main at 3fa14c5:
    /// "No precompiled XAML found").
    /// </summary>
    [Fact]
    public void The_Theme_Keeps_The_Compiled_Xaml_Loader_Its_Files_Are_Loaded_Through()
    {
        var theme = typeof(AvonicTheme);

        // Every method that makes an include, and only those, keeps the loader.
        var includes = Includes(theme);
        Assert.NotEmpty(includes);
        foreach (var include in includes)
        {
            var dependency = Assert.Single(include.GetCustomAttributes<DynamicDependencyAttribute>());
            Assert.Equal(theme.Assembly.GetName().Name, dependency.AssemblyName);
            Assert.True(dependency.MemberTypes.HasFlag(DynamicallyAccessedMemberTypes.PublicMethods));

            var loader = theme.Assembly.GetType(dependency.TypeName!);
            Assert.NotNull(loader);
            Assert.NotNull(loader.GetMethod("TryLoad", BindingFlags.Public | BindingFlags.Static, [typeof(IServiceProvider), typeof(string)]));
        }
    }

    /// <summary>
    /// Each project's dictionaries are one, built by a class of its own (Directory.Build.targets, #350), which needs no reflection: the
    /// component stubs load nothing by URI any more.
    /// </summary>
    [Fact]
    public void The_Component_Stubs_Load_Nothing_By_Uri() =>
        Assert.Empty(Includes(typeof(AvonicComponentsStyles)));

    private static List<MethodInfo> Includes(Type theme) =>
        theme.GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Where(m => m.ReturnType == typeof(Avalonia.Markup.Xaml.Styling.ResourceInclude) || m.ReturnType == typeof(Avalonia.Markup.Xaml.Styling.StyleInclude))
            .ToList();
}
