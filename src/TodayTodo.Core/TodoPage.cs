namespace TodayTodo.Core;

public sealed record TodoPage(IReadOnlyList<TodoTask> Tasks, int PageIndex, int TotalPages)
{
    public bool HasPrevious => PageIndex > 0;
    public bool HasNext => PageIndex < TotalPages - 1;
}
