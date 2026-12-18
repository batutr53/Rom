using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using BabeMacro.Core.Services;
using BabeMacro.UI.Services;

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
    private readonly object _fileGate = new();
    private readonly string _logFilePath;
    private bool _debugEnabled;

    public LogViewModel()
    {
        Directory.CreateDirectory(DiagnosticsService.LogDirectory);
        _logFilePath = Path.Combine(DiagnosticsService.LogDirectory, $"babemacro-{DateTimeOffset.Now:yyyyMMdd}.log");
    }

    public ObservableCollection<LogEntryViewModel> Entries { get; } = [];

    public bool DebugEnabled
    {
        get => _debugEnabled;
        set => SetProperty(ref _debugEnabled, value);
    }

    public string LogFilePath => _logFilePath;

    public IReadOnlyList<LogEntryViewModel> SnapshotEntries()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            return Entries.ToList();
        }

        return dispatcher.Invoke(() => Entries.ToList());
    }

    public void Info(string source, string message)
    {
        if (DebugEnabled)
        {
            Add("BILGI", source, message);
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
        WriteToFile(entry);
        Entries.Insert(0, entry);
        while (Entries.Count > 400)
        {
            Entries.RemoveAt(Entries.Count - 1);
        }
    }

    private void WriteToFile(LogEntryViewModel entry)
    {
        try
        {
            lock (_fileGate)
            {
                File.AppendAllText(
                    _logFilePath,
                    $"{entry.Time:O}\t{entry.Level}\t{entry.Source}\t{entry.Message}{Environment.NewLine}",
                    Encoding.UTF8);
            }
        }
        catch
        {
            // Logging must never break the macro runtime.
        }
    }
}
