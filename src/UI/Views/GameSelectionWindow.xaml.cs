using System.Windows;
using BabeMacro.UI.Services;

namespace BabeMacro.UI.Views;

public partial class GameSelectionWindow : Window
{
    public GameSelectionWindow(LauncherDashboardInfo dashboard)
    {
        InitializeComponent();
        WindowThemeService.Apply(this);
        LicenseTextBlock.Text = dashboard.LicenseText;
        ClientTextBlock.Text = dashboard.ClientText;
        ProfileTextBlock.Text = dashboard.ProfileText;
        UpdateTextBlock.Text = dashboard.UpdateText;
        LastModuleTextBlock.Text = dashboard.LastModuleText;
        var state = GameLauncherStateService.Load();
        ModuleItemsControl.ItemsSource = GameModuleCatalog.Modules
            .Select(module => new GameModuleSelectionItem(
                module,
                string.Equals(module.Id, state.LastModuleId, StringComparison.OrdinalIgnoreCase),
                ResolveRecentRank(state, module)))
            .OrderBy(item => item.IsLastSelected ? 0 : item.RecentRank > 0 ? 1 : 2)
            .ThenBy(item => item.RecentRank == 0 ? int.MaxValue : item.RecentRank)
            .ThenBy(item => item.DisplayName)
            .ToList();
    }

    public GameModuleDefinition? SelectedModule { get; private set; }

    private void ModuleButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: GameModuleSelectionItem item })
        {
            return;
        }

        var module = item.Module;
        if (!module.IsAvailable)
        {
            StatusTextBlock.Text = $"{module.DisplayName} modulu henuz hazir degil.";
            return;
        }

        SelectedModule = module;
        GameLauncherStateService.SaveSelected(module);
        DialogResult = true;
        Close();
    }

    private static int ResolveRecentRank(GameLauncherState state, GameModuleDefinition module)
    {
        var index = state.RecentModuleIds.FindIndex(id => string.Equals(id, module.Id, StringComparison.OrdinalIgnoreCase));
        return index < 0 ? 0 : index + 1;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
