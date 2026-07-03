namespace TodayTodo.Core;

public static class TodoPager
{
    public static TodoPage Page(IReadOnlyList<TodoTask> tasks, int pageIndex, int pageSize)
    {
        if (pageSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be positive.");
        }

        var totalPages = Math.Max(1, (int)Math.Ceiling(tasks.Count / (double)pageSize));
        var clampedPage = Math.Clamp(pageIndex, 0, totalPages - 1);
        var pageTasks = tasks.Skip(clampedPage * pageSize).Take(pageSize).ToList();
        return new TodoPage(pageTasks, clampedPage, totalPages);
    }
}
