using System.Windows;
using BabeMacro.UI.Services;

namespace BabeMacro.UI.Views;

public partial class GameSelectionWindow : Window
{
    public GameSelectionWindow()
    {
        InitializeComponent();
        WindowThemeService.Apply(this);
        ModuleItemsControl.ItemsSource = GameModuleCatalog.Modules;
    }

    public GameModuleDefinition? SelectedModule { get; private set; }

    private void ModuleButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: GameModuleDefinition module })
        {
            return;
        }

        if (!module.IsAvailable)
        {
            StatusTextBlock.Text = $"{module.DisplayName} modulu henuz hazir degil.";
            return;
        }

        SelectedModule = module;
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
