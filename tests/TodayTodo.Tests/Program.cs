using TodayTodo.Core;

var tests = new List<(string Name, Action Body)>
{
    ("completion tracks today's tasks", CompletionTracksTodayTasks),
    ("yesterday unfinished moves as a batch", YesterdayUnfinishedMovesAsBatch),
    ("yesterday unfinished deletes as a batch", YesterdayUnfinishedDeletesAsBatch),
    ("json store saves and loads date-grouped data", JsonStoreSavesAndLoadsDateGroupedData),
    ("json store loads empty book when file is corrupt", JsonStoreLoadsEmptyBookWhenFileIsCorrupt),
    ("retro console theme uses black and green palette", RetroConsoleThemeUsesBlackAndGreenPalette),
    ("retro console title is plain text without slashes", RetroConsoleTitleIsPlainTextWithoutSlashes),
    ("retro console layout reserves five visible todo rows", RetroConsoleLayoutReservesFiveVisibleTodoRows),
    ("history date combo uses dark background and red text", HistoryDateComboUsesDarkBackgroundAndRedText),
    ("todo pager returns five tasks per page", TodoPagerReturnsFiveTasksPerPage),
    ("todo pager clamps page index", TodoPagerClampsPageIndex),
    ("history days returns past days newest first", HistoryDaysReturnsPastDaysNewestFirst),
    ("mock data contains yesterday unfinished tasks for transfer", MockDataContainsYesterdayUnfinishedTasksForTransfer),
};

var failures = 0;
foreach (var test in tests)
{
    try
    {
        test.Body();
        Console.WriteLine($"PASS {test.Name}");
    }
    catch (Exception ex)
    {
        failures++;
        Console.Error.WriteLine($"FAIL {test.Name}: {ex.Message}");
    }
}

if (failures > 0)
{
    Console.Error.WriteLine($"{failures} test(s) failed.");
    return 1;
}

Console.WriteLine($"{tests.Count} tests passed.");
return 0;

static void CompletionTracksTodayTasks()
{
    var book = new TodoBook();
    var today = new DateOnly(2026, 7, 2);

    var first = book.AddTask(today, "Write API");
    book.AddTask(today, "Reply email");
    book.SetCompleted(today, first.Id, true);

    AssertEqual((1, 2, 50), book.Completion(today));
}

static void YesterdayUnfinishedMovesAsBatch()
{
    var book = new TodoBook();
    var yesterday = new DateOnly(2026, 7, 1);
    var today = new DateOnly(2026, 7, 2);
    var done = book.AddTask(yesterday, "Done task");
    book.SetCompleted(yesterday, done.Id, true);
    book.AddTask(yesterday, "Fix login bug");
    book.AddTask(yesterday, "Write daily report");

    AssertSequence(["Fix login bug", "Write daily report"], book.UnfinishedFor(yesterday).Select(t => t.Text));

    book.MoveUnfinished(yesterday, today);

    AssertEqual(0, book.UnfinishedFor(yesterday).Count);
    AssertSequence(["Fix login bug", "Write daily report"], book.TasksFor(today).Select(t => t.Text));
    AssertEqual((0, 2, 0), book.Completion(today));
}

static void YesterdayUnfinishedDeletesAsBatch()
{
    var book = new TodoBook();
    var yesterday = new DateOnly(2026, 7, 1);
    var today = new DateOnly(2026, 7, 2);
    book.AddTask(yesterday, "Fix login bug");
    book.AddTask(yesterday, "Write daily report");

    book.DeleteUnfinished(yesterday);

    AssertEqual(0, book.UnfinishedFor(yesterday).Count);
    AssertEqual(0, book.TasksFor(today).Count);
}

static void JsonStoreSavesAndLoadsDateGroupedData()
{
    using var temp = new TempDir();
    var path = Path.Combine(temp.Path, "data.json");
    var store = new JsonTodoStore(path);
    var book = new TodoBook();
    var today = new DateOnly(2026, 7, 2);
    var task = book.AddTask(today, "Deploy Docker");
    book.SetCompleted(today, task.Id, true);

    store.Save(book, new WindowState(10, 20, 380, 500));
    var loaded = store.Load();
    var json = File.ReadAllText(path);

    AssertEqual((1, 1, 100), loaded.Completion(today));
    AssertEqual("Deploy Docker", loaded.TasksFor(today)[0].Text);
    AssertTrue(json.Contains("\"2026-07-02\""), "expected date key in saved json");
}

static void JsonStoreLoadsEmptyBookWhenFileIsCorrupt()
{
    using var temp = new TempDir();
    var path = Path.Combine(temp.Path, "data.json");
    File.WriteAllText(path, "{not json");

    var loaded = new JsonTodoStore(path).Load();

    AssertEqual(0, loaded.DayCount);
}

static void RetroConsoleThemeUsesBlackAndGreenPalette()
{
    AssertEqual("#050805", RetroConsoleTheme.Background);
    AssertEqual("#00FF66", RetroConsoleTheme.Primary);
    AssertEqual("#6A8F72", RetroConsoleTheme.Muted);
    AssertEqual("#FF4040", RetroConsoleTheme.Danger);
}

static void RetroConsoleTitleIsPlainTextWithoutSlashes()
{
    AssertEqual("今日待办", RetroConsoleLabels.WindowTitle);
    AssertTrue(!RetroConsoleLabels.WindowTitle.Contains('/'), "title should not include slash decoration");
}

static void RetroConsoleLayoutReservesFiveVisibleTodoRows()
{
    AssertEqual(360, RetroConsoleLayout.DefaultWindowWidth);
    AssertEqual(430, RetroConsoleLayout.DefaultWindowHeight);
    AssertEqual(340, RetroConsoleLayout.MinWindowWidth);
    AssertEqual(420, RetroConsoleLayout.MinWindowHeight);
    AssertEqual(5, RetroConsoleLayout.VisibleTodoRows);
    AssertEqual(24, RetroConsoleLayout.TodoRowHeight);
    AssertEqual(120, RetroConsoleLayout.TodoListHeight);
    AssertEqual(232, RetroConsoleLayout.TodayPanelHeight);
}

static void HistoryDateComboUsesDarkBackgroundAndRedText()
{
    var xaml = File.ReadAllText(Path.Combine("src", "TodayTodo.App", "MainWindow.xaml"));

    AssertTrue(xaml.Contains("x:Name=\"HistoryDayList\""), "history date selector should use the date combo box");
    AssertTrue(xaml.Contains("Foreground=\"{StaticResource RedBrush}\""), "history date selector should render date text in red");
    AssertTrue(xaml.Contains("Background=\"{StaticResource SurfaceDarkBrush}\""), "history date selector should use the same dark background as the today input");
}

static void TodoPagerReturnsFiveTasksPerPage()
{
    var tasks = Enumerable.Range(1, 12).Select(index => TodoTask.Create($"Task {index}")).ToList();

    var first = TodoPager.Page(tasks, pageIndex: 0, pageSize: 5);
    var third = TodoPager.Page(tasks, pageIndex: 2, pageSize: 5);

    AssertEqual(3, first.TotalPages);
    AssertEqual(0, first.PageIndex);
    AssertSequence(["Task 1", "Task 2", "Task 3", "Task 4", "Task 5"], first.Tasks.Select(task => task.Text));
    AssertSequence(["Task 11", "Task 12"], third.Tasks.Select(task => task.Text));
}

static void TodoPagerClampsPageIndex()
{
    var tasks = Enumerable.Range(1, 6).Select(index => TodoTask.Create($"Task {index}")).ToList();

    var belowRange = TodoPager.Page(tasks, pageIndex: -4, pageSize: 5);
    var aboveRange = TodoPager.Page(tasks, pageIndex: 99, pageSize: 5);

    AssertEqual(0, belowRange.PageIndex);
    AssertEqual(1, aboveRange.PageIndex);
    AssertSequence(["Task 6"], aboveRange.Tasks.Select(task => task.Text));
}

static void HistoryDaysReturnsPastDaysNewestFirst()
{
    var book = new TodoBook();
    var today = new DateOnly(2026, 7, 3);
    book.AddTask(today, "Today task");
    book.AddTask(today.AddDays(-2), "Older task");
    book.AddTask(today.AddDays(-1), "Yesterday task");
    book.AddTask(today.AddDays(1), "Future task");

    var historyDays = book.HistoryDaysBefore(today);

    AssertSequence(new[] { today.AddDays(-1), today.AddDays(-2) }, historyDays);
}

static void MockDataContainsYesterdayUnfinishedTasksForTransfer()
{
    var today = new DateOnly(2026, 7, 2);
    var book = MockTodoData.Create(today);
    var yesterday = today.AddDays(-1);

    AssertSequence(["修登录 Bug", "写日报"], book.UnfinishedFor(yesterday).Select(task => task.Text));
    AssertSequence(["整理今日计划"], book.TasksFor(today).Select(task => task.Text));

    book.MoveUnfinished(yesterday, today);

    AssertEqual(0, book.UnfinishedFor(yesterday).Count);
    AssertSequence(["整理今日计划", "修登录 Bug", "写日报"], book.TasksFor(today).Select(task => task.Text));
}

static void AssertEqual<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new InvalidOperationException($"expected {expected}, got {actual}");
    }
}

static void AssertTrue(bool value, string message)
{
    if (!value)
    {
        throw new InvalidOperationException(message);
    }
}

static void AssertSequence<T>(IReadOnlyList<T> expected, IEnumerable<T> actual)
{
    var list = actual.ToList();
    if (!expected.SequenceEqual(list))
    {
        throw new InvalidOperationException($"expected [{string.Join(", ", expected)}], got [{string.Join(", ", list)}]");
    }
}

sealed class TempDir : IDisposable
{
    public TempDir()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "todaytodo-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Dispose()
    {
        Directory.Delete(Path, recursive: true);
    }
}
