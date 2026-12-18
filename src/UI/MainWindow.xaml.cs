using System.Windows;
using System.Windows.Interop;
using BabeMacro.UI.Services;
using BabeMacro.UI.ViewModels;

namespace BabeMacro.UI;

public partial class MainWindow : Window
{
    private const int WmEnterSizeMove = 0x0231;
    private const int WmExitSizeMove = 0x0232;

    public MainWindow()
    {
        InitializeComponent();
        WindowThemeService.Apply(this);
        SourceInitialized += OnSourceInitialized;
        Closing += OnClosing;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        if (PresentationSource.FromVisual(this) is HwndSource source)
        {
            source.AddHook(WindowMessageHook);
        }
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return IntPtr.Zero;
        }

        if (msg == WmEnterSizeMove)
        {
            viewModel.SetWindowMoveActive(true);
        }
        else if (msg == WmExitSizeMove)
        {
            viewModel.SetWindowMoveActive(false);
        }

        return IntPtr.Zero;
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (DataContext is MainViewModel { SaveCommand: { } saveCommand } && saveCommand.CanExecute(null))
        {
            saveCommand.Execute(null);
        }
    }
}
