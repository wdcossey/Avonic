namespace Avonic.Components.Tests;

/// <summary>
/// The repository's root, for the tests that read files from it (the tokens, Roboto, the ionicons artwork) or write to it
/// (the preview frames): the first folder above the test's output that holds <c>Avonic.slnx</c>.
/// </summary>
internal static class RepoRoot
{
    public const string SolutionFile = "Avonic.slnx";

    private static readonly Lazy<string> Root = new(Find);

    public static string Path => Root.Value;

    public static string File(params string[] parts) => System.IO.Path.Combine([Path, .. parts]);

    private static string Find()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, SolutionFile)))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException(SolutionFile + " not found above " + AppContext.BaseDirectory);
    }
}
