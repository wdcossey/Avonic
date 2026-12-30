using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Avonic.Components.Tests;

namespace Avonic.AppTests;

/// <summary>docs/testing-your-app.md says what this project does. Not one of its examples: an app has no such test.</summary>
public class PageTests
{
    private static readonly string Here = RepoRoot.File("tests", "Avonic.AppTests");

    /// <summary>The page's code blocks: each fence's language, and its lines.</summary>
    private static readonly List<(string Language, string[] Lines)> Blocks =
    [
        .. Regex.Matches(Read(RepoRoot.File("docs", "testing-your-app.md")), "^```(\\w*)\n(.*?)^```$", RegexOptions.Multiline | RegexOptions.Singleline)
            .Select(m => (m.Groups[1].Value, Lines(m.Groups[2].Value))),
    ];

    [Fact]
    public void Each_code_block_is_in_this_project_as_it_stands()
    {
        var sources = Directory.EnumerateFiles(Here, "*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".cs", StringComparison.Ordinal) || f.EndsWith(".axaml", StringComparison.Ordinal))
            .Where(f => !Path.GetRelativePath(Here, f).Split(Path.DirectorySeparatorChar).Any(d => d is "bin" or "obj"))
            .Select(f => Lines(Read(f)))
            .ToList();
        var examples = Blocks.Where(b => b.Lines[0] != "<Project Sdk=\"Microsoft.NET.Sdk\">").ToList();

        Assert.Equal(Blocks.Count - 1, examples.Count); // all but the project file, which is the next test's
        Assert.True(examples.Count >= 9, $"The page's examples weren't found: {examples.Count}.");
        Assert.All(examples, b => Assert.True(
            sources.Any(s => Holds(s, b.Lines)),
            $"In docs/testing-your-app.md, but not in a file of tests/Avonic.AppTests:\n{string.Join('\n', b.Lines)}"));
    }

    [Fact]
    public void The_project_file_has_this_projects_framework_and_versions()
    {
        var page = XDocument.Parse(string.Join('\n', Blocks.Single(b => b.Lines[0] == "<Project Sdk=\"Microsoft.NET.Sdk\">").Lines));
        var ours = XDocument.Load(Path.Combine(Here, "Avonic.AppTests.csproj"));
        var central = XDocument.Load(RepoRoot.File("Directory.Packages.props"));
        var avalonia = central.Descendants("AvaloniaVersion").Single().Value;
        var versions = central.Descendants("PackageVersion").ToDictionary(
            e => e.Attribute("Include")!.Value, e => e.Attribute("Version")!.Value.Replace("$(AvaloniaVersion)", avalonia));

        foreach (var property in new[] { "TargetFramework", "OutputType", "IsTestProject" })
        {
            Assert.Equal(ours.Descendants(property).Single().Value, page.Descendants(property).Single().Value);
        }

        // Avalonia and its base theme are the app's, whose project the page's references.
        var mine = ours.Descendants("PackageReference").Select(e => e.Attribute("Include")!.Value).Except(["Avalonia", "Avalonia.Themes.Simple"]);
        Assert.Equal(
            mine.Order().Select(name => (name, versions[name])),
            page.Descendants("PackageReference").Select(e => (e.Attribute("Include")!.Value, e.Attribute("Version")!.Value)).Order());
    }

    [Fact]
    public void The_examples_see_only_the_public_api()
    {
        var me = typeof(PageTests).Assembly.GetName().Name;

        Assert.All(new[] { typeof(Avonic.Components.AvonicConfig), typeof(Avonic.Themes.AvonicTheme) }, type => Assert.DoesNotContain(
            type.Assembly.GetCustomAttributes<InternalsVisibleToAttribute>(), a => a.AssemblyName.Split(',')[0] == me));
    }

    /// <summary>Whether a file has the block's lines, one after another, all indented by the same amount.</summary>
    private static bool Holds(string[] file, string[] block) =>
        Enumerable.Range(0, Math.Max(0, file.Length - block.Length + 1)).Any(start =>
        {
            var indent = file[start].Length - file[start].TrimStart().Length;
            return block.Select((line, i) => (line, there: file[start + i]))
                .All(p => p.there == (p.line.Length == 0 ? "" : new string(' ', indent) + p.line));
        });

    private static string Read(string path) => File.ReadAllText(path).ReplaceLineEndings("\n");

    private static string[] Lines(string text) => text.TrimEnd('\n').Split('\n');
}
