using System.ComponentModel;

namespace BabeMacro.UI.ViewModels;

public sealed class MonitorPartyMemberViewModel : ObservableObject, IDisposable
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
    public bool IsCritical => _member.CurrentHpPercent > 0 && _member.Status is "Dusuk" or "Heal atiliyor" or "Bekleme";
    public bool BlinkVisible => _client.BlinkVisible;

    private void MemberOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PartyMemberHealViewModel.SelectKey)
            or nameof(PartyMemberHealViewModel.CurrentHpPercent)
            or nameof(PartyMemberHealViewModel.Status)
            or nameof(PartyMemberHealViewModel.LastHealText)
            or nameof(PartyMemberHealViewModel.IsEnabled))
        {
            OnPropertyChanged(e.PropertyName);
            OnPropertyChanged(nameof(IsCritical));
        }
    }

    private void ClientOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ClientViewModel.Name))
        {
            OnPropertyChanged(nameof(ClientName));
        }

        if (e.PropertyName is nameof(ClientViewModel.BlinkVisible))
        {
            OnPropertyChanged(nameof(BlinkVisible));
        }
    }

    public void Dispose()
    {
        _client.PropertyChanged -= ClientOnPropertyChanged;
        _member.PropertyChanged -= MemberOnPropertyChanged;
    }
}
