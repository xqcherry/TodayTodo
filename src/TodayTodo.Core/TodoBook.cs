namespace TodayTodo.Core;

public sealed class TodoBook
{
    public Dictionary<string, List<TodoTask>> Days { get; set; } = [];

    public int DayCount => Days.Count;

    public List<TodoTask> TasksFor(DateOnly day)
    {
        var key = day.ToString("yyyy-MM-dd");
        if (!Days.TryGetValue(key, out var tasks))
        {
            tasks = [];
            Days[key] = tasks;
        }

        return tasks;
    }

    public TodoTask AddTask(DateOnly day, string text)
    {
        var task = TodoTask.Create(text);
        TasksFor(day).Add(task);
        return task;
    }

    public void SetCompleted(DateOnly day, string taskId, bool completed)
    {
        var task = TasksFor(day).FirstOrDefault(item => item.Id == taskId);
        if (task is not null)
        {
            task.Completed = completed;
        }
    }

    public void DeleteTask(DateOnly day, string taskId)
    {
        TasksFor(day).RemoveAll(item => item.Id == taskId);
    }

    public IReadOnlyList<TodoTask> UnfinishedFor(DateOnly day)
    {
        return TasksFor(day).Where(task => !task.Completed).ToList();
    }

    public IReadOnlyList<DateOnly> HistoryDaysBefore(DateOnly day)
    {
        return Days
            .Where(entry => entry.Value.Count > 0 && DateOnly.TryParse(entry.Key, out var parsedDay) && parsedDay < day)
            .Select(entry => DateOnly.Parse(entry.Key))
            .OrderDescending()
            .ToList();
    }

    public void MoveUnfinished(DateOnly sourceDay, DateOnly targetDay)
    {
        foreach (var task in UnfinishedFor(sourceDay))
        {
            AddTask(targetDay, task.Text);
        }

        DeleteUnfinished(sourceDay);
    }

    public void DeleteUnfinished(DateOnly day)
    {
        TasksFor(day).RemoveAll(task => !task.Completed);
    }

    public (int Completed, int Total, int Percent) Completion(DateOnly day)
    {
        var tasks = TasksFor(day);
        var total = tasks.Count;
        var completed = tasks.Count(task => task.Completed);
        var percent = total == 0 ? 0 : (int)Math.Round(completed * 100.0 / total);
        return (completed, total, percent);
    }
}
