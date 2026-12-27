#!/usr/bin/env dotnet
#:property ManagePackageVersionsCentrally=false
#:property TargetFramework=net11.0
#:property TreatWarningsAsErrors=false
// net11.0, the SDK's own (global.json), so that no other runtime has to be installed to run it.
// A file-based app is set up for native AOT by default, which brings the ILCompiler package in: this one runs with dotnet run only.
#:property PublishAot=false

// Installs the packed Avonic.Templates as a developer would, but into a template hive of its own, and makes an app of each template
// with each option, outside the repository, from the packages in one folder and nuget.org. Then reads what was made, builds the
// desktop heads with warnings as errors, and starts each in a headless window (host/). tools/packaging/pack.cs runs it; what it
// checks is in tools/templates/README.md.
//
//   dotnet run tools/templates/smoke.cs                    the packages in artifacts/packages, which pack.cs made
//   dotnet run tools/templates/smoke.cs -- --android       builds the Android heads instead (the android workload; $ANDROID_HOME)
//   dotnet run tools/templates/smoke.cs -- --packages <folder> --cache <folder> --work <folder> --frames <folder> --keep
//
// --cache is NuGet's package folder: one of its own by default, as this version may have been packed before, with other contents.
// --work is where the apps are made (deleted after, unless --keep, or given by a caller that deletes it). --frames keeps pictures.

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security;
using System.Text.RegularExpressions;

var repo = FindRoot();
var options = new Dictionary<string, string>();
string[] withValue = ["--packages", "--cache", "--work", "--frames"];
for (var i = 0; i < args.Length; i++)
{
    if (args[i] is "--android" or "--keep") options[args[i]] = "";
    else if (withValue.Contains(args[i]) && i + 1 < args.Length) options[args[i]] = Path.GetFullPath(args[++i]);
    else
    {
        Console.Error.WriteLine($"{args[i]}: smoke.cs takes --android, --keep, and {string.Join(", ", withValue)} with a folder.");
        return 2;
    }
}

var packages = options.GetValueOrDefault("--packages", Path.Combine(repo, "artifacts", "packages"));
var found = Directory.Exists(packages) ? Directory.GetFiles(packages, "Avonic.Templates.*.nupkg") : [];
if (found.Length != 1)
{
    Console.Error.WriteLine($"{packages} has {found.Length} Avonic.Templates packages, not one: run tools/packaging/pack.cs first.");
    return 1;
}

var version = Path.GetFileNameWithoutExtension(found[0])["Avonic.Templates.".Length..];
var avalonia = Regex.Match(File.ReadAllText(Path.Combine(repo, "Directory.Packages.props")), "<AvaloniaVersion>([^<]+)<").Groups[1].Value;

// Both templates, each option at its default and at its other value, and between them a name with a dot, one with a hyphen, one with a
// space and a leading digit, and ones in lower case (tools/templates/README.md, "Names").
App[] apps =
[
    new("avonic-app", "Smoke.Tabs", "Smoke.Tabs", "Smoke.Tabs", "com.example.smoke.tabs", Page: "Profile"),
    new("avonic-app", "smoke-tabs", "smoke-tabs", "smoke_tabs", null, Roboto: false),
    new("avonic-blank", "3d Smoke", "3d_Smoke", "_3d_Smoke", "org.contoso.smoke3d", AppIdOption: "org.contoso.smoke3d", Page: "Profile"),
    new("avonic-blank", "smokeblank", "smokeblank", "smokeblank", null, Roboto: false),
];
// The Android heads: the default id made from a name no id can have, and one given.
App[] androidApps = [new("avonic-app", "3d smoke-tabs", "3d_smoke-tabs", "_3d_smoke_tabs", "com.example.app3dsmoketabs"), apps[2]];

var isAndroid = options.ContainsKey("--android");
var ownsWork = !options.ContainsKey("--work");
var work = ownsWork ? Directory.CreateTempSubdirectory("avonic-templates-").FullName : options["--work"];
var cache = options.GetValueOrDefault("--cache", Path.Combine(work, "packages"));
var hive = Path.Combine(work, "hive");
var failures = new List<string>();
using var onExit = PosixSignalRegistration.Create(PosixSignal.SIGINT, _ => Clean());
try
{
    Directory.CreateDirectory(work);
    File.Copy(Path.Combine(repo, "global.json"), Path.Combine(work, "global.json"), overwrite: true);
    File.WriteAllText(Path.Combine(work, "nuget.config"), $"""
        <?xml version="1.0" encoding="utf-8"?>
        <configuration>
          <packageSources>
            <clear />
            <add key="local" value="{SecurityElement.Escape(packages)}" />
            <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
          </packageSources>
          <packageSourceMapping>
            <packageSource key="local">
              <package pattern="Avonic" />
              <package pattern="Avonic.*" />
            </packageSource>
            <packageSource key="nuget.org">
              <package pattern="*" />
            </packageSource>
          </packageSourceMapping>
        </configuration>

        """);

    if (!Timed("install", () => New(work, ["install", found[0]]))) return Finish();
    var made = isAndroid ? androidApps : apps;
    Timed("make", () =>
    {
        foreach (var app in made) Make(app);
        if (!isAndroid) PageOutsideAProject();
        return true;
    });
    if (failures.Count > 0) return Finish();

    if (isAndroid) Timed("build the Android heads", () => { foreach (var app in made) BuildAndroid(app); return true; });
    else if (Timed("build the desktop heads", () => BuildDesktop(made))) Timed("start", () => { Task.WaitAll(made.Select(a => Task.Run(() => Start(a)))); return true; });
    return Finish();
}
finally
{
    if (options.ContainsKey("--keep")) Console.WriteLine($"Kept {work}");
    else if (ownsWork) Clean();
}

int Finish()
{
    foreach (var failure in failures) Console.Error.WriteLine($"FAIL {failure}");
    Console.WriteLine(failures.Count == 0
        ? $"templates {version}: {(isAndroid ? "every Android head built" : "every app made, built and started")}"
        : $"templates {version}: {failures.Count} failed");
    return failures.Count == 0 ? 0 : 1;
}

void Make(App app)
{
    List<string> make = [app.Template, "--name", app.Name];
    // Only what isn't the default, so that the defaults are what's tested.
    if (!app.Roboto) make.AddRange(["--roboto", "false", "--android", "false"]);
    // avonic-page reads the project, which has to be restored: the template does that. The build does it for the others.
    if (app.Page is null) make.Add("--no-restore");
    if (app.AppIdOption is not null) make.AddRange(["--app-id", app.AppIdOption]);
    if (!New(work, make)) return;

    var folder = Folder(app);
    var expected = new[] { "", ".Desktop", ".Android" }.Where(h => h != ".Android" || app.HasAndroid)
        .Select(head => $"{app.Project}{head}/{app.Project}{head}.csproj").Order(StringComparer.Ordinal).ToList();
    var files = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/')).ToList();
    Check(app, "its projects", files.Where(f => f.EndsWith(".csproj", StringComparison.Ordinal)).Order(StringComparer.Ordinal), expected);
    Check(app, "its solution's projects", Regex.Matches(Read(app, $"{app.Project}.slnx"), "Path=\"([^\"]+)\"").Select(m => m.Groups[1].Value).Order(StringComparer.Ordinal), expected);

    foreach (var file in files)
    {
        var text = Read(app, file);
        // What the generator or the engine should have settled, and the sample's name.
        if (Regex.Match(file + "\n" + text, @"AVONIC_\w+|#(if|endif)\b|Avonic[. ]Starter|samples/", RegexOptions.IgnoreCase) is { Success: true } left)
            failures.Add($"{app.Name}: {file} has `{left.Value}`");
        // The app's own names: a C# file's namespace, and a view's class.
        if (Regex.Match(text, @"^namespace ([^;]+);|x:Class=""([^""]+)""", RegexOptions.Multiline) is { Success: true } space &&
            !(space.Groups[1].Value + space.Groups[2].Value + ".").StartsWith(app.Namespace + ".", StringComparison.Ordinal))
            failures.Add($"{app.Name}: {file} is in {space.Value}, not {app.Namespace}");
    }

    var mentionsRoboto = files.Where(f => Regex.IsMatch(Read(app, f), app.HasAndroid ? "WithRoboto|Fonts.Roboto" : "Roboto")).ToList();
    if (app.Roboto != (mentionsRoboto.Count > 0)) failures.Add($"{app.Name}: Roboto is in {(mentionsRoboto.Count > 0 ? string.Join(", ", mentionsRoboto) : "no file")}");
    if (!app.HasAndroid && files.Where(f => Regex.IsMatch(Read(app, f), @"net10\.0-android|\.Android\b")).ToList() is { Count: > 0 } android)
        failures.Add($"{app.Name}: made without the Android head, and {string.Join(", ", android)} names it");
    if (app.HasAndroid)
    {
        Check(app, "its ApplicationId", [Regex.Match(Read(app, $"{app.Project}.Android/{app.Project}.Android.csproj"), "<ApplicationId>(.*)</ApplicationId>").Groups[1].Value], [app.AppId!]);
        Check(app, "its Android label", [Regex.Match(Read(app, $"{app.Project}.Android/Properties/AndroidManifest.xml"), "android:label=\"(.*?)\"").Groups[1].Value], [app.Name]);
        // The activity's style, in each values folder: Android takes the one for its version, and one of another name would go unnoticed.
        foreach (var styles in files.Where(f => Regex.IsMatch(f, @"/Resources/values[^/]*/styles\.xml$")))
            Check(app, $"the style in {styles}", Regex.Matches(Read(app, styles), "<style name=\"([^\"]+)\"").Select(m => m.Groups[1].Value), [$"{app.Namespace}.Theme"]);
        Check(app, "its activity's style", [Regex.Match(Read(app, $"{app.Project}.Android/MainActivity.cs"), "Theme = \"@style/([^\"]+)\"").Groups[1].Value], [$"{app.Namespace}.Theme"]);
    }

    if (app.Page is not { } page) return;
    // Where a developer would be: in the project, whose root namespace the template reads.
    var project = Path.Combine(folder, app.Project);
    if (!New(project, ["avonic-page", "--name", page])) return;
    foreach (var (file, line) in new[]
    {
        ($"Views/{page}Page.axaml", $"x:Class=\"{app.Namespace}.Views.{page}Page\""), ($"Views/{page}Page.axaml", $"x:DataType=\"vm:{page}ViewModel\""),
        ($"Views/{page}Page.axaml.cs", $"namespace {app.Namespace}.Views;"), ($"ViewModels/{page}ViewModel.cs", $"namespace {app.Namespace}.ViewModels;"),
    })
    {
        var path = Path.Combine(project, file);
        if (!File.Exists(path) || !File.ReadAllText(path).Contains(line, StringComparison.Ordinal)) failures.Add($"{app.Name}: avonic-page's {file} isn't there with {line}");
    }
}

// Where there's no project, there's no namespace to take: it says so, and makes nothing.
void PageOutsideAProject()
{
    var folder = Directory.CreateDirectory(Path.Combine(work, "no project")).FullName;
    var (status, output) = Capture(folder, ["new", "avonic-page", "--name", "Profile", "--debug:custom-hive", hive]);
    if (status == 0 || Directory.EnumerateFileSystemEntries(folder).Any() || !output.Contains("project", StringComparison.OrdinalIgnoreCase))
        failures.Add($"avonic-page where there's no project should fail, saying a project is needed, and make nothing. It exited {status}: {output}");
}

bool BuildDesktop(App[] made)
{
    // One solution of the desktop heads and the host, so that the four build side by side.
    var host = Path.Combine(work, "host");
    Directory.CreateDirectory(host);
    foreach (var file in Directory.GetFiles(Path.Combine(repo, "tools", "templates", "host"))) File.Copy(file, Path.Combine(host, Path.GetFileName(file)), overwrite: true);
    var projects = made.Select(a => $"{a.Name}/{a.Project}.Desktop/{a.Project}.Desktop.csproj").Append("host/Host.csproj");
    var solution = Path.Combine(work, "smoke.slnx");
    File.WriteAllText(solution, $"<Solution>\n{string.Concat(projects.Select(p => $"  <Project Path=\"{SecurityElement.Escape(p)}\" />\n"))}</Solution>\n");
    if (Run(work, ["build", solution, .. Strict(), $"-p:AvonicVersion={version}", $"-p:AvaloniaVersion={avalonia}"]) == 0) return true;
    failures.Add("the desktop heads don't build");
    return false;
}

void Start(App app)
{
    var bin = Path.Combine("bin", "Debug", "net10.0");
    var head = Path.Combine(Folder(app), $"{app.Project}.Desktop", bin, $"{app.Project}.Desktop.dll");
    List<string> start = [Path.Combine(work, "host", bin, "Host.dll"), head, app.Namespace, app.Name, app.Project,
        app.Template == "avonic-blank" ? "blank" : "app", app.Roboto ? "roboto" : "system", app.Page ?? "-"];
    if (options.TryGetValue("--frames", out var frames)) { Directory.CreateDirectory(frames); start.Add(frames); }
    var (status, output) = Capture(work, start);
    // Side by side, as each mostly waits for its pages' transitions: an app's lines are printed together, once it's done.
    lock (failures)
    {
        Console.WriteLine($"{app.Template} {app.Name}\n{output}");
        if (status != 0) failures.Add($"{app.Name} ({app.Template}) doesn't start as it should");
    }
}

void BuildAndroid(App app)
{
    var project = Path.Combine(Folder(app), $"{app.Project}.Android");
    List<string> build = ["build", Path.Combine(project, $"{app.Project}.Android.csproj"), .. Strict()];
    if (Environment.GetEnvironmentVariable("ANDROID_HOME") is { Length: > 0 } sdk) build.Add($"-p:AndroidSdkDirectory={sdk}");
    if (Run(work, build) != 0) failures.Add($"{app.Name} ({app.Template}): its Android head doesn't build");
    // The build names the APK after the id in the manifest it merged.
    else if (!File.Exists(Path.Combine(project, "bin", "Debug", "net10.0-android", $"{app.AppId}-Signed.apk"))) failures.Add($"{app.Name} ({app.Template}): there's no {app.AppId}-Signed.apk");
}

string[] Strict() => ["--configuration", "Debug", "-warnaserror", "-p:TreatWarningsAsErrors=true", "-m:4", "-nodeReuse:false", "--nologo", "-v:minimal"];

string Folder(App app) => Path.Combine(work, app.Name);

string Read(App app, string file) => File.ReadAllText(Path.Combine(Folder(app), file));

void Check(App app, string what, IEnumerable<string> actual, IEnumerable<string> expected)
{
    var (a, e) = (string.Join(", ", actual), string.Join(", ", expected));
    if (a != e) failures.Add($"{app.Name}: {what}: {a}; expected {e}");
}

// `dotnet new`, in the hive of this run: never the user's own templates.
bool New(string folder, IEnumerable<string> newArgs)
{
    var (status, output) = Capture(folder, ["new", .. newArgs, "--debug:custom-hive", hive]);
    Console.WriteLine($"> dotnet new {string.Join(' ', newArgs)}");
    if (status == 0) return true;
    failures.Add($"dotnet new {string.Join(' ', newArgs)} exited with {status}: {output}");
    return false;
}

bool Timed(string what, Func<bool> step)
{
    var clock = Stopwatch.StartNew();
    var ok = step();
    Console.WriteLine($"[{clock.Elapsed.TotalSeconds:0.0} s to {what}]");
    return ok;
}

ProcessStartInfo Dotnet(string folder, IEnumerable<string> dotnetArgs)
{
    var start = new ProcessStartInfo("dotnet") { WorkingDirectory = folder, UseShellExecute = false };
    foreach (var arg in dotnetArgs) start.ArgumentList.Add(arg);
    start.Environment["NUGET_PACKAGES"] = cache;
    // What the apps save goes in this run's folder (on Windows, which has no such variable, in the user's, under the smoke's names).
    start.Environment["XDG_DATA_HOME"] = Path.Combine(work, "data");
    // `dotnet run` passes its own project's settings on to what this starts.
    start.Environment.Remove("MSBuildSDKsPath");
    return start;
}

int Run(string folder, IEnumerable<string> dotnetArgs)
{
    using var process = Process.Start(Dotnet(folder, dotnetArgs))!;
    process.WaitForExit();
    return process.ExitCode;
}

(int Status, string Output) Capture(string folder, IEnumerable<string> dotnetArgs)
{
    var start = Dotnet(folder, dotnetArgs);
    start.RedirectStandardOutput = start.RedirectStandardError = true;
    using var process = Process.Start(start)!;
    var errors = process.StandardError.ReadToEndAsync();
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    return (process.ExitCode, (output + errors.Result).TrimEnd());
}

void Clean()
{
    try { if (ownsWork && Directory.Exists(work)) Directory.Delete(work, recursive: true); }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.Error.WriteLine($"Warning: couldn't delete {work} ({e.Message}); delete it by hand."); }
}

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

/// <summary>
/// An app to make: the name given, and what the template should make of it. Without Roboto it's without the Android head too, so that
/// each option is tried at both its values in two apps.
/// </summary>
internal sealed record App(string Template, string Name, string Project, string Namespace, string? AppId, bool Roboto = true, string? AppIdOption = null, string? Page = null)
{
    public bool HasAndroid => Roboto;
}
