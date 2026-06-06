using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Rom.Core.Models;
using Rom.Core.Services;
using Rom.UI.Services;

namespace Rom.UI.ViewModels;

public sealed class ClientViewModel : ObservableObject
{
    private readonly IWindowTargetingService _targeting;
    private readonly IInputRouter _inputRouter;
    private readonly ISelectionOverlayService _selection;
    private readonly IWindowHandlePickerService _hwndPicker;
    private readonly IWindowCaptureService _capture;
    private readonly ITextOcrService _ocr;
    private readonly DispatcherTimer _previewTimer;
    private readonly ClientAutomationWorker _worker;
    private WindowCandidate? _selectedWindow;
    private bool _isRunning;
    private bool _isPreviewActive;
    private bool _previewUpdating;
    private double _lastHpPercent;
    private double _lastMpPercent;
    private string _lastMessage = "Boşta";
    private string _hpReadout = "-";
    private string _mpReadout = "-";
    private string _targetOcrReadout = "-";
    private ImageSource? _hpPreview;
    private ImageSource? _mpPreview;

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
        ILogSink log)
    {
        Profile = profile;
        _targeting = targeting;
        _inputRouter = inputRouter;
        _selection = selection;
        _hwndPicker = hwndPicker;
        _capture = capture;
        _ocr = ocr;
        _worker = new ClientAutomationWorker(targeting, capture, ocr, input, log);

        Hp = new BarWatcherViewModel(profile.Hp);
        Mp = new BarWatcherViewModel(profile.Mp);
        AutoAttack = new AutoAttackViewModel(profile.AutoAttack);
        PartyHeal = new PartyHealViewModel(profile.PartyHeal, targeting, capture, selection, new PartyHealService(targeting, capture, inputRouter, inputQueue, log), log);
        PartyBuff = new PartyBuffViewModel(profile.PartyBuff, new PartyBuffService(targeting, inputRouter, inputQueue, log), log);
        MacroSlots = new ObservableCollection<MacroSlotViewModel>(profile.MacroSlots.Select(s => new MacroSlotViewModel(s)));
        ClickSlots = new ObservableCollection<ClickSlotViewModel>(profile.ClickSlots.Select(s => new ClickSlotViewModel(s)));

        RefreshWindowsCommand = new RelayCommand(RefreshWindows);
        BindWindowCommand = new RelayCommand(BindSelectedWindow, () => SelectedWindow is not null);
        PickHwndCommand = new AsyncRelayCommand(PickHwndAsync);
        StartStopCommand = new AsyncRelayCommand(StartStopAsync, () => Profile.Target.HasTarget);
        PickHpAreaCommand = new AsyncRelayCommand(() => PickAreaAsync(Hp));
        PickMpAreaCommand = new AsyncRelayCommand(() => PickAreaAsync(Mp));
        PickTargetNameAreaCommand = new AsyncRelayCommand(PickTargetNameAreaAsync);
        TestTargetOcrCommand = new AsyncRelayCommand(TestTargetOcrAsync);
        PickClickPointCommand = new AsyncRelayCommand(PickClickPointAsync, p => p is ClickSlotViewModel);
        AddMacroSlotCommand = new RelayCommand(AddMacroSlot);

        LastHpPercent = profile.Stats.LastHpPercent;
        LastMpPercent = profile.Stats.LastMpPercent;
        LastMessage = profile.Stats.LastMessage;

        _previewTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(400)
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

    public ICommand RefreshWindowsCommand { get; }
    public ICommand BindWindowCommand { get; }
    public ICommand PickHwndCommand { get; }
    public ICommand StartStopCommand { get; }
    public ICommand PickHpAreaCommand { get; }
    public ICommand PickMpAreaCommand { get; }
    public ICommand PickTargetNameAreaCommand { get; }
    public ICommand TestTargetOcrCommand { get; }
    public ICommand PickClickPointCommand { get; }
    public ICommand AddMacroSlotCommand { get; }

    public string Name
    {
        get => Profile.Name;
        set { if (Profile.Name != value) { Profile.Name = value; OnPropertyChanged(); OnPropertyChanged(nameof(Header)); } }
    }

    public bool IsEnabled
    {
        get => Profile.IsEnabled;
        set { if (Profile.IsEnabled != value) { Profile.IsEnabled = value; OnPropertyChanged(); } }
    }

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
            }
        }
    }

    public double LastHpPercent
    {
        get => _lastHpPercent;
        private set => SetProperty(ref _lastHpPercent, value);
    }

    public double LastMpPercent
    {
        get => _lastMpPercent;
        private set => SetProperty(ref _lastMpPercent, value);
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

    public string Header => Name;
    public bool ShowStatusDot => true;
    public Brush StatusBrush => IsRunning ? Brushes.LimeGreen : Brushes.IndianRed;
    public string StartStopText => IsRunning ? "Durdur" : "Başlat";
    public string TargetTitle => string.IsNullOrWhiteSpace(Profile.Target.Title) ? "Hedef seçilmedi" : Profile.Target.Title;
    public string TargetHwnd => Profile.Target.HasTarget ? $"ana 0x{Profile.Target.RootHwnd:X} / görüntü 0x{Profile.Target.RenderHwnd:X}" : "-";
    public string TargetSize => Profile.Target.ClientWidth > 0 ? $"{Profile.Target.ClientWidth} x {Profile.Target.ClientHeight}" : "-";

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
        await _worker.StopAsync().ConfigureAwait(false);
        await PartyHeal.StopAsync().ConfigureAwait(false);
        await PartyBuff.StopAsync().ConfigureAwait(false);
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
            await StopAsync().ConfigureAwait(false);
            return;
        }

        Profile.IsEnabled = true;
        IsEnabled = true;
        _worker.Start(Profile, UpdateStats);
        StartPartyModules();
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
            var text = await _ocr.ReadTextAsync(frame, AutoAttack.Model.TargetNameArea, CancellationToken.None).ConfigureAwait(true);
            TargetOcrReadout = string.IsNullOrWhiteSpace(text) ? "Okunamadi" : text;
        }
        catch
        {
            TargetOcrReadout = "OCR okunamadi";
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

        MessageBox.Show("Önce geçerli bir emülatör penceresi seç.", "ROM", MessageBoxButton.OK, MessageBoxImage.Information);
        return false;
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
            dispatcher.Invoke(() => UpdateStats(stats));
            return;
        }

        IsRunning = stats.IsRunning;
        LastHpPercent = stats.LastHpPercent;
        LastMpPercent = stats.LastMpPercent;
        LastMessage = stats.LastMessage;
        if (!string.IsNullOrWhiteSpace(stats.LastTargetName))
        {
            TargetOcrReadout = stats.LastTargetName;
        }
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
            HpReadout = "-";
            MpReadout = "-";
            return;
        }

        _previewUpdating = true;
        try
        {
            var hpArea = Hp.Model.Area;
            var mpArea = Mp.Model.Area;
            var hpSettings = Hp.Model;
            var mpSettings = Mp.Model;
            var preview = await Task.Run(() =>
            {
                using var frame = _capture.Capture(target);
                return new
                {
                    Hp = CreatePreview(frame, hpArea, hpSettings.ThresholdPercent),
                    Mp = CreatePreview(frame, mpArea, mpSettings.ThresholdPercent),
                    HpPercent = EstimatePercent(frame, hpSettings),
                    MpPercent = EstimatePercent(frame, mpSettings),
                    HpReadout = CreateReadout(frame, hpSettings),
                    MpReadout = CreateReadout(frame, mpSettings)
                };
            }).ConfigureAwait(true);

            HpPreview = ToImageSource(preview.Hp);
            MpPreview = ToImageSource(preview.Mp);
            LastHpPercent = preview.HpPercent;
            LastMpPercent = preview.MpPercent;
            HpReadout = preview.HpReadout;
            MpReadout = preview.MpReadout;
        }
        catch
        {
            HpPreview = null;
            MpPreview = null;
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

    private void OnTargetChanged()
    {
        OnPropertyChanged(nameof(TargetTitle));
        OnPropertyChanged(nameof(TargetHwnd));
        OnPropertyChanged(nameof(TargetSize));
        PartyHeal.NotifyTargetChanged();
        PartyBuff.NotifyTargetChanged();
        (StartStopCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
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

    private sealed record BarPreview(int Width, int Height, int Stride, byte[] Pixels);
}
