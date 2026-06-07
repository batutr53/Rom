using System.Collections.ObjectModel;
using System.Windows;
using BabeMacro.Core.Services;

namespace BabeMacro.UI.ViewModels;

public sealed class LogEntryViewModel
{
    public DateTimeOffset Time { get; init; }
    public string Level { get; init; } = string.Empty;
    public string Source { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}

public sealed class LogViewModel : ObservableObject, ILogSink
{
    private bool _debugEnabled;

    public ObservableCollection<LogEntryViewModel> Entries { get; } = [];

    public bool DebugEnabled
    {
        get => _debugEnabled;
        set => SetProperty(ref _debugEnabled, value);
    }

    public void Info(string source, string message)
    {
        if (DebugEnabled)
        {
            Add("BİLGİ", source, message);
        }
    }

    public void Warn(string source, string message) => Add("UYARI", source, message);

    public void Error(string source, string message, Exception exception) => Add("HATA", source, $"{message}: {exception.Message}");

    private void Add(string level, string source, string message)
    {
        var entry = new LogEntryViewModel
        {
            Time = DateTimeOffset.Now,
            Level = level,
            Source = source,
            Message = message
        };

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            Push(entry);
        }
        else
        {
            dispatcher.Invoke(() => Push(entry));
        }
    }

    private void Push(LogEntryViewModel entry)
    {
        Entries.Insert(0, entry);
        while (Entries.Count > 400)
        {
            Entries.RemoveAt(Entries.Count - 1);
        }
    }
}
