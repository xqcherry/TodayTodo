using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TodayTodo.Core;

namespace TodayTodo.App;

public partial class MainWindow : Window
{
    private const int PageSize = RetroConsoleLayout.VisibleTodoRows;
    private readonly DateOnly _today = DateOnly.FromDateTime(DateTime.Today);
    private readonly DateOnly _yesterday = DateOnly.FromDateTime(DateTime.Today.AddDays(-1));
    private readonly JsonTodoStore _store = new();
    private readonly TodoBook _book;
    private int _todayPageIndex;
    private bool _showingHistory;
    private bool _refreshingHistory;
    private DateOnly? _selectedHistoryDay;

    public MainWindow()
    {
        InitializeComponent();
        _book = _store.Load();
        RestoreWindow();
        Refresh();
    }

    private void RestoreWindow()
    {
        var window = _store.LoadWindow();
        if (window is null)
        {
            Width = RetroConsoleLayout.DefaultWindowWidth;
            Height = RetroConsoleLayout.DefaultWindowHeight;
            return;
        }

        Left = window.Left;
        Top = window.Top;
        Width = Math.Max(RetroConsoleLayout.MinWindowWidth, Math.Min(window.Width, RetroConsoleLayout.DefaultWindowWidth));
        Height = Math.Max(RetroConsoleLayout.MinWindowHeight, Math.Min(window.Height, RetroConsoleLayout.DefaultWindowHeight));
    }

    private void Refresh()
    {
        TitleText.Text = RetroConsoleLabels.WindowTitle;
        DateText.Text = _today.ToString("yyyy-MM-dd ddd");
        HistoryButton.Content = _showingHistory ? "今天" : "历史";
        RenderYesterday();
        RenderToday();
        RenderHistory();
        RenderCompletion();
    }

    private void RenderYesterday()
    {
        var tasks = _book.UnfinishedFor(_yesterday);
        YesterdayBox.Visibility = !_showingHistory && tasks.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        YesterdayTitle.Text = $"昨天还有 {tasks.Count} 项未完成";
    }

    private void RenderToday()
    {
        TodayPanel.Visibility = _showingHistory ? Visibility.Collapsed : Visibility.Visible;
        var tasks = _book.TasksFor(_today);
        EmptyTodayText.Visibility = tasks.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        TodayList.Visibility = tasks.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        TodayList.Items.Clear();
        var page = TodoPager.Page(tasks, _todayPageIndex, PageSize);
        _todayPageIndex = page.PageIndex;

        foreach (var task in page.Tasks)
        {
            TodayList.Items.Add(BuildTaskRow(task));
        }

        PagerPanel.Visibility = tasks.Count > PageSize ? Visibility.Visible : Visibility.Collapsed;
        PreviousPageButton.IsEnabled = page.HasPrevious;
        NextPageButton.IsEnabled = page.HasNext;
        PageText.Text = $"{page.PageIndex + 1} / {page.TotalPages}";
    }

    private void RenderHistory()
    {
        HistoryPanel.Visibility = _showingHistory ? Visibility.Visible : Visibility.Collapsed;
        if (!_showingHistory)
        {
            return;
        }

        var historyDays = _book.HistoryDaysBefore(_today);
        if (_selectedHistoryDay is null || !historyDays.Contains(_selectedHistoryDay.Value))
        {
            _selectedHistoryDay = historyDays.Count == 0 ? null : historyDays[0];
        }

        _refreshingHistory = true;
        HistoryDayList.Items.Clear();
        foreach (var day in historyDays)
        {
            HistoryDayList.Items.Add(new ComboBoxItem
            {
                Content = day.ToString("yyyy-MM-dd ddd"),
                Tag = day,
                Background = Brush(RetroConsoleTheme.SurfaceDark),
                Foreground = Brush(RetroConsoleTheme.Danger),
            });
        }

        HistoryDayList.SelectedIndex = _selectedHistoryDay is null
            ? -1
            : historyDays.ToList().IndexOf(_selectedHistoryDay.Value);
        _refreshingHistory = false;

        RenderHistoryTasks();
    }

    private void RenderHistoryTasks()
    {
        HistoryTaskList.Items.Clear();
        if (_selectedHistoryDay is null)
        {
            EmptyHistoryText.Visibility = Visibility.Visible;
            HistoryTaskList.Visibility = Visibility.Collapsed;
            return;
        }

        var tasks = _book.TasksFor(_selectedHistoryDay.Value);
        EmptyHistoryText.Visibility = tasks.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        HistoryTaskList.Visibility = tasks.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

        foreach (var task in tasks)
        {
            HistoryTaskList.Items.Add(BuildReadOnlyTaskRow(task));
        }
    }

    private UIElement BuildTaskRow(TodoTask task)
    {
        var row = new Grid { Height = RetroConsoleLayout.TodoRowHeight };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var check = new Border
        {
            Width = 18,
            Height = 18,
            BorderThickness = new Thickness(1),
            BorderBrush = task.Completed ? Brush(RetroConsoleTheme.Muted) : Brush(RetroConsoleTheme.Primary),
            Background = Brush(RetroConsoleTheme.SurfaceDark),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
            Cursor = Cursors.Hand,
            Child = new TextBlock
            {
                Text = task.Completed ? "✓" : "",
                Foreground = Brush(RetroConsoleTheme.Primary),
                FontFamily = new FontFamily("Cascadia Mono"),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
        check.MouseLeftButtonUp += (_, _) => ToggleTask(task.Id, !task.Completed);
        Grid.SetColumn(check, 0);

        var text = new TextBlock
        {
            Text = task.Text,
            Foreground = task.Completed ? Brush(RetroConsoleTheme.Muted) : Brush(RetroConsoleTheme.Text),
            FontFamily = new FontFamily("Microsoft YaHei UI"),
            FontSize = 13,
            VerticalAlignment = VerticalAlignment.Center,
            TextDecorations = task.Completed ? TextDecorations.Strikethrough : null,
        };
        Grid.SetColumn(text, 1);

        var delete = new TextBlock
        {
            Text = "×",
            Foreground = Brush(RetroConsoleTheme.Danger),
            FontFamily = new FontFamily("Cascadia Mono"),
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Cursor = Cursors.Hand,
            Margin = new Thickness(10, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        delete.MouseLeftButtonUp += (_, _) => DeleteTask(task.Id);
        Grid.SetColumn(delete, 2);

        row.Children.Add(check);
        row.Children.Add(text);
        row.Children.Add(delete);
        return row;
    }

    private UIElement BuildReadOnlyTaskRow(TodoTask task)
    {
        var row = new Grid { Height = RetroConsoleLayout.TodoRowHeight };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var check = new Border
        {
            Width = 18,
            Height = 18,
            BorderThickness = new Thickness(1),
            BorderBrush = task.Completed ? Brush(RetroConsoleTheme.Muted) : Brush(RetroConsoleTheme.Primary),
            Background = Brush(RetroConsoleTheme.SurfaceDark),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
            Child = new TextBlock
            {
                Text = task.Completed ? "✓" : "",
                Foreground = Brush(RetroConsoleTheme.Primary),
                FontFamily = new FontFamily("Cascadia Mono"),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
        Grid.SetColumn(check, 0);

        var text = new TextBlock
        {
            Text = task.Text,
            Foreground = task.Completed ? Brush(RetroConsoleTheme.Muted) : Brush(RetroConsoleTheme.Text),
            FontFamily = new FontFamily("Microsoft YaHei UI"),
            FontSize = 13,
            VerticalAlignment = VerticalAlignment.Center,
            TextDecorations = task.Completed ? TextDecorations.Strikethrough : null,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        Grid.SetColumn(text, 1);

        row.Children.Add(check);
        row.Children.Add(text);
        return row;
    }

    private void RenderCompletion()
    {
        var (completed, total, percent) = _book.Completion(_today);
        CompletionCount.Text = $"{completed} / {total}";
        CompletionPercent.Text = $"{percent}%";
        var trackWidth = ProgressTrack.ActualWidth > 0 ? ProgressTrack.ActualWidth : Math.Max(0, ActualWidth - 88);
        ProgressFill.Width = Math.Max(0, trackWidth * percent / 100.0);
    }

    private void NewTaskKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        var text = NewTaskText.Text.Trim();
        if (text.Length == 0)
        {
            return;
        }

        _book.AddTask(_today, text);
        _todayPageIndex = TodoPager.Page(_book.TasksFor(_today), int.MaxValue, PageSize).PageIndex;
        NewTaskText.Clear();
        SaveAndRefresh();
    }

    private void ToggleTask(string taskId, bool completed)
    {
        _book.SetCompleted(_today, taskId, completed);
        SaveAndRefresh();
    }

    private void DeleteTask(string taskId)
    {
        _book.DeleteTask(_today, taskId);
        _todayPageIndex = TodoPager.Page(_book.TasksFor(_today), _todayPageIndex, PageSize).PageIndex;
        SaveAndRefresh();
    }

    private void MoveYesterdayClicked(object sender, RoutedEventArgs e)
    {
        _book.MoveUnfinished(_yesterday, _today);
        _todayPageIndex = TodoPager.Page(_book.TasksFor(_today), int.MaxValue, PageSize).PageIndex;
        SaveAndRefresh();
    }

    private void PreviousPageClicked(object sender, RoutedEventArgs e)
    {
        _todayPageIndex--;
        Refresh();
    }

    private void NextPageClicked(object sender, RoutedEventArgs e)
    {
        _todayPageIndex++;
        Refresh();
    }

    private void HistoryClicked(object sender, RoutedEventArgs e)
    {
        _showingHistory = !_showingHistory;
        Refresh();
    }

    private void TodayClicked(object sender, RoutedEventArgs e)
    {
        _showingHistory = false;
        Refresh();
    }

    private void HistoryDayChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_refreshingHistory)
        {
            return;
        }

        if (HistoryDayList.SelectedItem is ComboBoxItem { Tag: DateOnly day })
        {
            _selectedHistoryDay = day;
            RenderHistoryTasks();
        }
    }

    private void DeleteYesterdayClicked(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("删除昨天所有未完成任务？", "TodayTodo", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
        {
            _book.DeleteUnfinished(_yesterday);
            SaveAndRefresh();
        }
    }

    private void CloseClicked(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        Save();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        RenderCompletion();
    }

    private void SaveAndRefresh()
    {
        Save();
        Refresh();
    }

    private void Save()
    {
        _store.Save(_book, new TodayTodo.Core.WindowState(Left, Top, Width, Height));
    }

    private static SolidColorBrush Brush(string color)
    {
        return (SolidColorBrush)new BrushConverter().ConvertFromString(color)!;
    }
}
