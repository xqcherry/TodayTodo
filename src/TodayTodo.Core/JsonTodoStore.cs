using System.Text.Json;

namespace TodayTodo.Core;

public sealed record WindowState(double Left, double Top, double Width, double Height);

public sealed class StoredTodoData
{
    public Dictionary<string, List<TodoTask>> Days { get; set; } = [];
    public WindowState? Window { get; set; }
}

public sealed class JsonTodoStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public JsonTodoStore(string? path = null)
    {
        Path = path ?? DefaultPath();
    }

    public string Path { get; }

    public TodoBook Load()
    {
        try
        {
            var json = File.ReadAllText(Path);
            var data = JsonSerializer.Deserialize<StoredTodoData>(json, Options);
            return new TodoBook { Days = data?.Days ?? [] };
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return new TodoBook();
        }
    }

    public WindowState? LoadWindow()
    {
        try
        {
            var json = File.ReadAllText(Path);
            return JsonSerializer.Deserialize<StoredTodoData>(json, Options)?.Window;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public void Save(TodoBook book, WindowState? window = null)
    {
        var directory = System.IO.Path.GetDirectoryName(Path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var data = new StoredTodoData { Days = book.Days, Window = window };
        File.WriteAllText(Path, JsonSerializer.Serialize(data, Options));
    }

    private static string DefaultPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return System.IO.Path.Combine(appData, "TodayTodo", "data.json");
    }
}
