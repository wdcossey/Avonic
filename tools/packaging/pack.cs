#!/usr/bin/env dotnet
#:property ManagePackageVersionsCentrally=false
#:property TargetFramework=net10.0
#:property TreatWarningsAsErrors=false
// A file-based app is set up for native AOT by default, which brings the ILCompiler package in: this one runs with dotnet run only.
#:property PublishAot=false

// Packs Avonic, Avonic.Components, Avonic.Themes and Avonic.Fonts.Roboto into artifacts/packages, and Avonic.Templates, which
// tools/templates/generate.cs writes first. Then installs the four into a fresh app outside the repository and runs it
// (tools/packaging/smoke), once for each framework the packages target, and makes, builds and starts an app from each template
// (tools/templates/smoke.cs), so that what goes to nuget.org is what was checked. A C# file-based app, so that it needs only the .NET
// SDK the packing needs anyway. See docs/infra/packaging/README.md.
//
//   dotnet run tools/packaging/pack.cs                            pack the version Directory.Build.props sets, then the smoke run
//   dotnet run tools/packaging/pack.cs -- --suffix alpha.2        another prerelease suffix
//   dotnet run tools/packaging/pack.cs -- --stable                no suffix: a stable version
//   dotnet run tools/packaging/pack.cs -- --no-smoke              pack only
//   dotnet run tools/packaging/pack.cs -- --keep                  keep the smoke run's temporary folder, and say where it is
//   dotnet run tools/packaging/pack.cs -- --allow-dirty           pack a working tree with changes (never for a push: see below)
//   dotnet run tools/packaging/pack.cs -- --release               a commit not known to be on origin is an error, not a warning
//
// The smoke run's package cache is about 1.5 GB in the temporary folder; TMPDIR moves it.

using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security;
using System.Text.RegularExpressions;

Process? running = null;
var repo = FindRoot();
// TMPDIR pointed at a folder that isn't there yet (docs/infra/packaging/README.md): dotnet pack needs it, and so does the smoke run.
Directory.CreateDirectory(Path.GetTempPath());
var output = Path.Combine(repo, "artifacts", "packages");
string[] ids = ["Avonic", "Avonic.Components", "Avonic.Themes", "Avonic.Fonts.Roboto"];
// The `dotnet new` templates (tools/templates/README.md): no assembly, so no lib folder and no symbols.
const string Templates = "Avonic.Templates";

bool Flag(string name) => args.Contains(name);
string? suffix = null;
var suffixAt = Array.IndexOf(args, "--suffix");
if (suffixAt >= 0)
{
    suffix = suffixAt + 1 < args.Length ? args[suffixAt + 1] : null;
    if (string.IsNullOrEmpty(suffix) || suffix.StartsWith("--", StringComparison.Ordinal))
    {
        Console.Error.WriteLine("--suffix needs a value, such as alpha.2; --stable packs a version with none.");
        return 2;
    }
}
if (Flag("--stable"))
{
    if (suffix is not null)
    {
        Console.Error.WriteLine("--suffix and --stable together: which one?");
        return 2;
    }
    suffix = "";
}

// As NuGet writes it in a file name: three parts at least (0.1 is 0.1.0), no leading zeros, and a fourth only if it isn't 0.
var prefixText = PropsValue("Directory.Build.props", "VersionPrefix");
var prefixParts = new List<int>();
foreach (var part in prefixText.Split('.'))
{
    if (!int.TryParse(part, out var number) || number < 0)
    {
        Console.Error.WriteLine($"VersionPrefix in Directory.Build.props is {prefixText}, which isn't a version such as 0.0.1.");
        return 2;
    }
    prefixParts.Add(number);
}
while (prefixParts.Count < 3) prefixParts.Add(0);
if (prefixParts.Count == 4 && prefixParts[3] == 0) prefixParts.RemoveAt(3);
var prefix = string.Join('.', prefixParts);
var finalSuffix = suffix ?? PropsValue("Directory.Build.props", "VersionSuffix");
var version = finalSuffix == "" ? prefix : $"{prefix}-{finalSuffix}";

// The packages name the commit (the nuspec's repository element) and Source Link sends a debugger to it on GitHub, so what's
// packed has to be that commit, as it is there: no changes in the working tree, and the commit pushed. A nuget.org version
// can't be replaced, so a mismatch would stay.
// Untracked files too: a new .cs or .axaml under src/ is compiled in, whether git knows it or not.
var dirty = Git(["status", "--porcelain"]).Output.Trim();
if (dirty != "" && !Flag("--allow-dirty"))
{
    Console.Error.WriteLine($"The working tree has changes, so the packages wouldn't match the commit they name:\n{dirty}\n" +
        "Commit them, or --allow-dirty for packages that will not be pushed.");
    return 1;
}
// Asked of GitHub, not of the local remote-tracking refs, which can still hold a branch deleted or force-pushed there.
var head = Git(["rev-parse", "HEAD"]).Output.Trim();
var remote = Git(["ls-remote", "--heads", "origin"], allowFailure: true);
// --release (the release workflow) makes either a failure: those packages go to nuget.org.
var unpushed = Flag("--release") ? "Error" : "Warning";
if (remote.Status != 0)
{
    if (Flag("--release"))
    {
        Console.Error.WriteLine($"Error: couldn't ask origin whether HEAD is pushed (git ls-remote exited {remote.Status}), so nothing is packed.");
        return 1;
    }
    Console.Error.WriteLine("Warning: couldn't ask origin whether HEAD is pushed. Check it is before pushing these packages.");
}
else
{
    var tips = remote.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Split('\t')[0]);
    var pushed = tips.Any(tip => tip == head || Git(["merge-base", "--is-ancestor", head, tip], allowFailure: true).Status == 0);
    if (!pushed)
    {
        Console.Error.WriteLine($"{unpushed}: HEAD isn't on any branch on origin. Push it before pushing these packages, or their source links won't resolve.");
        if (Flag("--release")) return 1;
    }
}
var avalonia = PropsValue("Directory.Packages.props", "AvaloniaVersion");
// The frameworks every package targets, as the libraries do (AvonicLibraryTargetFrameworks): a lib folder each, and a smoke run each.
var frameworks = PropsValue("Directory.Build.props", "AvonicLibraryTargetFrameworks")
    .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

// A clean folder, so that nothing from an earlier version can be pushed by mistake.
if (Directory.Exists(output)) Directory.Delete(output, recursive: true);
Directory.CreateDirectory(output);

// The templates' content, from the starter as it is in this commit, for this version of the packages.
var generated = Run("dotnet", ["run", Path.Combine(repo, "tools", "templates", "generate.cs"), "--", "--version", version], repo);
if (generated != 0)
{
    Console.Error.WriteLine($"The templates couldn't be generated: generate.cs exited with {generated}.");
    return generated;
}

// Each library on its own, so that the tests and the sample, which the solution would build too, aren't.
foreach (var id in ids.Append(Templates))
{
    // ContinuousIntegrationBuild: deterministic, with the paths in the symbols relative to the repository, here as on CI.
    List<string> packArgs = ["pack", Path.Combine(repo, "src", id, $"{id}.csproj"), "--configuration", "Release",
        "--output", output, "-p:ContinuousIntegrationBuild=true"];
    if (suffix is not null) packArgs.Add($"-p:VersionSuffix={suffix}");
    var status = Run("dotnet", packArgs, repo);
    if (status != 0)
    {
        Console.Error.WriteLine($"dotnet exited with {status}");
        return status;
    }
}

var expected = ids.SelectMany(id => new[] { $"{id}.{version}.nupkg", $"{id}.{version}.snupkg" }).Append($"{Templates}.{version}.nupkg").ToList();
var found = Directory.GetFileSystemEntries(output).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal).ToList();
var missing = expected.Except(found).ToList();
var extra = found.Except(expected).ToList();
if (missing.Count > 0 || extra.Count > 0)
{
    Console.Error.WriteLine($"Expected {string.Join(", ", expected)}.\n" +
        $"Missing: {(missing.Count > 0 ? string.Join(", ", missing) : "none")}. " +
        $"Unexpected: {(extra.Count > 0 ? string.Join(", ", extra) : "none")}.");
    return 1;
}
Console.WriteLine($"\nPacked {version}:\n{string.Join('\n', found.Select(f => $"  {Path.Combine(output, f)}"))}");

// What each package must hold: for each framework, its assembly and, for an app's IntelliSense, its XML doc file (the umbrella
// Avonic's assembly is empty, with no docs); the licences of what it carries from Ionic Framework and ionicons, which their MIT
// licences ask to go with it, and Roboto's, which the OFL asks to go with the fonts (embedded in the DLL, so not listed), and the
// icon, which its nuspec names. The templates' package holds every file generate.cs wrote, .template.config included.
var templateFiles = Path.Combine(repo, "artifacts", "templates");
string[] Lib(string id, bool docs) =>
    frameworks.SelectMany(f => docs ? new[] { $"lib/{f}/{id}.dll", $"lib/{f}/{id}.xml" } : [$"lib/{f}/{id}.dll"]).ToArray();
var required = new Dictionary<string, string[]>
{
    ["Avonic.Components"] = [.. Lib("Avonic.Components", docs: true), "licenses/ionic-framework/LICENSE", "licenses/ionicons/LICENSE", "avonic.png"],
    ["Avonic.Themes"] = [.. Lib("Avonic.Themes", docs: true), "licenses/ionic-framework/LICENSE", "avonic.png"],
    ["Avonic"] = [.. Lib("Avonic", docs: false), "avonic.png"],
    ["Avonic.Fonts.Roboto"] = [.. Lib("Avonic.Fonts.Roboto", docs: true), "licenses/roboto/OFL.txt", "avonic.png"],
    [Templates] = [.. Directory.EnumerateFiles(templateFiles, "*", SearchOption.AllDirectories)
        .Select(f => "content/" + Path.GetRelativePath(templateFiles, f).Replace('\\', '/')), "avonic.png"],
};
var isShort = false;
foreach (var (id, entries) in required)
{
    using var zip = ZipFile.OpenRead(Path.Combine(output, $"{id}.{version}.nupkg"));
    var names = zip.Entries.Select(e => e.FullName).ToHashSet(StringComparer.Ordinal);
    foreach (var entry in entries.Where(e => !names.Contains(e)))
    {
        Console.Error.WriteLine($"{id}.{version}.nupkg has no {entry}.");
        isShort = true;
    }
    // Exactly the frameworks the libraries target: a lib folder left over or missing would install another build, or none.
    var libFolders = names.Where(n => n.StartsWith("lib/", StringComparison.Ordinal) && n.Count(c => c == '/') >= 2)
        .Select(n => n.Split('/')[1]).ToHashSet(StringComparer.Ordinal);
    if (!libFolders.SetEquals(id == Templates ? [] : frameworks))
    {
        Console.Error.WriteLine($"{id}.{version}.nupkg has the lib folders {string.Join(", ", libFolders.Order(StringComparer.Ordinal))}, " +
            $"not {(id == Templates ? "none" : string.Join(", ", frameworks))}.");
        isShort = true;
    }
    var nuspec = zip.GetEntry($"{id}.nuspec");
    var nuspecText = "";
    if (nuspec is not null)
    {
        using var reader = new StreamReader(nuspec.Open());
        nuspecText = reader.ReadToEnd();
    }
    if (id == Templates && !nuspecText.Contains("<packageType name=\"Template\" />", StringComparison.Ordinal))
    {
        Console.Error.WriteLine($"{id}.{version}.nupkg's nuspec doesn't say it's a Template package, so dotnet new search wouldn't find it.");
        isShort = true;
    }
    if (!nuspecText.Contains("<icon>avonic.png</icon>", StringComparison.Ordinal))
    {
        Console.Error.WriteLine($"{id}.{version}.nupkg's nuspec doesn't name avonic.png as its icon.");
        isShort = true;
    }
}
if (isShort) return 1;
Console.WriteLine($"Each library's package holds a lib folder for each of {string.Join(", ", frameworks)}, with its XML docs, and its licences and its icon; {Templates} holds its {required[Templates].Length - 1} files.");

if (Flag("--no-smoke"))
{
    WriteVersionOutput();
    return 0;
}

// The smoke app, outside the repository, so that none of its Directory.Build.props, Directory.Packages.props or project
// references reach it: only the packages, from the folder above and nuget.org, through a package cache of its own, so that a
// package of the same version from an earlier run isn't used instead. global.json comes along, for the same SDK.
// An earlier run that was killed before it could delete its folder (about 1.5 GB) is deleted now, if it's over a day old, so
// that a run going on beside this one keeps its own.
var tempRoot = Path.GetTempPath();
foreach (var old in Directory.GetDirectories(tempRoot, "avonic-smoke-*"))
{
    try
    {
        if (DateTime.UtcNow - Directory.GetLastWriteTimeUtc(old) > TimeSpan.FromDays(1)) Directory.Delete(old, recursive: true);
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
    {
    }
}

// A Ctrl-C or a CI cancel signals the whole process group: dotnet stops, and with these handlers this app outlives it to
// delete the folder below. A signal to this app alone (a kill of the `dotnet run` around it, which passes it on to this app
// only) stops the smoke run too. The handlers go before the folder is deleted, so a Ctrl-C then is an ordinary one, and a run
// that passed isn't reported as interrupted.
var interrupted = false;
void OnSignal(PosixSignalContext context)
{
    context.Cancel = true;
    interrupted = true;
    try { running?.Kill(entireProcessTree: true); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
}
var temp = Directory.CreateTempSubdirectory("avonic-smoke-").FullName;
var signals = new List<PosixSignalRegistration>();
var deleted = false;
// The framework of each smoke run that failed, or couldn't start.
var smokeFailed = new List<string>();
// The framework the trimmed smoke run publishes for: the latest LTS one the packages target.
const string TrimmedFramework = "net10.0";
var trimmedRan = false;
try
{
    var app = Path.Combine(temp, "app");
    CopyTree(Path.Combine(repo, "tools", "packaging", "smoke"), app);
    File.Copy(Path.Combine(repo, "global.json"), Path.Combine(app, "global.json"));
    File.WriteAllText(Path.Combine(app, "nuget.config"), $"""
        <?xml version="1.0" encoding="utf-8"?>
        <configuration>
          <packageSources>
            <clear />
            <add key="local" value="{SecurityElement.Escape(output)}" />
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

    signals.Add(PosixSignalRegistration.Create(PosixSignal.SIGINT, OnSignal));
    signals.Add(PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnSignal));
    // Once per framework, so that each lib folder is installed in an app of that framework and checked. The same folder and
    // package cache for each: a run restores the app again for its framework.
    foreach (var framework in frameworks)
    {
        if (interrupted) break;
        Console.WriteLine($"\n=== Smoke run on {framework} ===");
        var status = Run("dotnet", ["run", "--project", app, "--configuration", "Release",
            $"-p:AvonicVersion={version}", $"-p:AvaloniaVersion={avalonia}", $"-p:SmokeFramework={framework}"],
            app, new Dictionary<string, string> { ["NUGET_PACKAGES"] = Path.Combine(temp, "packages") });
        Console.WriteLine($"=== {framework}: {(status == 0 ? "passed" : $"failed (exit {status})")} ===");
        if (status != 0) smokeFailed.Add(framework);
    }

    // The same app published trimmed, with TrimMode=full: every assembly is trimmed, the app's and Avonic's, so the theme's
    // files loaded by URI and the reflection the app's types go through (ReflectionChecks.cs) have to survive the trimmer
    // (docs/infra/packaging/README.md, "Trimming and AOT"). Self-contained for this machine, on one framework, the latest LTS one;
    // the app's warnings are errors, so a trim warning from the packages fails it too. NativeAOT isn't run (the same page says why).
    if (!interrupted)
    {
        var label = $"{TrimmedFramework}, trimmed";
        Console.WriteLine($"\n=== Smoke run on {label} ===");
        var published = Path.Combine(temp, "trimmed");
        int status;
        if (PortableRid() is not { } rid)
        {
            // Not a failure of the packages: there's no runtime pack to publish with here.
            Console.WriteLine($"No runtime pack for {RuntimeInformation.OSArchitecture} on this machine: the trimmed run is skipped.");
            status = 0;
            label += ": skipped";
        }
        else if (!frameworks.Contains(TrimmedFramework))
        {
            Console.Error.WriteLine($"{TrimmedFramework} isn't one of the frameworks the packages target ({string.Join(", ", frameworks)}): change TrimmedFramework in pack.cs.");
            status = 1;
        }
        else
        {
            status = Run("dotnet", ["publish", app, "--configuration", "Release", "--runtime", rid, "--self-contained",
                "-p:PublishTrimmed=true", "-p:TrimMode=full", "--output", published,
                $"-p:AvonicVersion={version}", $"-p:AvaloniaVersion={avalonia}", $"-p:SmokeFramework={TrimmedFramework}"],
                app, new Dictionary<string, string> { ["NUGET_PACKAGES"] = Path.Combine(temp, "packages") });
            if (status == 0 && !interrupted)
            {
                status = Run(Path.Combine(published, OperatingSystem.IsWindows() ? "Smoke.exe" : "Smoke"), [], published);
                trimmedRan = status == 0;
            }
        }
        Console.WriteLine($"=== {label}: {(status == 0 ? "passed" : $"failed (exit {status})")} ===");
        if (status != 0) smokeFailed.Add(label);
    }

    // An app from each template, made, built against the packages above and started. In this run's folder, which is deleted with it,
    // and with its package cache, which has Avalonia already.
    if (!interrupted)
    {
        Console.WriteLine("\n=== Smoke run of the templates ===");
        var clock = Stopwatch.StartNew();
        var status = Run("dotnet", ["run", Path.Combine(repo, "tools", "templates", "smoke.cs"), "--",
            "--packages", output, "--work", Path.Combine(temp, "templates"), "--cache", Path.Combine(temp, "packages")], repo);
        Console.WriteLine($"=== the templates: {(status == 0 ? "passed" : $"failed (exit {status})")}, in {clock.Elapsed.TotalSeconds:0} s ===");
        if (status != 0) smokeFailed.Add("the templates");
    }
}
finally
{
    foreach (var signal in signals) signal.Dispose();
    // Whatever happened, even a smoke run that couldn't start. A file a build server or a scanner still holds (Windows) keeps
    // the folder: say so, and still give the smoke run's result.
    if (Flag("--keep")) Console.WriteLine($"Kept {temp}");
    else
    {
        try { Directory.Delete(temp, recursive: true); deleted = true; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Warning: couldn't delete {temp} ({e.Message}); delete it by hand, or the next run will once it's a day old.");
        }
    }
}
if (interrupted)
{
    Console.Error.WriteLine(deleted ? "Interrupted; the smoke folder is deleted." : "Interrupted.");
    return 130;
}
if (smokeFailed.Count > 0)
{
    Console.Error.WriteLine($"The smoke run failed on {string.Join(", ", smokeFailed)}: don't push these packages.");
    return 1;
}
Console.WriteLine($"\nThe smoke run passed on {string.Join(", ", frameworks)}{(trimmedRan ? $", and on {TrimmedFramework} trimmed" : ", the trimmed run skipped")}, and of the templates.");
WriteVersionOutput();
return 0;

// On GitHub Actions, the version as the step's output, once every check has passed, for the release workflow
// (.github/workflows/release.yml). CI's packages job writes it too, and doesn't read it.
void WriteVersionOutput()
{
    if (Environment.GetEnvironmentVariable("GITHUB_OUTPUT") is { Length: > 0 } githubOutput)
        File.AppendAllText(githubOutput, $"version={version}\n");
}

// This machine's runtime identifier in its portable form (linux-x64, win-arm64, osx-arm64), for which the runtime packs exist;
// null for an architecture that has none.
static string? PortableRid() =>
    RuntimeInformation.OSArchitecture switch
    {
        Architecture.X64 => "x64",
        Architecture.Arm64 => "arm64",
        Architecture.X86 => "x86",
        Architecture.Arm => "arm",
        _ => null,
    } is { } arch
        ? $"{(OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux")}-{arch}"
        : null;

// The repository's root: this file's folder two up, as `dotnet run` gives it, or the first folder up from here with Avonic.slnx.
string FindRoot()
{
    if (AppContext.GetData("EntryPointFileDirectoryPath") is string scriptDir)
        return Path.GetFullPath(Path.Combine(scriptDir, "..", ".."));
    for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
    {
        if (File.Exists(Path.Combine(dir.FullName, "Avonic.slnx"))) return dir.FullName;
    }
    throw new InvalidOperationException("Run it inside the Avonic repository.");
}

string PropsValue(string file, string name)
{
    var match = Regex.Match(File.ReadAllText(Path.Combine(repo, file)), $"<{name}>([^<]*)</{name}>");
    if (!match.Success) throw new InvalidOperationException($"{name} isn't in {file}");
    return match.Groups[1].Value.Trim();
}

// A command with this app's console, its exit code returned; `running` while it runs, for a signal to stop it.
int Run(string command, IEnumerable<string> commandArgs, string cwd, IDictionary<string, string>? env = null)
{
    var start = new ProcessStartInfo(command) { WorkingDirectory = cwd, UseShellExecute = false };
    foreach (var arg in commandArgs) start.ArgumentList.Add(arg);
    foreach (var (key, value) in env ?? new Dictionary<string, string>()) start.Environment[key] = value;
    Console.WriteLine($"> {command} {string.Join(' ', start.ArgumentList)}");
    using var process = Process.Start(start) ?? throw new InvalidOperationException($"{command} didn't start");
    running = process;
    process.WaitForExit();
    running = null;
    return process.ExitCode;
}

(int Status, string Output) Git(string[] gitArgs, bool allowFailure = false)
{
    var start = new ProcessStartInfo("git") { WorkingDirectory = repo, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var arg in gitArgs) start.ArgumentList.Add(arg);
    try
    {
        using var process = Process.Start(start) ?? throw new InvalidOperationException("git didn't start");
        var stderr = process.StandardError.ReadToEndAsync();
        var stdout = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0 && !allowFailure)
            Fail($"git {string.Join(' ', gitArgs)} failed: {stderr.Result.Trim()}");
        return (process.ExitCode, stdout);
    }
    catch (System.ComponentModel.Win32Exception e)
    {
        Fail($"git {string.Join(' ', gitArgs)} failed: {e.Message}");
        throw;
    }
}

static void Fail(string message)
{
    Console.Error.WriteLine($"{message}\npack.cs needs git and a clone of the repository, as the packages name its commit.");
    Environment.Exit(1);
}

// The smoke app's files, without a bin or obj an earlier build here left.
static void CopyTree(string from, string to)
{
    Directory.CreateDirectory(to);
    foreach (var file in Directory.GetFiles(from)) File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
    foreach (var dir in Directory.GetDirectories(from).Where(d => Path.GetFileName(d) is not ("bin" or "obj")))
        CopyTree(dir, Path.Combine(to, Path.GetFileName(dir)));
}
