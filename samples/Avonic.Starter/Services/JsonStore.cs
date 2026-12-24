using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Avonic.Starter.Models;

namespace Avonic.Starter.Services;

/// <summary>
/// Saves what the app keeps, as JSON files in a folder of its own: on a desktop under the user's local application
/// data, on Android in the app's private files. The serialiser is generated at build (<see cref="AppJsonContext"/>), so trimming
/// on Android keeps what it needs.
/// </summary>
public sealed class JsonStore(string folder)
{
    /// <summary>The name of the app's folder: rename it with the app, or every copy shares one.</summary>
    public const string AppFolderName = "Avonic.Starter";

    /// <summary>The app's folder, <see cref="AppFolderName"/> under <see cref="Environment.SpecialFolder.LocalApplicationData"/>.</summary>
    public static string DefaultFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppFolderName);

    public string Folder { get; } = folder;

    public AppSettings LoadSettings() => Load("settings.json", AppJsonContext.Default.AppSettings) ?? new AppSettings();

    public void SaveSettings(AppSettings settings) => Save("settings.json", settings, AppJsonContext.Default.AppSettings);
    //#if (app)

    /// <summary>The saved tasks, or null when none were ever saved (or the file can't be read), for the app's first tasks.</summary>
    public List<TodoItem>? LoadTasks() => Load("tasks.json", AppJsonContext.Default.ListTodoItem);

    public void SaveTasks(IEnumerable<TodoItem> tasks) => Save("tasks.json", tasks.ToList(), AppJsonContext.Default.ListTodoItem);
    //#endif

    private T? Load<T>(string name, JsonTypeInfo<T> type)
        where T : class
    {
        var path = Path.Combine(Folder, name);
        try
        {
            if (!File.Exists(path))
            {
                return null;
            }

            using var stream = File.OpenRead(path);
            return JsonSerializer.Deserialize(stream, type);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            // A file that can't be read is as good as none: the app starts from its defaults, and saves over it.
            Trace.TraceWarning($"{AppFolderName}: {path} not read: {e.Message}");
            return null;
        }
    }

    private void Save<T>(string name, T value, JsonTypeInfo<T> type)
    {
        var path = Path.Combine(Folder, name);
        try
        {
            Directory.CreateDirectory(Folder);
            // Written beside it, then moved over it, so a crash mid-write leaves the old file whole.
            var temporary = path + ".tmp";
            using (var stream = File.Create(temporary))
            {
                JsonSerializer.Serialize(stream, value, type);
            }

            File.Move(temporary, path, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning($"{AppFolderName}: {path} not saved: {e.Message}");
        }
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(AppSettings))]
//#if (app)
[JsonSerializable(typeof(List<TodoItem>))]
//#endif
internal sealed partial class AppJsonContext : JsonSerializerContext;
