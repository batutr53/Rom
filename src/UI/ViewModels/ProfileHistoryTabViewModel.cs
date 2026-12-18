using System.Collections.ObjectModel;
using System.Windows.Input;

namespace BabeMacro.UI.ViewModels;

public sealed class ProfileHistoryTabViewModel : ObservableObject
{
    private readonly Action _refresh;
    private ProfileBackupItemViewModel? _selectedBackup;
    private string _summary = "Profil yedegi bekliyor.";
    private string _diffSummary = "Diff alinmadi.";

    public ProfileHistoryTabViewModel(
        ObservableCollection<ProfileBackupItemViewModel> backups,
        ObservableCollection<ProfileHealthItemViewModel> healthItems,
        ICommand createBackupCommand,
        ICommand restoreSelectedBackupCommand,
        ICommand refreshBackupsCommand,
        ICommand openBackupFolderCommand,
        ICommand refreshHealthCommand,
        ICommand autoFixHealthCommand,
        ICommand diffSelectedBackupCommand,
        Action refresh)
    {
        Backups = backups;
        HealthItems = healthItems;
        CreateBackupCommand = createBackupCommand;
        RestoreSelectedBackupCommand = restoreSelectedBackupCommand;
        RefreshBackupsCommand = refreshBackupsCommand;
        OpenBackupFolderCommand = openBackupFolderCommand;
        RefreshHealthCommand = refreshHealthCommand;
        AutoFixHealthCommand = autoFixHealthCommand;
        DiffSelectedBackupCommand = diffSelectedBackupCommand;
        _refresh = refresh;
    }

    public string Header => "Profil";
    public bool ShowStatusDot => false;
    public ObservableCollection<ProfileBackupItemViewModel> Backups { get; }
    public ObservableCollection<ProfileHealthItemViewModel> HealthItems { get; }
    public ICommand CreateBackupCommand { get; }
    public ICommand RestoreSelectedBackupCommand { get; }
    public ICommand RefreshBackupsCommand { get; }
    public ICommand OpenBackupFolderCommand { get; }
    public ICommand RefreshHealthCommand { get; }
    public ICommand AutoFixHealthCommand { get; }
    public ICommand DiffSelectedBackupCommand { get; }

    public ProfileBackupItemViewModel? SelectedBackup
    {
        get => _selectedBackup;
        set
        {
            if (SetProperty(ref _selectedBackup, value))
            {
                Summary = value is null ? "Yedek secilmedi." : $"{value.Name} secildi.";
                (RestoreSelectedBackupCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                (DiffSelectedBackupCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public string Summary
    {
        get => _summary;
        set => SetProperty(ref _summary, value);
    }

    public string DiffSummary
    {
        get => _diffSummary;
        set => SetProperty(ref _diffSummary, value);
    }

    public void Refresh()
    {
        _refresh();
        if (SelectedBackup is null && Backups.Count > 0)
        {
            SelectedBackup = Backups[0];
        }
    }
}
