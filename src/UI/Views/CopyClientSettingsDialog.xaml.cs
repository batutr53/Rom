using System.Collections.ObjectModel;
using System.Windows;
using BabeMacro.UI.Services;
using BabeMacro.UI.ViewModels;

namespace BabeMacro.UI.Views;

public partial class CopyClientSettingsDialog : Window
{
    public CopyClientSettingsDialog(ClientViewModel source, IEnumerable<ClientViewModel> clients)
    {
        InitializeComponent();
        WindowThemeService.Apply(this);
        Items = new ObservableCollection<CopyClientSelectionItemViewModel>(
            clients
                .OrderBy(client => client.Profile.Index)
                .Select(client => new CopyClientSelectionItemViewModel(client, ReferenceEquals(client, source))));
        Options = CopyClientSettingsOptions.All();
        SourceText = $"{source.Name} ayarlari secilen clientlara kopyalanacak.";
        DataContext = this;
    }

    public ObservableCollection<CopyClientSelectionItemViewModel> Items { get; }
    public CopyClientSettingsOptions Options { get; }
    public string SourceText { get; }
    public IReadOnlyList<ClientViewModel> SelectedClients => Items
        .Where(item => item.IsSelected && item.CanSelect)
        .Select(item => item.Client)
        .ToList();

    private void SelectAllClick(object sender, RoutedEventArgs e)
    {
        foreach (var item in Items.Where(item => item.CanSelect))
        {
            item.IsSelected = true;
        }
    }

    private void ClearClick(object sender, RoutedEventArgs e)
    {
        foreach (var item in Items)
        {
            item.IsSelected = false;
        }
    }

    private void CopyClick(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void CancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
