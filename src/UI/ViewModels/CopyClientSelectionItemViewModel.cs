namespace BabeMacro.UI.ViewModels;

public sealed class CopyClientSelectionItemViewModel : ObservableObject
{
    private bool _isSelected;

    public CopyClientSelectionItemViewModel(ClientViewModel client, bool isSource)
    {
        Client = client;
        IsSource = isSource;
    }

    public ClientViewModel Client { get; }
    public string Name => IsSource ? $"{Client.Name} (kaynak)" : Client.Name;
    public int Index => Client.Profile.Index;
    public bool IsSource { get; }
    public bool CanSelect => !IsSource;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (!CanSelect)
            {
                value = false;
            }

            SetProperty(ref _isSelected, value);
        }
    }
}
