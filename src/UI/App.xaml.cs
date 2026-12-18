using System.IO;
using System.Windows.Threading;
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
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var log = new LogViewModel();
        RegisterExceptionHandlers(log);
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

        if (!await EnsureLicensedAsync(licensing).ConfigureAwait(true))
        {
            Shutdown();
            return;
        }

        var selectedModule = await ShowGameSelectionAsync(licensing, profiles).ConfigureAwait(true);
        if (selectedModule is null)
        {
            Shutdown();
            return;
        }

        await licensing.SessionManager.StartHeartbeatLoopAsync(CancellationToken.None).ConfigureAwait(true);

        var profile = await LoadModuleProfileAsync(profiles, selectedModule).ConfigureAwait(true);
        var viewModel = new MainViewModel(profile, profiles, targeting, capture, ocr, input, inputSender, queue, selection, hwndPicker, log, licensing, selectedModule);

        var window = new MainWindow { DataContext = viewModel };
        window.Title = viewModel.WindowTitle;
        MainWindow = window;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        window.Show();
    }

    private static void RegisterExceptionHandlers(LogViewModel log)
    {
        Current.DispatcherUnhandledException += (_, args) =>
        {
            var path = DiagnosticsService.WriteCrashReport("Dispatcher", args.Exception);
            log.Error("Crash", $"Beklenmeyen arayuz hatasi kaydedildi: {path}", args.Exception);
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                DiagnosticsService.WriteCrashReport("AppDomain", exception);
            }
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            var path = DiagnosticsService.WriteCrashReport("TaskScheduler", args.Exception);
            log.Error("Crash", $"Arka plan hatasi kaydedildi: {path}", args.Exception);
            args.SetObserved();
        };
    }

    private static async Task<GameModuleDefinition?> ShowGameSelectionAsync(LicensingRuntime licensing, IProfileStore profiles)
    {
        var state = GameLauncherStateService.Load();
        var session = await licensing.SessionManager.LoadEncryptedSessionAsync(CancellationToken.None).ConfigureAwait(true);
        var dashboard = LauncherDashboardInfo.Create(session, profiles.ProfilesDirectory, state);
        var dialog = new GameSelectionWindow(dashboard);
        return dialog.ShowDialog() == true
            ? dialog.SelectedModule ?? GameModuleCatalog.Default
            : null;
    }

    private static async Task<BabeMacro.Core.Models.AppProfile> LoadModuleProfileAsync(IProfileStore profiles, GameModuleDefinition module)
    {
        const string legacyProfileName = "Default";
        var shouldCloneLegacy = !string.Equals(module.ProfileName, legacyProfileName, StringComparison.OrdinalIgnoreCase)
            && !ProfileFileExists(profiles, module.ProfileName)
            && ProfileFileExists(profiles, legacyProfileName);

        var profile = await profiles.LoadAsync(shouldCloneLegacy ? legacyProfileName : module.ProfileName, CancellationToken.None)
            .ConfigureAwait(true);

        if (shouldCloneLegacy)
        {
            profile.Name = module.ProfileName;
            await profiles.SaveAsync(profile, CancellationToken.None).ConfigureAwait(true);
        }
        else if (!string.Equals(profile.Name, module.ProfileName, StringComparison.OrdinalIgnoreCase))
        {
            profile.Name = module.ProfileName;
        }

        profile.GameModuleId = module.Id;
        profile.GameModuleName = module.DisplayName;
        GameModuleProfileDefaults.Apply(profile, module, shouldCloneLegacy);
        return profile;
    }

    private static bool ProfileFileExists(IProfileStore profiles, string profileName)
    {
        var safeName = string.Join("_", profileName.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
        return File.Exists(Path.Combine(profiles.ProfilesDirectory, $"{safeName}.json"));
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
