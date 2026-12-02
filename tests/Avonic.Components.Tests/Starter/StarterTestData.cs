using Avonic.Starter.Services;

namespace Avonic.Components.Tests.Starter;

/// <summary>A folder of its own for a test's settings and tasks, deleted when it's done.</summary>
internal sealed class StarterTestData : IDisposable
{
    public StarterTestData() => Directory.CreateDirectory(Folder);

    public string Folder { get; } = Path.Combine(Path.GetTempPath(), "avonic-starter-tests", Guid.NewGuid().ToString("N"));

    public JsonStore Store => new(Folder);

    public void Dispose()
    {
        try
        {
            Directory.Delete(Folder, recursive: true);
        }
        catch (IOException)
        {
            // Left for the system's temp cleaning.
        }
    }
}
