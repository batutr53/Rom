using System.ComponentModel;

namespace Rom.UI.ViewModels;

public sealed class MonitorPartyMemberViewModel : ObservableObject
{
    private readonly ClientViewModel _client;
    private readonly PartyMemberHealViewModel _member;

    public MonitorPartyMemberViewModel(ClientViewModel client, PartyMemberHealViewModel member)
    {
        _client = client;
        _member = member;
        _client.PropertyChanged += ClientOnPropertyChanged;
        _member.PropertyChanged += MemberOnPropertyChanged;
    }

    public string ClientName => _client.Name;
    public int ClientIndex => _client.Profile.Index;
    public int MemberIndex => _member.Index;
    public string SelectKey => _member.SelectKey;
    public int CurrentHpPercent => _member.CurrentHpPercent;
    public string Status => _member.Status;
    public string LastHealText => _member.LastHealText;
    public bool IsEnabled => _member.IsEnabled;

    private void MemberOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PartyMemberHealViewModel.SelectKey)
            or nameof(PartyMemberHealViewModel.CurrentHpPercent)
            or nameof(PartyMemberHealViewModel.Status)
            or nameof(PartyMemberHealViewModel.LastHealText)
            or nameof(PartyMemberHealViewModel.IsEnabled))
        {
            OnPropertyChanged(e.PropertyName);
        }
    }

    private void ClientOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ClientViewModel.Name))
        {
            OnPropertyChanged(nameof(ClientName));
        }
    }
}
