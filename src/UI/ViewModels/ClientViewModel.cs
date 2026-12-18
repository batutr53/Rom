using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Media;
using MacroApp.Licensing.Client.LicenseGate;
using BabeMacro.Core.Models;
using BabeMacro.Core.Services;
using BabeMacro.UI.Services;
using BabeMacro.UI.Views;

namespace BabeMacro.UI.ViewModels;

public sealed class ClientViewModel : ObservableObject
{
    private readonly IWindowTargetingService _targeting;
    private readonly IInputRouter _inputRouter;
    private readonly ISelectionOverlayService _selection;
    private readonly IWindowHandlePickerService _hwndPicker;
    private readonly IWindowCaptureService _capture;
    private readonly ITextOcrService _ocr;
    private readonly ILogSink _log;
    private readonly ILicenseGate _licenseGate;
    private readonly Func<UiPerformanceMode> _getUiPerformanceMode;
    private readonly DispatcherTimer _previewTimer;
    private readonly ClientAutomationWorker _worker;
    private WindowCandidate? _selectedWindow;
    private bool _isRunning;
    private bool _isPreviewActive;
    private bool _previewUpdating;
    private bool _statsUpdateQueued;
    private bool _blinkVisible = true;
    private bool _lastDisplayedCaptchaDetected;
    private DateTimeOffset _lastUiStatsUpdateAt = DateTimeOffset.MinValue;
    private SelectedAreasOverlayWindow? _selectedAreasWindow;
    private double _lastHpPercent;
    private double _lastMpPercent;
    private string _lastMessage = "Boşta";
    private string _hpReadout = "-";
    private string _mpReadout = "-";
    private string _targetOcrReadout = "-";
    private string _lastInputText = "-";
    private string _lastInputAtText = "-";
    private string _lastLoopText = "-";
    private string _performanceBadgeText = "Perf -";
    private string _lastCaptureText = "-";
    private string _lastOcrText = "-";
    private string _totalInputsText = "0";
    private string _lastTargetSeenText = "-";
    private string _lastErrorText = "-";
    private ImageSource? _hpPreview;
    private ImageSource? _mpPreview;
    private ImageSource? _targetOcrPreview;
    private ImageSource? _guardPreview;
    private string _ocrCalibrationSummary = "OCR kalibrasyon bekliyor";
    private DateTimeOffset? _lastGuardAlertAt;
    private DateTimeOffset _lastCriticalHpAlertAt = DateTimeOffset.MinValue;

    public ClientViewModel(
        ClientProfile profile,
        IWindowTargetingService targeting,
        IWindowCaptureService capture,
        ITextOcrService ocr,
        IInputRouter inputRouter,
        IInputSender input,
        IInputActionQueue inputQueue,
        ISelectionOverlayService selection,
        IWindowHandlePickerService hwndPicker,
        ILogSink log,
        ILicenseGate licenseGate,
        Func<UiPerformanceMode>? getUiPerformanceMode = null)
    {
        Profile = profile;
        _targeting = targeting;
        _inputRouter = inputRouter;
        _selection = selection;
        _hwndPicker = hwndPicker;
        _capture = capture;
        _ocr = ocr;
        _log = log;
        _licenseGate = licenseGate;
        _getUiPerformanceMode = getUiPerformanceMode ?? (() => UiPerformanceMode.Dengeli);
        _worker = new ClientAutomationWorker(targeting, capture, ocr, input, log, licenseGate);

        Hp = new BarWatcherViewModel(profile.Hp);
        Mp = new BarWatcherViewModel(profile.Mp);
        AutoAttack = new AutoAttackViewModel(profile.AutoAttack);
        PartyHeal = new PartyHealViewModel(profile.PartyHeal, targeting, capture, selection, new PartyHealService(targeting, capture, inputRouter, inputQueue, log, licenseGate), log);
        PartyBuff = new PartyBuffViewModel(profile.PartyBuff, new PartyBuffService(targeting, inputRouter, inputQueue, log, licenseGate), log);
        CaptchaGuard = new CaptchaGuardViewModel(profile.CaptchaGuard);
        Alerts = new ClientAlertViewModel(profile.Alerts);
        MacroSlots = new ObservableCollection<MacroSlotViewModel>(profile.MacroSlots.Select(s => new MacroSlotViewModel(s)));
        ClickSlots = new ObservableCollection<ClickSlotViewModel>(profile.ClickSlots.Select(s => new ClickSlotViewModel(s)));

        RefreshWindowsCommand = new RelayCommand(RefreshWindows);
        BindWindowCommand = new RelayCommand(BindSelectedWindow, () => SelectedWindow is not null);
        PickHwndCommand = new AsyncRelayCommand(PickHwndAsync);
        StartStopCommand = new AsyncRelayCommand(StartStopAsync, () => IsRunning || (IsEnabled && Profile.Target.HasTarget));
        PickHpAreaCommand = new AsyncRelayCommand(() => PickAreaAsync(Hp));
        PickMpAreaCommand = new AsyncRelayCommand(() => PickAreaAsync(Mp));
        CalibrateHpCommand = new AsyncRelayCommand(() => CalibrateBarAsync(Hp));
        CalibrateMpCommand = new AsyncRelayCommand(() => CalibrateBarAsync(Mp));
        PickTargetNameAreaCommand = new AsyncRelayCommand(PickTargetNameAreaAsync);
        TestTargetOcrCommand = new AsyncRelayCommand(TestTargetOcrAsync);
        RunOcrCalibrationCommand = new AsyncRelayCommand(RunOcrCalibrationAsync);
        ShowSelectedAreasCommand = new RelayCommand(ShowSelectedAreas, () => Profile.Target.HasTarget);
        HideSelectedAreasCommand = new RelayCommand(HideSelectedAreas, () => _selectedAreasWindow is not null);
        PickClickPointCommand = new AsyncRelayCommand(PickClickPointAsync, p => p is ClickSlotViewModel);
        AddMacroSlotCommand = new RelayCommand(AddMacroSlot);
        PickCaptchaAreaCommand = new AsyncRelayCommand(PickCaptchaAreaAsync);
        ClearCaptchaAreaCommand = new RelayCommand(() => CaptchaGuard.ClearArea());
        TestCaptchaGuardCommand = new AsyncRelayCommand(TestCaptchaGuardAsync);
        ContinueAfterGuardCommand = new AsyncRelayCommand(ContinueAfterGuardAsync, () => !IsRunning && Profile.Target.HasTarget && Profile.Stats.CaptchaDetected);

        LastHpPercent = profile.Stats.LastHpPercent;
        LastMpPercent = profile.Stats.LastMpPercent;
        LastMessage = profile.Stats.LastMessage;
        _lastDisplayedCaptchaDetected = profile.Stats.CaptchaDetected;
        ApplyRuntimeStats(profile.Stats);

        _previewTimer = new DispatcherTimer
        {
            Interval = ResolvePreviewInterval(profile.PerformanceMode, _getUiPerformanceMode())
        };
        _previewTimer.Tick += async (_, _) => await UpdatePreviewAsync().ConfigureAwait(true);
    }

    public ClientProfile Profile { get; }
    public ObservableCollection<WindowCandidate> WindowCandidates { get; } = [];
    public ObservableCollection<MacroSlotViewModel> MacroSlots { get; }
    public ObservableCollection<ClickSlotViewModel> ClickSlots { get; }
    public BarWatcherViewModel Hp { get; }
    public BarWatcherViewModel Mp { get; }
    public AutoAttackViewModel AutoAttack { get; }
    public PartyHealViewModel PartyHeal { get; }
    public PartyBuffViewModel PartyBuff { get; }
    public CaptchaGuardViewModel CaptchaGuard { get; }
    public ClientAlertViewModel Alerts { get; }

    public ICommand RefreshWindowsCommand { get; }
    public ICommand BindWindowCommand { get; }
    public ICommand PickHwndCommand { get; }
    public ICommand StartStopCommand { get; }
    public ICommand PickHpAreaCommand { get; }
    public ICommand PickMpAreaCommand { get; }
    public ICommand CalibrateHpCommand { get; }
    public ICommand CalibrateMpCommand { get; }
    public ICommand PickTargetNameAreaCommand { get; }
    public ICommand TestTargetOcrCommand { get; }
    public ICommand RunOcrCalibrationCommand { get; }
    public ICommand ShowSelectedAreasCommand { get; }
    public ICommand HideSelectedAreasCommand { get; }
    public ICommand PickClickPointCommand { get; }
    public ICommand AddMacroSlotCommand { get; }
    public ICommand PickCaptchaAreaCommand { get; }
    public ICommand ClearCaptchaAreaCommand { get; }
    public ICommand TestCaptchaGuardCommand { get; }
    public ICommand ContinueAfterGuardCommand { get; }

    public string Name
    {
        get => Profile.Name;
        set { if (Profile.Name != value) { Profile.Name = value; OnPropertyChanged(); OnPropertyChanged(nameof(Header)); } }
    }

    public string GroupName
    {
        get => Profile.GroupName;
        set
        {
            var next = string.IsNullOrWhiteSpace(value) ? "Farm" : value.Trim();
            if (Profile.GroupName != next)
            {
                Profile.GroupName = next;
                OnPropertyChanged();
            }
        }
    }

    public bool IsEnabled
    {
        get => Profile.IsEnabled;
        set
        {
            if (Profile.IsEnabled != value)
            {
                Profile.IsEnabled = value;
                OnPropertyChanged();
                NotifyStateChanged();
                (StartStopCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public ClientPerformanceMode PerformanceMode
    {
        get => Profile.PerformanceMode;
        set
        {
            if (Profile.PerformanceMode != value)
            {
                Profile.PerformanceMode = value;
                _previewTimer.Interval = ResolvePreviewInterval(value, _getUiPerformanceMode());
                OnPropertyChanged();
            }
        }
    }

    public IEnumerable<ClientPerformanceMode> PerformanceModes { get; } = Enum.GetValues<ClientPerformanceMode>();

    public WindowCandidate? SelectedWindow
    {
        get => _selectedWindow;
        set
        {
            if (SetProperty(ref _selectedWindow, value))
            {
                (BindWindowCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetProperty(ref _isRunning, value))
            {
                OnPropertyChanged(nameof(StartStopText));
                OnPropertyChanged(nameof(Header));
                OnPropertyChanged(nameof(StatusBrush));
                NotifyStateChanged();
                (ContinueAfterGuardCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public double LastHpPercent
    {
        get => _lastHpPercent;
        private set
        {
            if (SetProperty(ref _lastHpPercent, value))
            {
                OnPropertyChanged(nameof(IsCritical));
            }
        }
    }

    public double LastMpPercent
    {
        get => _lastMpPercent;
        private set
        {
            if (SetProperty(ref _lastMpPercent, value))
            {
                OnPropertyChanged(nameof(IsCritical));
            }
        }
    }

    public string LastMessage
    {
        get => _lastMessage;
        private set => SetProperty(ref _lastMessage, value);
    }

    public ImageSource? HpPreview
    {
        get => _hpPreview;
        private set => SetProperty(ref _hpPreview, value);
    }

    public ImageSource? MpPreview
    {
        get => _mpPreview;
        private set => SetProperty(ref _mpPreview, value);
    }

    public ImageSource? TargetOcrPreview
    {
        get => _targetOcrPreview;
        private set => SetProperty(ref _targetOcrPreview, value);
    }

    public ImageSource? GuardPreview
    {
        get => _guardPreview;
        private set => SetProperty(ref _guardPreview, value);
    }

    public string HpReadout
    {
        get => _hpReadout;
        private set => SetProperty(ref _hpReadout, value);
    }

    public string MpReadout
    {
        get => _mpReadout;
        private set => SetProperty(ref _mpReadout, value);
    }

    public string TargetOcrReadout
    {
        get => _targetOcrReadout;
        private set => SetProperty(ref _targetOcrReadout, value);
    }

    public string OcrCalibrationSummary
    {
        get => _ocrCalibrationSummary;
        private set => SetProperty(ref _ocrCalibrationSummary, value);
    }

    public string LastInputText
    {
        get => _lastInputText;
        private set => SetProperty(ref _lastInputText, value);
    }

    public string LastInputAtText
    {
        get => _lastInputAtText;
        private set => SetProperty(ref _lastInputAtText, value);
    }

    public string LastLoopText
    {
        get => _lastLoopText;
        private set => SetProperty(ref _lastLoopText, value);
    }

    public string PerformanceBadgeText
    {
        get => _performanceBadgeText;
        private set => SetProperty(ref _performanceBadgeText, value);
    }

    public string LastCaptureText
    {
        get => _lastCaptureText;
        private set => SetProperty(ref _lastCaptureText, value);
    }

    public string LastOcrText
    {
        get => _lastOcrText;
        private set => SetProperty(ref _lastOcrText, value);
    }

    public string TotalInputsText
    {
        get => _totalInputsText;
        private set => SetProperty(ref _totalInputsText, value);
    }

    public string LastTargetSeenText
    {
        get => _lastTargetSeenText;
        private set => SetProperty(ref _lastTargetSeenText, value);
    }

    public string LastErrorText
    {
        get => _lastErrorText;
        private set => SetProperty(ref _lastErrorText, value);
    }

    public string Header => Name;
    public bool ShowStatusDot => true;
    public Brush StatusBrush => IsRunning ? Brushes.LimeGreen : Brushes.IndianRed;
    public string StateText => IsRunning
        ? "Calisiyor"
        : IsEnabled
            ? Profile.Target.HasTarget ? "Hazir" : "Hedef yok"
            : "Pasif";
    public string ClientNumber => $"#{Profile.Index}";
    public string GuardStateText => Profile.Stats.CaptchaDetected ? "Mekanik bekliyor" : "-";
    public string TargetSummary => string.IsNullOrWhiteSpace(Profile.Target.Title)
        ? "-"
        : $"{Profile.Target.Title} ({Profile.Target.ProcessName})";
    public bool IsCritical => (Hp.IsEnabled && LastHpPercent > 0 && LastHpPercent <= Hp.ThresholdPercent)
        || (Mp.IsEnabled && LastMpPercent > 0 && LastMpPercent <= Mp.ThresholdPercent);
    public bool BlinkVisible
    {
        get => _blinkVisible;
        private set => SetProperty(ref _blinkVisible, value);
    }
    public string StartStopText => IsRunning ? "Durdur" : "Başlat";
    public string TargetTitle => string.IsNullOrWhiteSpace(Profile.Target.Title) ? "Hedef seçilmedi" : Profile.Target.Title;
    public string TargetHwnd => Profile.Target.HasTarget ? $"ana 0x{Profile.Target.RootHwnd:X} / görüntü 0x{Profile.Target.RenderHwnd:X}" : "-";
    public string TargetSize => Profile.Target.ClientWidth > 0 ? $"{Profile.Target.ClientWidth} x {Profile.Target.ClientHeight}" : "-";

    public void NotifyProfileOrderChanged()
    {
        OnPropertyChanged(nameof(ClientNumber));
        OnPropertyChanged(nameof(Header));
    }

    public void RefreshWindows()
    {
        WindowCandidates.Clear();
        foreach (var window in _targeting.EnumerateTopLevelWindows())
        {
            WindowCandidates.Add(window);
        }
    }

    public async Task StopAsync()
    {
        await _worker.StopAsync().ConfigureAwait(true);
        await PartyHeal.StopAsync().ConfigureAwait(true);
        await PartyBuff.StopAsync().ConfigureAwait(true);
    }

    public async Task StartAsync()
    {
        if (IsRunning || !IsEnabled || !Profile.Target.HasTarget)
        {
            return;
        }

        Profile.Stats.CaptchaDetected = false;
        Profile.Stats.LastCaptchaText = string.Empty;
        Profile.Stats.CaptchaDetectedAt = null;
        var gate = await _licenseGate.EnsureCanRunAsync("Macro.Start", CancellationToken.None).ConfigureAwait(true);
        if (!gate.Allowed)
        {
            LastMessage = $"Lisans yok: {gate.Reason}";
            _log.Error(Name, LastMessage, new InvalidOperationException(gate.Reason));
            return;
        }

        _worker.Start(Profile, UpdateStats);
        StartPartyModules();
    }

    private void BindSelectedWindow()
    {
        if (SelectedWindow is null)
        {
            return;
        }

        var target = _targeting.ResolveTarget(SelectedWindow.Hwnd);
        Profile.Target.Update(target);
        OnTargetChanged();
    }

    private async Task PickHwndAsync()
    {
        var target = await _hwndPicker.PickTargetAsync().ConfigureAwait(true);
        if (target is null)
        {
            return;
        }

        Profile.Target.Update(target);
        SelectedWindow = null;
        OnTargetChanged();
    }

    private async Task StartStopAsync()
    {
        if (IsRunning)
        {
            await StopAsync().ConfigureAwait(true);
            return;
        }

        await StartAsync().ConfigureAwait(true);
    }

    private void StartPartyModules()
    {
        if (PartyHeal.Settings.IsEnabled)
        {
            PartyHeal.StartCommand.Execute(null);
        }

        if (PartyBuff.Settings.IsEnabled)
        {
            PartyBuff.StartCommand.Execute(null);
        }
    }

    private async Task PickAreaAsync(BarWatcherViewModel bar)
    {
        if (!TryResolveTarget(out var target))
        {
            return;
        }

        var rect = await _selection.PickRectangleAsync(target, bar.Model.Area).ConfigureAwait(true);
        if (rect is { IsEmpty: false } selected)
        {
            bar.SetArea(selected);
            await UpdatePreviewAsync().ConfigureAwait(true);
        }
    }

    private async Task PickTargetNameAreaAsync()
    {
        if (!TryResolveTarget(out var target))
        {
            return;
        }

        var rect = await _selection.PickRectangleAsync(target, AutoAttack.Model.TargetNameArea).ConfigureAwait(true);
        if (rect is { IsEmpty: false } selected)
        {
            AutoAttack.SetTargetNameArea(selected);
            await TestTargetOcrAsync().ConfigureAwait(true);
        }
    }

    private async Task CalibrateBarAsync(BarWatcherViewModel bar)
    {
        if (!TryResolveTarget(out var target))
        {
            return;
        }

        try
        {
            using var frame = _capture.Capture(target);
            var area = bar.Model.Area.Clamp(new ClientSize(frame.Width, frame.Height));
            if (area.IsEmpty)
            {
                return;
            }

            var leftWidth = Math.Clamp(area.Width / 12, 2, 8);
            var rightWidth = Math.Clamp(area.Width / 12, 2, 8);
            var topInset = area.Height > 4 ? 1 : 0;
            var sampleHeight = Math.Max(1, area.Height - (topInset * 2));
            var fullColor = frame.Average(new ClientRect(area.X, area.Y + topInset, leftWidth, sampleHeight));
            var emptyColor = frame.Average(new ClientRect(area.Right - rightWidth, area.Y + topInset, rightWidth, sampleHeight));
            var distance = fullColor.DistanceTo(emptyColor);

            bar.Model.FullColor = fullColor;
            bar.Model.EmptyColor = emptyColor;
            bar.Tolerance = Math.Clamp(distance * 0.45, 28, 96);
            HpReadout = bar == Hp
                ? $"Kalibre: dolu {FormatColor(fullColor)} bos {FormatColor(emptyColor)} tol {bar.Tolerance:F0}"
                : HpReadout;
            MpReadout = bar == Mp
                ? $"Kalibre: dolu {FormatColor(fullColor)} bos {FormatColor(emptyColor)} tol {bar.Tolerance:F0}"
                : MpReadout;
            await UpdatePreviewAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            if (bar == Hp)
            {
                HpReadout = $"Kalibre hatasi: {ex.Message}";
            }
            else
            {
                MpReadout = $"Kalibre hatasi: {ex.Message}";
            }
        }
    }

    private async Task TestTargetOcrAsync()
    {
        if (!TryResolveTarget(out var target))
        {
            return;
        }

        if (!_ocr.IsAvailable)
        {
            TargetOcrReadout = "OCR dil dosyasi yok";
            return;
        }

        try
        {
            using var frame = _capture.Capture(target);
            TargetOcrPreview = ToImageSource(CreateAreaPreview(frame, AutoAttack.Model.TargetNameArea));
            var text = await _ocr.ReadTextAsync(frame, AutoAttack.Model.TargetNameArea, CancellationToken.None).ConfigureAwait(true);
            TargetOcrReadout = string.IsNullOrWhiteSpace(text) ? "Okunamadi" : text;
            OcrCalibrationSummary = $"Mob OCR: {TargetOcrReadout}";
        }
        catch
        {
            TargetOcrReadout = "OCR okunamadi";
            OcrCalibrationSummary = "Mob OCR okunamadi";
        }
    }

    private async Task RunOcrCalibrationAsync()
    {
        if (!TryResolveTarget(out var target))
        {
            return;
        }

        if (!_ocr.IsAvailable)
        {
            OcrCalibrationSummary = "OCR hazir degil";
            return;
        }

        try
        {
            using var frame = _capture.Capture(target);
            TargetOcrPreview = ToImageSource(CreateAreaPreview(frame, AutoAttack.Model.TargetNameArea));
            GuardPreview = CaptchaGuard.Model.Area.IsEmpty
                ? null
                : ToImageSource(CreateAreaPreview(frame, CaptchaGuard.Model.Area));

            var targetText = await _ocr.ReadTextAsync(frame, AutoAttack.Model.TargetNameArea, CancellationToken.None).ConfigureAwait(true);
            TargetOcrReadout = string.IsNullOrWhiteSpace(targetText) ? "Mob OCR okunamadi" : targetText;

            var guardDetection = await CaptchaGuardDetector.DetectAsync(_ocr, frame, CaptchaGuard.Model, CancellationToken.None).ConfigureAwait(true);
            var guardText = guardDetection.IsDetected
                ? $"Mekanik sinyal: {FormatGuardReadout(guardDetection.Text, guardDetection.MatchedSignal)}"
                : string.IsNullOrWhiteSpace(guardDetection.Text)
                    ? "Mekanik OCR okunamadi"
                    : $"Mekanik sinyal yok: {FormatGuardReadout(guardDetection.Text, string.Empty)}";
            CaptchaGuard.SetResult(guardText);
            OcrCalibrationSummary = $"Mob: {TargetOcrReadout} | {guardText}";
        }
        catch (Exception ex)
        {
            OcrCalibrationSummary = $"Kalibrasyon hatasi: {ex.Message}";
        }
    }

    private async Task PickCaptchaAreaAsync()
    {
        if (!TryResolveTarget(out var target))
        {
            return;
        }

        var rect = await _selection.PickRectangleAsync(target, CaptchaGuard.Model.Area).ConfigureAwait(true);
        if (rect is { IsEmpty: false } selected)
        {
            CaptchaGuard.SetArea(selected);
            await TestCaptchaGuardAsync().ConfigureAwait(true);
        }
    }

    private async Task TestCaptchaGuardAsync()
    {
        if (!TryResolveTarget(out var target))
        {
            return;
        }

        if (!_ocr.IsAvailable)
        {
            CaptchaGuard.SetResult("OCR hazir degil");
            return;
        }

        try
        {
            using var frame = _capture.Capture(target);
            GuardPreview = CaptchaGuard.Model.Area.IsEmpty
                ? null
                : ToImageSource(CreateAreaPreview(frame, CaptchaGuard.Model.Area));
            var detection = await CaptchaGuardDetector.DetectAsync(_ocr, frame, CaptchaGuard.Model, CancellationToken.None).ConfigureAwait(true);
            if (detection.IsDetected)
            {
                var readout = FormatGuardReadout(detection.Text, detection.MatchedSignal);
                CaptchaGuard.SetResult(detection.IsMathLike
                    ? $"Mekanik sinyali bulundu: {readout} (matematikli)"
                    : $"Mekanik sinyali bulundu: {readout}");
                return;
            }

            CaptchaGuard.SetResult(string.IsNullOrWhiteSpace(detection.Text)
                ? "Metin okunamadi"
                : $"Okundu, sinyal yok: {FormatGuardReadout(detection.Text, string.Empty)}");
        }
        catch (Exception ex)
        {
            CaptchaGuard.SetResult($"Test hatasi: {ex.Message}");
        }
    }

    private async Task PickClickPointAsync(object? parameter)
    {
        if (parameter is not ClickSlotViewModel slot || !TryResolveTarget(out var target))
        {
            return;
        }

        var point = await _selection.PickPointAsync(target).ConfigureAwait(true);
        if (point is { } selected)
        {
            slot.SetPoint(selected);
        }
    }

    private bool TryResolveTarget(out WindowTarget target)
    {
        if (_targeting.TryGetTargetFromSnapshot(Profile.Target, out target))
        {
            Profile.Target.Update(target);
            OnTargetChanged();
            return true;
        }

        MessageBox.Show("Önce geçerli bir emülatör penceresi seç.", "BabeMacro", MessageBoxButton.OK, MessageBoxImage.Information);
        return false;
    }

    private void ShowSelectedAreas()
    {
        if (_selectedAreasWindow is { IsVisible: true } visibleWindow)
        {
            visibleWindow.Activate();
            return;
        }

        if (!TryResolveTarget(out var target))
        {
            return;
        }

        var areas = BuildSelectedAreaItems().ToList();
        if (areas.Count == 0)
        {
            MessageBox.Show("Gosterilecek secili alan yok.", "BabeMacro", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var window = new SelectedAreasOverlayWindow(target, areas)
        {
            Owner = Application.Current?.MainWindow,
            ShowActivated = true
        };
        window.SaveRequested += (_, results) => SaveSelectedAreas(results, target);
        window.Closed += (_, _) =>
        {
            _selectedAreasWindow = null;
            RaiseSelectedAreasCommandStates();
        };

        _selectedAreasWindow = window;
        RaiseSelectedAreasCommandStates();
        window.Show();
        window.Activate();
    }

    private void HideSelectedAreas()
    {
        _selectedAreasWindow?.Close();
    }

    private IEnumerable<SelectedAreaOverlayItem> BuildSelectedAreaItems()
    {
        if (!Hp.Model.Area.IsEmpty)
        {
            yield return new SelectedAreaOverlayItem("hp", "HP", Hp.Model.Area);
        }

        if (!Mp.Model.Area.IsEmpty)
        {
            yield return new SelectedAreaOverlayItem("mp", "MP", Mp.Model.Area);
        }

        if (!AutoAttack.Model.TargetNameArea.IsEmpty)
        {
            yield return new SelectedAreaOverlayItem("target-ocr", "Mob Kisit", AutoAttack.Model.TargetNameArea);
        }

        if (!CaptchaGuard.Model.Area.IsEmpty)
        {
            yield return new SelectedAreaOverlayItem("captcha-guard", "Mekanik", CaptchaGuard.Model.Area);
        }

        foreach (var member in PartyHeal.Members.Where(member => !member.Model.Area.IsEmpty))
        {
            yield return new SelectedAreaOverlayItem($"party-heal:{member.Index}", $"Parti Heal {member.Index}", member.Model.Area);
        }
    }

    private void SaveSelectedAreas(IReadOnlyList<SelectedAreaOverlayResult> results, WindowTarget target)
    {
        using var frame = results.Any(result => result.Id.StartsWith("party-heal:", StringComparison.Ordinal))
            ? _capture.Capture(target)
            : null;

        foreach (var result in results)
        {
            switch (result.Id)
            {
                case "hp":
                    Hp.SetArea(result.Area);
                    break;
                case "mp":
                    Mp.SetArea(result.Area);
                    break;
                case "target-ocr":
                    AutoAttack.SetTargetNameArea(result.Area);
                    break;
                case "captcha-guard":
                    CaptchaGuard.SetArea(result.Area);
                    break;
                default:
                    SavePartyHealArea(result, frame);
                    break;
            }
        }

        _ = UpdatePreviewAsync();
    }

    private void SavePartyHealArea(SelectedAreaOverlayResult result, CapturedFrame? frame)
    {
        const string prefix = "party-heal:";
        if (!result.Id.StartsWith(prefix, StringComparison.Ordinal)
            || !int.TryParse(result.Id[prefix.Length..], out var index))
        {
            return;
        }

        var member = PartyHeal.Members.FirstOrDefault(item => item.Index == index);
        if (member is null)
        {
            return;
        }

        member.SetArea(result.Area);
        if (frame is null)
        {
            return;
        }

        try
        {
            member.SetReferenceColor(BarReadHelper.SampleLeadingColor(frame, result.Area));
        }
        catch (Exception ex)
        {
            _log.Error("Parti Heal", "Alan rengi okunamadi", ex);
        }
    }

    private void RaiseSelectedAreasCommandStates()
    {
        (ShowSelectedAreasCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (HideSelectedAreasCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }

    private void AddMacroSlot()
    {
        var nextOrder = Profile.MacroSlots.Count == 0 ? 1 : Profile.MacroSlots.Max(s => s.Order) + 1;
        var slot = MacroSlotSettings.CreateDefault(nextOrder);
        Profile.MacroSlots.Add(slot);
        MacroSlots.Add(new MacroSlotViewModel(slot));
    }

    private void UpdateStats(ClientRuntimeStats stats)
    {
        var dispatcher = Application.Current.Dispatcher;
        if (!dispatcher.CheckAccess())
        {
            if (_statsUpdateQueued)
            {
                return;
            }

            _statsUpdateQueued = true;
            dispatcher.InvokeAsync(() =>
            {
                _statsUpdateQueued = false;
                UpdateStats(Profile.Stats);
            }, DispatcherPriority.Background);
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var isImportant = stats.IsRunning != IsRunning
            || stats.CaptchaDetected
            || !string.IsNullOrWhiteSpace(stats.LastError);
        if (!isImportant && now - _lastUiStatsUpdateAt < ResolveStatsUiInterval(Profile.PerformanceMode, _getUiPerformanceMode()))
        {
            return;
        }

        _lastUiStatsUpdateAt = now;
        var wasCritical = IsCritical;
        var wasCaptchaDetected = _lastDisplayedCaptchaDetected;
        IsRunning = stats.IsRunning;
        LastHpPercent = stats.LastHpPercent;
        LastMpPercent = stats.LastMpPercent;
        LastMessage = stats.LastMessage;
        ApplyRuntimeStats(stats);
        if (!string.IsNullOrWhiteSpace(stats.LastTargetName))
        {
            TargetOcrReadout = stats.LastTargetName;
        }

        if (stats.CaptchaDetected)
        {
            CaptchaGuard.SetResult(string.IsNullOrWhiteSpace(stats.LastCaptchaText)
                ? "Mekanik algilandi"
                : $"Mekanik algilandi: {stats.LastCaptchaText}");
            _ = StopPartyModulesForCaptchaAsync();
        }

        TryPlayAlerts(stats);
        (ContinueAfterGuardCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        if (IsCritical)
        {
            BlinkVisible = !BlinkVisible;
        }
        else
        {
            BlinkVisible = true;
        }

        if (wasCritical != IsCritical)
        {
            OnPropertyChanged(nameof(IsCritical));
        }

        _lastDisplayedCaptchaDetected = stats.CaptchaDetected;
        if (wasCaptchaDetected != stats.CaptchaDetected)
        {
            OnPropertyChanged(nameof(GuardStateText));
        }

        if (isImportant)
        {
            NotifyStateChanged();
        }
    }

    private void ApplyRuntimeStats(ClientRuntimeStats stats)
    {
        LastInputText = string.IsNullOrWhiteSpace(stats.LastInputText) ? "-" : stats.LastInputText;
        LastInputAtText = stats.LastInputAt == default
            ? "-"
            : stats.LastInputAt.ToLocalTime().ToString("HH:mm:ss");
        LastLoopText = stats.LastLoopMs <= 0 ? "-" : $"{stats.LastLoopMs} ms";
        PerformanceBadgeText = stats.LastLoopMs switch
        {
            <= 0 => "Perf -",
            >= 160 => "Yuksek",
            >= 100 => "Orta",
            _ => "Iyi"
        };
        LastCaptureText = stats.LastCaptureMs <= 0 ? "-" : $"{stats.LastCaptureMs} ms";
        LastOcrText = stats.LastOcrMs <= 0 ? "-" : $"{stats.LastOcrMs} ms";
        TotalInputsText = stats.TotalInputsSent.ToString();
        LastTargetSeenText = stats.LastTargetSeenAt == default
            ? "-"
            : stats.LastTargetSeenAt.ToLocalTime().ToString("HH:mm:ss");
        LastErrorText = string.IsNullOrWhiteSpace(stats.LastError) ? "-" : stats.LastError;
    }

    private async Task ContinueAfterGuardAsync()
    {
        Profile.Stats.CaptchaDetected = false;
        Profile.Stats.LastCaptchaText = string.Empty;
        Profile.Stats.CaptchaDetectedAt = null;
        CaptchaGuard.SetResult("Devam ediyor");
        OnPropertyChanged(nameof(GuardStateText));
        await StartAsync().ConfigureAwait(true);
    }

    private async Task StopPartyModulesForCaptchaAsync()
    {
        await PartyHeal.StopAsync().ConfigureAwait(true);
        await PartyBuff.StopAsync().ConfigureAwait(true);
    }

    private async Task UpdatePreviewAsync()
    {
        if (!_isPreviewActive)
        {
            return;
        }

        if (_previewUpdating)
        {
            return;
        }

        if (!_targeting.TryGetTargetFromSnapshot(Profile.Target, out var target))
        {
            HpPreview = null;
            MpPreview = null;
            TargetOcrPreview = null;
            GuardPreview = null;
            HpReadout = "-";
            MpReadout = "-";
            return;
        }

        _previewUpdating = true;
        try
        {
            var hpArea = Hp.Model.Area;
            var mpArea = Mp.Model.Area;
            var targetOcrArea = AutoAttack.Model.TargetNameArea;
            var guardArea = CaptchaGuard.Model.Area;
            var hpSettings = Hp.Model;
            var mpSettings = Mp.Model;
            var preview = await Task.Run(() =>
            {
                using var frame = _capture.Capture(target);
                return new
                {
                    Hp = CreatePreview(frame, hpArea, hpSettings.ThresholdPercent),
                    Mp = CreatePreview(frame, mpArea, mpSettings.ThresholdPercent),
                    TargetOcr = CreateAreaPreview(frame, targetOcrArea),
                    Guard = guardArea.IsEmpty ? null : CreateAreaPreview(frame, guardArea),
                    HpPercent = EstimatePercent(frame, hpSettings),
                    MpPercent = EstimatePercent(frame, mpSettings),
                    HpReadout = CreateReadout(frame, hpSettings),
                    MpReadout = CreateReadout(frame, mpSettings)
                };
            }).ConfigureAwait(true);

            HpPreview = ToImageSource(preview.Hp);
            MpPreview = ToImageSource(preview.Mp);
            TargetOcrPreview = ToImageSource(preview.TargetOcr);
            GuardPreview = preview.Guard is null ? null : ToImageSource(preview.Guard);
            LastHpPercent = preview.HpPercent;
            LastMpPercent = preview.MpPercent;
            HpReadout = preview.HpReadout;
            MpReadout = preview.MpReadout;
        }
        catch
        {
            HpPreview = null;
            MpPreview = null;
            TargetOcrPreview = null;
            GuardPreview = null;
            HpReadout = "Görüntü okunamadı";
            MpReadout = "Görüntü okunamadı";
        }
        finally
        {
            _previewUpdating = false;
        }
    }

    private static BarPreview CreatePreview(CapturedFrame frame, ClientRect area, int thresholdPercent)
    {
        var rect = area.Clamp(new ClientSize(frame.Width, frame.Height));
        var stride = rect.Width * 4;
        var pixels = new byte[stride * rect.Height];

        for (var y = 0; y < rect.Height; y++)
        {
            var sourceOffset = ((rect.Y + y) * frame.Stride) + rect.X * 4;
            var targetOffset = y * stride;
            frame.Pixels.Slice(sourceOffset, stride).CopyTo(pixels.AsSpan(targetOffset, stride));
        }

        var thresholdX = (int)Math.Round((rect.Width - 1) * Math.Clamp(thresholdPercent, 1, 99) / 100.0);
        for (var y = 0; y < rect.Height; y++)
        {
            var offset = (y * stride) + (thresholdX * 4);
            pixels[offset] = 0;
            pixels[offset + 1] = 230;
            pixels[offset + 2] = 255;
        }

        return new BarPreview(rect.Width, rect.Height, stride, pixels);
    }

    private static BarPreview CreateAreaPreview(CapturedFrame frame, ClientRect area)
    {
        var rect = area.Clamp(new ClientSize(frame.Width, frame.Height));
        if (rect.IsEmpty)
        {
            return new BarPreview(1, 1, 4, [0, 0, 0, 255]);
        }

        var stride = rect.Width * 4;
        var pixels = new byte[stride * rect.Height];
        for (var y = 0; y < rect.Height; y++)
        {
            var sourceOffset = ((rect.Y + y) * frame.Stride) + rect.X * 4;
            var targetOffset = y * stride;
            frame.Pixels.Slice(sourceOffset, stride).CopyTo(pixels.AsSpan(targetOffset, stride));
        }

        return new BarPreview(rect.Width, rect.Height, stride, pixels);
    }

    private static double EstimatePercent(CapturedFrame frame, BarWatcherSettings settings)
    {
        var area = settings.Area.Clamp(new ClientSize(frame.Width, frame.Height));
        return EstimateFillPercent(frame, settings, area);
    }

    private static double EstimateFillPercent(CapturedFrame frame, BarWatcherSettings settings, ClientRect area)
    {
        var dominantPercent = frame.EstimateFillPercentByDominantColor(area, settings.FullColor, settings.Tolerance);
        if (dominantPercent is > 0 and < 100)
        {
            return dominantPercent;
        }

        var leadingPercent = frame.EstimateFillPercentFromLeadingColor(area, settings.Tolerance);
        if (leadingPercent is > 0 and < 100)
        {
            return leadingPercent;
        }

        var configuredPercent = frame.EstimateFillPercent(area, settings.FullColor, settings.EmptyColor, settings.Tolerance);
        if (configuredPercent is > 0 and < 100)
        {
            return configuredPercent;
        }

        return frame.EstimateFillPercentFromEdges(area);
    }

    private static ImageSource ToImageSource(BarPreview preview)
    {
        var bitmap = BitmapSource.Create(
            preview.Width,
            preview.Height,
            96,
            96,
            PixelFormats.Bgr32,
            null,
            preview.Pixels,
            preview.Stride);
        bitmap.Freeze();
        return bitmap;
    }

    private static string CreateReadout(CapturedFrame frame, BarWatcherSettings settings)
    {
        var area = settings.Area.Clamp(new ClientSize(frame.Width, frame.Height));
        var edgeWidth = Math.Clamp(area.Width / 16, 1, 5);
        var thresholdOffset = (int)Math.Round((area.Width - 1) * Math.Clamp(settings.ThresholdPercent, 1, 99) / 100.0);
        var thresholdX = area.X + thresholdOffset;
        var left = frame.Average(new ClientRect(area.X, area.Y, edgeWidth, area.Height));
        var threshold = frame.Average(new ClientRect(thresholdX, area.Y, 1, area.Height));
        var right = frame.Average(new ClientRect(area.Right - edgeWidth, area.Y, edgeWidth, area.Height));

        return $"Alan {area.X},{area.Y} {area.Width}x{area.Height} | Sol {FormatColor(left)} | Eşik {settings.ThresholdPercent}% {FormatColor(threshold)} | Sağ {FormatColor(right)}";
    }

    private static string FormatColor(RgbColor color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private static string FormatGuardReadout(string text, string signal)
    {
        var compactText = string.Join(" ", (text ?? string.Empty)
            .Split([' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        if (compactText.Length > 72)
        {
            compactText = compactText[..72] + "...";
        }

        if (string.IsNullOrWhiteSpace(signal))
        {
            return string.IsNullOrWhiteSpace(compactText) ? "-" : compactText;
        }

        return string.IsNullOrWhiteSpace(compactText)
            ? signal
            : $"{signal}: {compactText}";
    }

    private void OnTargetChanged()
    {
        OnPropertyChanged(nameof(TargetTitle));
        OnPropertyChanged(nameof(TargetHwnd));
        OnPropertyChanged(nameof(TargetSize));
        OnPropertyChanged(nameof(TargetSummary));
        NotifyStateChanged();
        PartyHeal.NotifyTargetChanged();
        PartyBuff.NotifyTargetChanged();
        (StartStopCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        RaiseSelectedAreasCommandStates();
    }

    private void NotifyStateChanged()
    {
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(GuardStateText));
    }

    public void SetPreviewActive(bool isActive)
    {
        if (_isPreviewActive == isActive)
        {
            return;
        }

        _isPreviewActive = isActive;
        if (isActive)
        {
            _previewTimer.Start();
            _ = UpdatePreviewAsync();
            return;
        }

        _previewTimer.Stop();
    }

    public void RefreshFromProfile()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(GroupName));
        OnPropertyChanged(nameof(IsEnabled));
        OnPropertyChanged(nameof(PerformanceMode));
        _previewTimer.Interval = ResolvePreviewInterval(Profile.PerformanceMode, _getUiPerformanceMode());
        Hp.OnPropertyChangedFromOwner();
        Mp.OnPropertyChangedFromOwner();
        AutoAttack.RefreshFromModel();
        PartyHeal.RefreshFromModel();
        PartyBuff.RefreshFromModel();
        CaptchaGuard.RefreshFromModel();
        Alerts.RefreshFromModel();

        MacroSlots.Clear();
        foreach (var slot in Profile.MacroSlots.Select(s => new MacroSlotViewModel(s)))
        {
            MacroSlots.Add(slot);
        }

        ClickSlots.Clear();
        foreach (var slot in Profile.ClickSlots.Select(s => new ClickSlotViewModel(s)))
        {
            ClickSlots.Add(slot);
        }
    }

    public void RefreshUiPerformanceMode()
    {
        _previewTimer.Interval = ResolvePreviewInterval(Profile.PerformanceMode, _getUiPerformanceMode());
    }

    private static TimeSpan ResolvePreviewInterval(ClientPerformanceMode mode, UiPerformanceMode uiMode)
    {
        var baseInterval = mode switch
        {
            ClientPerformanceMode.HizliTepki => TimeSpan.FromMilliseconds(360),
            ClientPerformanceMode.DusukYuk => TimeSpan.FromMilliseconds(1200),
            _ => TimeSpan.FromMilliseconds(650)
        };

        return uiMode switch
        {
            UiPerformanceMode.Akici => TimeSpan.FromMilliseconds(Math.Max(baseInterval.TotalMilliseconds, 1400)),
            UiPerformanceMode.DetayliIzleme => TimeSpan.FromMilliseconds(Math.Max(220, baseInterval.TotalMilliseconds * 0.72)),
            _ => baseInterval
        };
    }

    private static TimeSpan ResolveStatsUiInterval(ClientPerformanceMode mode, UiPerformanceMode uiMode)
    {
        var baseInterval = mode switch
        {
            ClientPerformanceMode.HizliTepki => TimeSpan.FromMilliseconds(160),
            ClientPerformanceMode.DusukYuk => TimeSpan.FromMilliseconds(360),
            _ => TimeSpan.FromMilliseconds(240)
        };

        return uiMode switch
        {
            UiPerformanceMode.Akici => TimeSpan.FromMilliseconds(Math.Max(baseInterval.TotalMilliseconds, 650)),
            UiPerformanceMode.DetayliIzleme => TimeSpan.FromMilliseconds(Math.Max(90, baseInterval.TotalMilliseconds * 0.65)),
            _ => baseInterval
        };
    }

    private void TryPlayAlerts(ClientRuntimeStats stats)
    {
        if (stats.CaptchaDetected && Alerts.Model.BeepOnGuard)
        {
            var marker = stats.CaptchaDetectedAt ?? DateTimeOffset.UtcNow;
            if (_lastGuardAlertAt != marker)
            {
                _lastGuardAlertAt = marker;
                PlayAlertSound();
                _log.Warn(Name, "Mekanik Guard alarmi caldi");
            }
        }

        if (!Alerts.Model.BeepOnCriticalHp || !Hp.IsEnabled)
        {
            return;
        }

        if (stats.LastHpPercent <= 0 || stats.LastHpPercent > Alerts.Model.CriticalHpPercent)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        if (now - _lastCriticalHpAlertAt < TimeSpan.FromMilliseconds(Alerts.Model.RepeatIntervalMs))
        {
            return;
        }

        _lastCriticalHpAlertAt = now;
        PlayAlertSound();
        _log.Warn(Name, $"Kritik HP alarmi: {stats.LastHpPercent:F0}%");
    }

    private static void PlayAlertSound()
    {
        try
        {
            SystemSounds.Exclamation.Play();
        }
        catch
        {
        }
    }

    private sealed record BarPreview(int Width, int Height, int Stride, byte[] Pixels);
}
