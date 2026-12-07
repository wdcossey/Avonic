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
    public static TheoryData<string> Assemblies() => new()
    {
        typeof(AvonicItem).Assembly.GetName().Name!,
        typeof(AvonicTheme).Assembly.GetName().Name!,
        typeof(Roboto).Assembly.GetName().Name!,
    };

    /// <summary>
    /// <c>IsTrimmable</c> marks the assembly, so that an app's trimmer trims it in its default mode (partial, as Android's
    /// Release build has it) and not only with <c>TrimMode=full</c>.
    /// </summary>
    [Theory]
    [MemberData(nameof(Assemblies))]
    public void Each_Library_Is_Marked_Trimmable(string name)
    {
        var assembly = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == name);
        Assert.Contains(assembly.GetCustomAttributes<AssemblyMetadataAttribute>(), a => a is { Key: "IsTrimmable", Value: "True" });
    }

    /// <summary>
    /// The themes load their files by URI, which Avalonia does through the compiled XAML loader its compiler adds to the
    /// assembly, found by name: each constructor keeps it for a trimmed app, by a <see cref="DynamicDependencyAttribute"/> that has
    /// to name the class the compiler really adds, with the method Avalonia calls. A trimmed app without it doesn't start
    /// (measured on main at 3fa14c5: "No precompiled XAML found").
    /// </summary>
    [Theory]
    [InlineData(typeof(AvonicComponentsStyles))]
    [InlineData(typeof(AvonicTheme))]
    public void A_Theme_Keeps_The_Compiled_Xaml_Loader_It_Loads_Its_Files_Through(Type theme)
    {
        var constructor = theme.GetConstructor([typeof(IServiceProvider)])!;
        var dependency = Assert.Single(constructor.GetCustomAttributes<DynamicDependencyAttribute>());
        Assert.Equal(theme.Assembly.GetName().Name, dependency.AssemblyName);
        Assert.True(dependency.MemberTypes.HasFlag(DynamicallyAccessedMemberTypes.PublicMethods));

        var loader = theme.Assembly.GetType(dependency.TypeName!);
        Assert.NotNull(loader);
        Assert.NotNull(loader.GetMethod("TryLoad", BindingFlags.Public | BindingFlags.Static, [typeof(IServiceProvider), typeof(string)]));
    }
}
