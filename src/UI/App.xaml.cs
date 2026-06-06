using System.Windows;
using Rom.Capture;
using Rom.Config.Profiles;
using Rom.Core.Services;
using Rom.Input;
using Rom.UI.Services;
using Rom.UI.ViewModels;

namespace Rom.UI;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var log = new LogViewModel();
        IProfileStore profiles = new JsonProfileStore();
        IWindowTargetingService targeting = new WindowTargetingService();
        IInputRouter input = new BackgroundInputRouter(log);
        IInputActionQueue queue = new InputActionQueue(log);
        IInputSender inputSender = new QueuedInputSender(input, queue);
        IWindowCaptureService capture = new WindowCaptureService(log);
        ITextOcrService ocr = new TesseractOcrService(log);
        ISelectionOverlayService selection = new SelectionOverlayService();
        IWindowHandlePickerService hwndPicker = new WindowHandlePickerService(targeting, log);

        var profile = await profiles.LoadAsync("Default", CancellationToken.None).ConfigureAwait(true);
        var viewModel = new MainViewModel(profile, profiles, targeting, capture, ocr, input, inputSender, queue, selection, hwndPicker, log);

        var window = new MainWindow { DataContext = viewModel };
        MainWindow = window;
        window.Show();
    }
}
