#!/usr/bin/env dotnet
#:property ManagePackageVersionsCentrally=false
#:property TargetFramework=net11.0
#:property TreatWarningsAsErrors=false
// A file-based app is set up for native AOT by default, which brings the ILCompiler package in: this one runs with dotnet run only.
#:property PublishAot=false

// Writes the content of the package Avonic.Templates, the `dotnet new` templates avonic-app, avonic-blank and avonic-page, from the
// starter (samples/Avonic.Starter and its heads) and the files in src/Avonic.Templates. How, and what to do when it stops:
// tools/templates/README.md. tools/packaging/pack.cs runs it before it packs.
//
//   dotnet run tools/templates/generate.cs                             into artifacts/templates, at Directory.Build.props' version
//   dotnet run tools/templates/generate.cs -- --version 0.0.1-alpha.2  the version of Avonic the apps reference
//
// It stops at the first thing it doesn't understand, naming the file and the line, rather than write a template that's wrong.

using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

var repo = FindRoot();
string? version = null;
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--version" && i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal)) version = args[++i];
    else
    {
        Console.Error.WriteLine($"{args[i]}: only --version <version> is known.");
        return 2;
    }
}

const string Starter = "Avonic.Starter";
const string StarterTitle = "Avonic Starter";
string[] projects = [Starter, $"{Starter}.Desktop", $"{Starter}.Android"];

// What only avonic-app has: the tasks. A file avonic-blank has one of its own for (src/Avonic.Templates/blank) isn't listed here.
string[] notInBlank =
[
    "Avonic.Starter/Models/TodoItem.cs",
    "Avonic.Starter/ViewModels/NewTaskViewModel.cs",
    "Avonic.Starter/ViewModels/TasksViewModel.cs",
    "Avonic.Starter/ViewModels/TodoViewModel.cs",
    "Avonic.Starter/Views/NewTaskForm.axaml",
    "Avonic.Starter/Views/NewTaskForm.axaml.cs",
    "Avonic.Starter/Views/TaskActions.cs",
    "Avonic.Starter/Views/TaskPage.axaml",
    "Avonic.Starter/Views/TaskPage.axaml.cs",
    "Avonic.Starter/Views/TasksPage.axaml",
    "Avonic.Starter/Views/TasksPage.axaml.cs",
];

// What the sample says that an app made from it shouldn't, and what the blank app needs beside a condition. Each has to match once.
Edit[] edits =
[
    new("Avonic.Starter/README.md", null, null),
    new("Avonic.Starter/Views/HomePage.axaml", "Copy it, rename it and make it yours: every page", "Make it yours: every page", Only: "avonic-app"),
    new("Avonic.Starter/ViewModels/TasksViewModel.cs",
        "Title = \"Read the starter's README\", Notes = \"samples/Avonic.Starter/README.md: how to make it your own.\"",
        "Title = \"Read the README\", Notes = \"What's where in the code, and how to add a page.\"", Only: "avonic-app"),
    // The settings are a tab's root in the starter, and a page pushed on the home page's nav in the blank app.
    new("Avonic.Starter/Views/SettingsPage.axaml",
        "                <av:AvonicTitle Content=\"Settings\" />\n",
        """
                        <av:AvonicToolbar.StartContent>
                            <av:AvonicButtons>
                                <av:AvonicBackButton />
                            </av:AvonicButtons>
                        </av:AvonicToolbar.StartContent>
                        <av:AvonicTitle Content="Settings" />

        """, Only: "avonic-blank"),
    new("Avonic.Starter/Views/SettingsPage.axaml", "The settings, the root of the settings tab's nav: lists", "The settings, pushed by the home page: lists", Only: "avonic-blank"),
];

Template[] templates =
[
    new("avonic-app", "App", "Avonic App",
        "An Avalonia app made with Avonic, Ionic's components, for desktop and Android: three tabs, a task list, settings, light and dark.", null),
    new("avonic-blank", "Blank", "Avonic Blank App",
        "An Avalonia app made with Avonic, Ionic's components, for desktop and Android: one page, and settings with light and dark.", "blank"),
];

try
{
    version ??= PropsValue("Directory.Build.props", "VersionPrefix") +
        (PropsValue("Directory.Build.props", "VersionSuffix") is { Length: > 0 } suffix ? $"-{suffix}" : "");
    if (!Regex.IsMatch(version, @"^\d+\.\d+\.\d+(\.\d+)?(-[0-9A-Za-z.-]+)?$")) throw new Stop($"{version} isn't a version such as 0.0.1-alpha.2.");

    var output = Path.Combine(repo, "artifacts", "templates");
    var sources = Path.Combine(repo, "src", "Avonic.Templates");
    var packages = PackageVersions();
    var written = new Dictionary<string, int>();

    // Everything worked out first, then written: a run that stops leaves no half of a package to pack by mistake.
    if (Directory.Exists(output)) Directory.Delete(output, recursive: true);
    var files = new SortedDictionary<string, string>(StringComparer.Ordinal);

    foreach (var template in templates)
    {
        // The starter's files, then the blank app's own in place of them, then what a sample doesn't have. By their paths in samples/.
        var from = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var project in projects) AddTree(from, Path.Combine(repo, "samples"), project);
        if (template.Overlay is { } overlay)
        {
            foreach (var file in notInBlank)
            {
                if (!from.Remove(file)) throw new Stop($"samples/{file} isn't there: generate.cs's notInBlank lists it, as the tasks' part of the starter. Correct the list.");
            }

            AddTree(from, Path.Combine(sources, overlay), "");
        }

        AddTree(from, Path.Combine(sources, "common"), "");
        foreach (var edit in edits.Where(e => e.Find is null))
        {
            if (!from.Remove(edit.File)) throw new Stop($"samples/{edit.File} isn't there: generate.cs leaves it out by name. Correct its edits.");
        }

        foreach (var (path, source) in from)
        {
            var text = ReadText(source);
            var name = Relative(source);
            string result;
            if (path == ".template.config/template.json") result = Configure(text, template);
            else if (path.StartsWith(".template.config/", StringComparison.Ordinal)) result = text;
            else
            {
                result = Resolve(text, name, new() { ["app"] = template.ShortName == "avonic-app", ["repo"] = false });
                foreach (var edit in edits.Where(e => e.File == path && e.Find is not null && (e.Only is null || e.Only == template.ShortName)))
                {
                    var count = Count(result, edit.Find!);
                    if (count != 1)
                    {
                        throw new Stop($"{name}: an edit for {template.ShortName} expects this text once, and it's there {count} times:\n\n{edit.Find}\n\n" +
                            "The file has changed since the edit was written: correct the edit in tools/templates/generate.cs (its list `edits`), or drop it if it isn't needed.");
                    }

                    result = result.Replace(edit.Find!, edit.With);
                }

                if (path.EndsWith(".csproj", StringComparison.Ordinal)) result = Packages(result, name, packages);
                result = Names(result, path);
                Check(result, name, template);
            }

            files[$"{template.ShortName}/{Rename(path)}"] = result;
        }

        // An edit whose file is gone, or is in no template any more, changes nothing, silently.
        foreach (var edit in edits.Where(e => e.Find is not null && (e.Only is null || e.Only == template.ShortName) && !from.ContainsKey(e.File)))
            throw new Stop($"{edit.File} isn't in {template.ShortName}, and generate.cs has an edit for it. Correct its list `edits`.");
        written[template.ShortName] = from.Count;
    }

    var page = new SortedDictionary<string, string>(StringComparer.Ordinal);
    AddTree(page, Path.Combine(sources, "page"), "");
    foreach (var (path, source) in page) files[$"avonic-page/{path}"] = ReadText(source);
    written["avonic-page"] = page.Count;

    // UTF-8 with no byte order mark, and \n: the same bytes on every machine, so that packing a commit again gives the same package.
    foreach (var (path, text) in files)
    {
        var target = Path.Combine(output, path.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllText(target, text, new UTF8Encoding(false));
    }

    Console.WriteLine($"Generated {string.Join(", ", written.Select(w => $"{w.Key} ({w.Value} files)"))} for Avonic {version} in {output}");
    return 0;
}
catch (Stop e)
{
    Console.Error.WriteLine($"generate.cs: {e.Message}");
    return 1;
}

// template.json: one file for both apps, but for what names them.
static string Configure(string json, Template template)
{
    var root = JsonNode.Parse(json)!.AsObject();
    foreach (var (key, value) in new[]
    {
        ("identity", $"Avonic.Templates.{template.Id}.CSharp"), ("groupIdentity", $"Avonic.Templates.{template.Id}"),
        ("name", template.Name), ("shortName", template.ShortName), ("description", template.Description),
    })
    {
        if (!root.ContainsKey(key)) throw new Stop($"src/Avonic.Templates/common/.template.config/template.json has no {key} for generate.cs to fill in.");
        root[key] = value;
    }

    return root.ToJsonString(new JsonSerializerOptions
    {
        WriteIndented = true, NewLine = "\n", Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    }) + "\n";
}

// The template engine's conditions, each marker on a line of its own: `//#if (x)` and `//#endif` in C#, `<!--#if (x) -->` and
// `<!--#endif -->` elsewhere. Those of `known` are settled here and their markers taken out; roboto's and android's stay for the engine.
static string Resolve(string text, string name, Dictionary<string, bool> known)
{
    string[] engine = ["roboto", "android"];
    var isCSharp = name.EndsWith(".cs", StringComparison.Ordinal);
    var marker = isCSharp
        ? new Regex(@"^\s*//#(?<word>\w+)\s*(\((?<condition>[^)]*)\))?\s*$")
        : new Regex(@"^\s*<!--#(?<word>\w+)\s*(\((?<condition>[^)]*)\))?\s*-->\s*$");
    var lines = new List<string>();
    // For each open condition: whether its lines are kept, whether its markers are, and where it began.
    var open = new Stack<(bool Keep, bool Markers, int Line)>();
    var number = 0;
    var dropped = false;
    foreach (var line in text.Split('\n'))
    {
        number++;
        var keep = open.All(o => o.Keep);
        var match = marker.Match(line);
        if (!match.Success)
        {
            // A real #if, which the engine would take for one of its own, a marker with something beside it, or one in another file's syntax.
            if (Regex.IsMatch(line, isCSharp ? @"^\s*#\s*(if|elif|else|endif)\b|//\s*#(if|else|elseif|endif)|<!--\s*#" : @"<!--\s*#|//\s*#(if|endif)"))
                throw new Stop($"{name}({number}): a condition is a line of its own, {(isCSharp ? "`//#if (app)` and `//#endif`" : "`<!--#if (app) -->` and `<!--#endif -->`")}: {line.Trim()}");
            // Lines taken out between two blank ones leave one blank line, not two.
            if (keep && !(dropped && line.Trim() == "" && (lines.Count == 0 || lines[^1].Trim() == ""))) lines.Add(line);
            if (keep && line.Trim() != "") dropped = false;
            continue;
        }

        switch (match.Groups["word"].Value)
        {
            case "if":
                var condition = Regex.Match(match.Groups["condition"].Value.Trim(), @"^(?<not>!?)(?<symbol>\w+)$");
                var symbol = condition.Groups["symbol"].Value;
                if (condition.Success && known.TryGetValue(symbol, out var value))
                {
                    var on = value != (condition.Groups["not"].Value == "!");
                    dropped |= !on;
                    open.Push((on, false, number));
                }
                else if (condition.Success && engine.Contains(symbol))
                {
                    if (keep) lines.Add(line);
                    open.Push((true, true, number));
                }
                else
                {
                    throw new Stop($"{name}({number}): the condition is one of {string.Join(", ", known.Keys.Concat(engine))}, or !one of them: {line.Trim()}");
                }

                break;
            case "endif":
                if (!open.TryPop(out var closed)) throw new Stop($"{name}({number}): an #endif with no #if.");
                if (closed.Markers && open.All(o => o.Keep)) lines.Add(line);
                break;
            default:
                throw new Stop($"{name}({number}): only #if and #endif are known: {line.Trim()}");
        }
    }

    if (open.TryPeek(out var left)) throw new Stop($"{name}({left.Line}): this #if has no #endif.");
    return string.Join('\n', lines);
}

// A project of the repository as the package it packs, and every package with the version Directory.Packages.props gives it.
string Packages(string text, string name, Dictionary<string, string> versions)
{
    text = Regex.Replace(text, """<ProjectReference Include="[^"]*[\\/]src[\\/](?<id>[^\\/"]+)[\\/]\k<id>\.csproj" />""",
        m => $"""<PackageReference Include="{m.Groups["id"].Value}" Version="{version}" />""");
    text = Regex.Replace(text, """<PackageReference Include="(?<id>[^"]+)" />""", m => versions.TryGetValue(m.Groups["id"].Value, out var v)
        ? $"""<PackageReference Include="{m.Groups["id"].Value}" Version="{v}" />"""
        : throw new Stop($"{name}: {m.Groups["id"].Value} has no version in Directory.Packages.props."));
    foreach (Match reference in Regex.Matches(text, @"<PackageReference\b[^>]*>"))
    {
        if (!Regex.IsMatch(reference.Value, """^<PackageReference Include="[^"]+" Version="[^"$]+" />$"""))
            throw new Stop($"{name}: generate.cs reads a package as `<PackageReference Include=\"…\" />`, and can't give this one a version: {reference.Value}");
    }

    foreach (Match reference in Regex.Matches(text, @"<ProjectReference\b[^>]*>"))
    {
        if (!Regex.IsMatch(reference.Value, """^<ProjectReference Include="\.\.\\Avonic\.Starter[\w.]*\\Avonic\.Starter[\w.]*\.csproj" />$"""))
            throw new Stop($"{name}: a reference to neither the starter nor a project of src/: {reference.Value}");
    }

    // The root namespace the SDK works out from a project's name isn't always a namespace (3d Viewer), so it's written.
    var head = Regex.Match(name, @"\.Starter(?<head>\.\w+)?\.csproj$").Groups["head"].Value;
    if (text.Contains("<RootNamespace>", StringComparison.Ordinal) || Count(text, "</TargetFramework>\n") != 1)
        throw new Stop($"{name}: generate.cs writes a RootNamespace after the project's one <TargetFramework> line, and expects none there.");
    return text.Replace("</TargetFramework>\n", $"</TargetFramework>\n    <RootNamespace>AVONIC_APP_NAMESPACE{head}</RootNamespace>\n");
}

// The starter's name, by where it is, as the placeholder of the form that place needs (template.json's symbols).
static string Names(string text, string path)
{
    text = Regex.Replace(text, "<ApplicationId>[^<]*</ApplicationId>", "<ApplicationId>AVONIC_APP_ID</ApplicationId>");
    text = text.Replace(StarterTitle, "AVONIC_APP_TITLE");
    // Projects, folders and the assembly.
    if (Path.GetExtension(path) is ".csproj" or ".slnx" or ".md") return text.Replace(Starter, "AVONIC_APP_PROJECT");
    // In code: the assembly, in a resource's address, and a string that's the name alone (JsonStore.AppFolderName). The rest are namespaces.
    text = text.Replace($"avares://{Starter}/", "avares://AVONIC_APP_PROJECT/");
    if (path.EndsWith(".cs", StringComparison.Ordinal)) text = text.Replace($"\"{Starter}\"", "\"AVONIC_APP_PROJECT\"");
    return text.Replace(Starter, "AVONIC_APP_NAMESPACE");
}

static string Rename(string path) => path.Replace(Starter, "AVONIC_APP_PROJECT");

// What an app made from this mustn't say: anything of the sample or of this repository's folders, and, in the blank app, of the tasks.
static void Check(string text, string name, Template template)
{
    // A link to Avonic's docs on GitHub is the library's, and an app's owner can follow it.
    var number = 0;
    foreach (var line in text.Split('\n'))
    {
        number++;
        var read = Regex.Replace(line, @"https://github\.com/wdcossey/Avonic[\w/.#-]*", "");
        if (Regex.Match(read, @"starter|wdcossey|the repository|the sample|\b(samples|docs|tests|tools|src)[/\\]|Directory\.(Build|Packages)\.props|\.slnf\b|(^|[^\w])\.\.[\\/]\.\.[\\/]", RegexOptions.IgnoreCase) is { Success: true } found)
            throw new Stop($"{name}: {template.ShortName} would say `{found.Value}`, which is the sample's or this repository's: {line.Trim()}\n" +
                "Reword it in the starter, put it between `#if (repo)` and `#endif`, or give generate.cs an edit for it.");
        // Task, .NET's, is always the type; the app's tasks are in words, or in TodoItem's and TasksPage's names.
        if (template.Overlay is not null && Regex.Match(read, @"\btasks?\av|Todo|Tasks|TaskPage|TaskActions|NewTask") is { Success: true } task && !read.Contains("Threading.Tasks", StringComparison.Ordinal))
            throw new Stop($"{name}: {template.ShortName}, which has no tasks, would say `{task.Value}`: {line.Trim()}\n" +
                "Put it between `#if (app)` and `#endif` in the starter, or list the file in generate.cs's notInBlank.");
    }
}

// The files under a folder, by their path in it, without what a build or an IDE left there. pack.cs has checked that git knows the rest.
void AddTree(SortedDictionary<string, string> files, string root, string folder)
{
    var start = Path.Combine(root, folder);
    if (!Directory.Exists(start)) throw new Stop($"{Relative(start)} isn't there.");
    foreach (var file in Directory.EnumerateFiles(start, "*", SearchOption.AllDirectories))
    {
        var path = Path.GetRelativePath(root, file).Replace('\\', '/');
        if (path.Split('/').Any(part => part is "bin" or "obj" or ".vs" or ".idea") || path.EndsWith(".user", StringComparison.Ordinal)) continue;
        files[path] = file;
    }
}

string ReadText(string file)
{
    if (Path.GetExtension(file) is not (".cs" or ".axaml" or ".csproj" or ".xml" or ".md" or ".json" or ".slnx"))
        throw new Stop($"{Relative(file)}: generate.cs knows no {Path.GetExtension(file)} files. If it's text, add it in ReadText; a binary file needs copying as it is.");
    return File.ReadAllText(file).Replace("\r\n", "\n");
}

Dictionary<string, string> PackageVersions()
{
    var text = File.ReadAllText(Path.Combine(repo, "Directory.Packages.props"));
    var avalonia = PropsValue("Directory.Packages.props", "AvaloniaVersion");
    return Regex.Matches(text, """<PackageVersion Include="(?<id>[^"]+)"\s+Version="(?<version>[^"]+)" />""")
        .ToDictionary(m => m.Groups["id"].Value, m => m.Groups["version"].Value.Replace("$(AvaloniaVersion)", avalonia));
}

string PropsValue(string file, string name)
{
    var match = Regex.Match(File.ReadAllText(Path.Combine(repo, file)), $"<{name}>([^<]*)</{name}>");
    if (!match.Success) throw new Stop($"{name} isn't in {file}.");
    return match.Groups[1].Value.Trim();
}

string Relative(string file) => Path.GetRelativePath(repo, file).Replace('\\', '/');

static int Count(string text, string part) => (text.Length - text.Replace(part, "").Length) / part.Length;

// The repository's root: this file's folder two up, as `dotnet run` gives it, or the first folder up from here with Avonic.slnx.
static string FindRoot()
{
    if (AppContext.GetData("EntryPointFileDirectoryPath") is string scriptDir)
        return Path.GetFullPath(Path.Combine(scriptDir, "..", ".."));
    for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
    {
        if (File.Exists(Path.Combine(dir.FullName, "Avonic.slnx"))) return dir.FullName;
    }
    throw new InvalidOperationException("Run it inside the Avonic repository.");
}

/// <summary>A project template: its short name, its identity's last part, what lists show, and its folder of own files, if it has one.</summary>
internal sealed record Template(string ShortName, string Id, string Name, string Description, string? Overlay);

/// <summary>One text of one file, replaced, in every app or in one. With no text to find, the file is left out.</summary>
internal sealed record Edit(string File, string? Find, string? With, string? Only = null);

/// <summary>Something the generator doesn't understand, with what to do about it.</summary>
internal sealed class Stop(string message) : Exception(message);
