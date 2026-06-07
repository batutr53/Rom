using System.Windows;
using BabeMacro.Capture;
using BabeMacro.Config.Profiles;
using BabeMacro.Core.Services;
using BabeMacro.Input;
using BabeMacro.UI.Services;
using BabeMacro.UI.ViewModels;
using BabeMacro.UI.Views;

namespace BabeMacro.UI;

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
        var licensing = LicensingCompositionRoot.Create();
        var profileTask = profiles.LoadAsync("Default", CancellationToken.None);

        if (!await EnsureLicensedAsync(licensing).ConfigureAwait(true))
        {
            Shutdown();
            return;
        }

        await licensing.SessionManager.StartHeartbeatLoopAsync(CancellationToken.None).ConfigureAwait(true);

        var profile = await profileTask.ConfigureAwait(true);
        var viewModel = new MainViewModel(profile, profiles, targeting, capture, ocr, input, inputSender, queue, selection, hwndPicker, log, licensing);

        var window = new MainWindow { DataContext = viewModel };
        MainWindow = window;
        window.Show();
    }

    private static async Task<bool> EnsureLicensedAsync(LicensingRuntime licensing)
    {
        var session = await licensing.SessionManager.LoadEncryptedSessionAsync(CancellationToken.None).ConfigureAwait(true);
        if (session is not null)
        {
            try
            {
                await licensing.Workflow.ValidateExistingSessionAsync(CancellationToken.None).ConfigureAwait(true);
                return true;
            }
            catch
            {
                if (session.IsWithinOfflineGrace(DateTimeOffset.UtcNow))
                {
                    return true;
                }
            }
        }

        var dialog = new LicenseActivationWindow(licensing.Workflow);
        return dialog.ShowDialog() == true;
    }
}
