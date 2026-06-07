using System.Windows;
using BabeMacro.UI.Services;

namespace BabeMacro.UI;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        WindowThemeService.Apply(this);
    }
}
