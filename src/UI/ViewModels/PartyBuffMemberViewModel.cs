using BabeMacro.Core.Models;

namespace BabeMacro.UI.ViewModels;

public sealed class PartyBuffMemberViewModel : ObservableObject
{
    private string _status = "Bekliyor";
    private string _lastBuffText = "-";
    private string _lastAcText = "-";

    public PartyBuffMemberViewModel(PartyBuffMemberSettings model)
    {
        Model = model;
    }

    public PartyBuffMemberSettings Model { get; }
    public int Index => Model.Index;

    public bool IsEnabled
    {
        get => Model.IsEnabled;
        set
        {
            if (Model.IsEnabled != value)
            {
                Model.IsEnabled = value;
                OnPropertyChanged();
            }
        }
    }

    public string SelectKey
    {
        get => Model.SelectKey;
        set
        {
            if (Model.SelectKey != value)
            {
                Model.SelectKey = value;
                OnPropertyChanged();
            }
        }
    }

    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public string LastBuffText
    {
        get => _lastBuffText;
        private set => SetProperty(ref _lastBuffText, value);
    }

    public string LastAcText
    {
        get => _lastAcText;
        private set => SetProperty(ref _lastAcText, value);
    }

    public void UpdateStatus(PartyBuffStatus status)
    {
        Status = status.Status;
        LastBuffText = status.LastBuffAt?.ToLocalTime().ToString("HH:mm:ss") ?? "-";
        LastAcText = status.LastAcAt?.ToLocalTime().ToString("HH:mm:ss") ?? "-";
    }
}
