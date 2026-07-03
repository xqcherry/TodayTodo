namespace TodayTodo.Core;

public static class MockTodoData
{
    public static TodoBook Create(DateOnly today)
    {
        var book = new TodoBook();
        var yesterday = today.AddDays(-1);

        var completed = book.AddTask(yesterday, "回复邮件");
        book.SetCompleted(yesterday, completed.Id, true);
        book.AddTask(yesterday, "修登录 Bug");
        book.AddTask(yesterday, "写日报");
        book.AddTask(today, "整理今日计划");

        return book;
    }
}
