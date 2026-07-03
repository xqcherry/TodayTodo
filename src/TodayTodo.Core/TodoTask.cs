namespace TodayTodo.Core;

public sealed class TodoTask
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Text { get; set; } = "";
    public bool Completed { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;

    public static TodoTask Create(string text)
    {
        var cleanText = text.Trim();
        if (cleanText.Length == 0)
        {
            throw new ArgumentException("Task text cannot be empty.", nameof(text));
        }

        return new TodoTask { Text = cleanText };
    }
}
