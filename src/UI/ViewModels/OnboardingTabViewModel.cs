using System.Collections.ObjectModel;
using System.Windows.Input;

namespace BabeMacro.UI.ViewModels;

public sealed class OnboardingTabViewModel : ObservableObject
{
    private readonly Func<string> _summary;

    public OnboardingTabViewModel(IEnumerable<OnboardingStepViewModel> steps, Func<string> summary, ICommand refreshCommand, ICommand fullSetupCommand)
    {
        Steps = new ObservableCollection<OnboardingStepViewModel>(steps);
        _summary = summary;
        RefreshCommand = refreshCommand;
        FullSetupCommand = fullSetupCommand;
    }

    public string Header => "Kurulum";
    public bool ShowStatusDot => false;
    public ObservableCollection<OnboardingStepViewModel> Steps { get; }
    public ICommand RefreshCommand { get; }
    public ICommand FullSetupCommand { get; }
    public string Summary => _summary();

    public void Refresh()
    {
        foreach (var step in Steps)
        {
            step.Refresh();
        }

        OnPropertyChanged(nameof(Summary));
    }
}

public sealed class OnboardingStepViewModel : ObservableObject
{
    private readonly Func<string> _status;

    public OnboardingStepViewModel(string title, string description, Func<string> status, ICommand command)
    {
        Title = title;
        Description = description;
        _status = status;
        Command = command;
    }

    public string Title { get; }
    public string Description { get; }
    public ICommand Command { get; }
    public string Status => _status();

    public void Refresh()
    {
        OnPropertyChanged(nameof(Status));
        if (Command is RelayCommand relay)
        {
            relay.RaiseCanExecuteChanged();
        }
        else if (Command is AsyncRelayCommand asyncRelay)
        {
            asyncRelay.RaiseCanExecuteChanged();
        }
    }
}
