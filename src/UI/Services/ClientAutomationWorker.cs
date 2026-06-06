using Rom.Core.Models;
using Rom.Core.Services;
using Rom.Core.Automation;

namespace Rom.UI.Services;

public sealed class ClientAutomationWorker
{
    private readonly IWindowTargetingService _targeting;
    private readonly IWindowCaptureService _capture;
    private readonly ITextOcrService _ocr;
    private readonly IInputSender _input;
    private readonly ILogSink _log;
    private CancellationTokenSource? _cts;
    private Task? _loop;
    private readonly IntentResolver _intentResolver = new();

    public ClientAutomationWorker(
        IWindowTargetingService targeting,
        IWindowCaptureService capture,
        ITextOcrService ocr,
        IInputSender input,
        ILogSink log)
    {
        _targeting = targeting;
        _capture = capture;
        _ocr = ocr;
        _input = input;
        _log = log;
    }

    public bool IsRunning => _loop is { IsCompleted: false };

    public void Start(ClientProfile profile, Action<ClientRuntimeStats> onStats)
    {
        if (IsRunning)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _loop = Task.Run(() => RunAsync(profile, onStats, _cts.Token));
    }

    public async Task StopAsync()
    {
        if (_cts is null)
        {
            return;
        }

        _cts.Cancel();
        try
        {
            if (_loop is not null)
            {
                await _loop.ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            _cts.Dispose();
            _cts = null;
        }
    }

    private async Task RunAsync(ClientProfile profile, Action<ClientRuntimeStats> onStats, CancellationToken cancellationToken)
    {
        var macroScheduler = new MacroScheduler();
        var clickScheduler = new MacroScheduler();
        var cooldowns = new CooldownManager();
        var selfSustain = new SelfSustainPolicy(cooldowns);
        var autoAttack = new AutoAttackPolicy(cooldowns);
        var targetAcquireScheduler = new MacroScheduler();
        var targetOcrScheduler = new MacroScheduler();

        var stats = profile.Stats;
        stats.IsRunning = true;
        stats.LastMessage = "Çalışıyor";
        onStats(stats);

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                if (!_targeting.TryGetTargetFromSnapshot(profile.Target, out var target))
                {
                    stats.LastMessage = "Hedef pencere bulunamadı";
                    onStats(stats);
                    await Task.Delay(500, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                var now = DateTimeOffset.UtcNow;
                var highPriorityAction = await RunBarsAsync(profile, target, stats, selfSustain, now, cancellationToken).ConfigureAwait(false);
                if (!highPriorityAction)
                {
                    await RunAutoAttackAsync(target, profile.AutoAttack, autoAttack, targetAcquireScheduler, targetOcrScheduler, stats, now, cancellationToken).ConfigureAwait(false);
                    await RunMacrosAsync(target, profile.MacroSlots, macroScheduler, now, cancellationToken).ConfigureAwait(false);
                    await RunClicksAsync(target, profile.ClickSlots, clickScheduler, now, cancellationToken).ConfigureAwait(false);
                }

                onStats(stats);
                await Task.Delay(30, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            stats.LastMessage = ex.Message;
            _log.Error(profile.Name, "Otomasyon döngüsü başarısız oldu", ex);
            onStats(stats);
        }
        finally
        {
            stats.IsRunning = false;
            stats.LastMessage = "Durduruldu";
            onStats(stats);
        }
    }

    private async Task<bool> RunBarsAsync(
        ClientProfile profile,
        WindowTarget target,
        ClientRuntimeStats stats,
        SelfSustainPolicy selfSustain,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (!profile.Hp.IsEnabled && !profile.Mp.IsEnabled)
        {
            return false;
        }

        using var frame = _capture.Capture(target);
        var hpAction = await EvaluateBarAsync(target, profile.Hp, selfSustain, frame, now, percent => stats.LastHpPercent = percent, stats, cancellationToken)
            .ConfigureAwait(false);
        var mpAction = await EvaluateBarAsync(target, profile.Mp, selfSustain, frame, now, percent => stats.LastMpPercent = percent, stats, cancellationToken)
            .ConfigureAwait(false);
        return hpAction || mpAction;
    }

    private async Task<bool> EvaluateBarAsync(
        WindowTarget target,
        BarWatcherSettings settings,
        SelfSustainPolicy selfSustain,
        CapturedFrame frame,
        DateTimeOffset now,
        Action<double> setPercent,
        ClientRuntimeStats stats,
        CancellationToken cancellationToken)
    {
        if (!settings.IsEnabled)
        {
            return false;
        }

        var area = settings.Area.Clamp(new ClientSize(frame.Width, frame.Height));
        var sample = ReadBar(frame, settings, area);
        setPercent(sample.Percent);
        stats.LastSampleColor = frame.Average(area);

        var intent = selfSustain.Evaluate(settings, (int)Math.Round(sample.Percent), sample.ShouldTrigger, sample.IsRecovered, now);
        intent = _intentResolver.Resolve([intent], now, hasCastLock: false);
        if (intent.Type != ActionIntentType.None)
        {
            await _input.SendKeyAsync(target, intent.Key, InputActionPriority.High, cancellationToken).ConfigureAwait(false);
            selfSustain.MarkExecuted(intent, now);
            _intentResolver.MarkExecuted(intent, now);
            stats.LastInputAt = now;
            stats.LastMessage = $"{intent.Reason} -> {intent.Key}";
            return true;
        }

        return false;
    }

    private async Task RunAutoAttackAsync(
        WindowTarget target,
        AutoAttackSettings settings,
        AutoAttackPolicy policy,
        MacroScheduler targetAcquireScheduler,
        MacroScheduler targetOcrScheduler,
        ClientRuntimeStats stats,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (!settings.IsEnabled)
        {
            return;
        }

        if (settings.IsOcrEnabled)
        {
            var allowed = await EvaluateTargetNameAsync(target, settings, targetOcrScheduler, stats, now, cancellationToken).ConfigureAwait(false);
            if (!allowed)
            {
                if (settings.IsTargetAcquireEnabled && targetAcquireScheduler.IsDue("AUTO_TARGET", now))
                {
                    await _input.SendKeyAsync(target, settings.TargetAcquireKey, InputActionPriority.Normal, cancellationToken).ConfigureAwait(false);
                    targetAcquireScheduler.ScheduleNext("AUTO_TARGET", now, TimeSpan.FromMilliseconds(Math.Max(100, settings.TargetRefreshIntervalMs)));
                    stats.LastInputAt = now;
                    stats.LastMessage = string.IsNullOrWhiteSpace(stats.LastTargetName)
                        ? $"Mob okunamadi -> {settings.TargetAcquireKey}"
                        : $"Listede yok: {stats.LastTargetName} -> {settings.TargetAcquireKey}";
                }

                return;
            }
        }

        if (settings.IsTargetAcquireEnabled && targetAcquireScheduler.IsDue("AUTO_TARGET", now))
        {
            await _input.SendKeyAsync(target, settings.TargetAcquireKey, InputActionPriority.Normal, cancellationToken).ConfigureAwait(false);
            targetAcquireScheduler.ScheduleNext("AUTO_TARGET", now, TimeSpan.FromMilliseconds(Math.Max(100, settings.TargetRefreshIntervalMs)));
            stats.LastInputAt = now;
            stats.LastMessage = $"Hedef sec -> {settings.TargetAcquireKey}";
            return;
        }

        var targetStatus = new TargetStatus
        {
            Exists = true,
            IsValid = true,
            IsInRange = true
        };
        var intent = policy.Evaluate(settings, targetStatus, now);
        intent = _intentResolver.Resolve([intent], now, hasCastLock: false);
        if (intent.Type == ActionIntentType.None || string.IsNullOrWhiteSpace(intent.Key))
        {
            return;
        }

        await _input.SendKeyAsync(target, intent.Key, InputActionPriority.Low, cancellationToken).ConfigureAwait(false);
        policy.MarkExecuted(intent, now);
        _intentResolver.MarkExecuted(intent, now);
        stats.LastInputAt = now;
        stats.LastMessage = $"{intent.Reason} -> {intent.Key}";
    }

    private async Task<bool> EvaluateTargetNameAsync(
        WindowTarget target,
        AutoAttackSettings settings,
        MacroScheduler scheduler,
        ClientRuntimeStats stats,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (!_ocr.IsAvailable)
        {
            stats.LastMessage = "OCR hazir degil";
            return false;
        }

        if (scheduler.IsDue("TARGET_OCR", now))
        {
            using var frame = _capture.Capture(target);
            stats.LastTargetName = await _ocr.ReadTextAsync(frame, settings.TargetNameArea, cancellationToken).ConfigureAwait(false);
            scheduler.ScheduleNext("TARGET_OCR", now, TimeSpan.FromMilliseconds(Math.Max(100, settings.OcrIntervalMs)));
        }

        var enabledMobs = settings.TargetMobs
            .Where(mob => mob.IsEnabled && !string.IsNullOrWhiteSpace(mob.Name))
            .Select(mob => mob.Name)
            .ToList();

        if (enabledMobs.Count == 0)
        {
            stats.LastMessage = "Atak mob listesi bos";
            return false;
        }

        return IsMobAllowed(stats.LastTargetName, enabledMobs);
    }

    private static bool IsMobAllowed(string readName, IEnumerable<string> allowedNames)
    {
        var read = NormalizeName(readName);
        if (read.Length == 0)
        {
            return false;
        }

        return allowedNames
            .Select(NormalizeName)
            .Where(name => name.Length > 0)
            .Any(name => read.Contains(name, StringComparison.OrdinalIgnoreCase) || name.Contains(read, StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizeName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var chars = value
            .Where(char.IsLetterOrDigit)
            .Select(char.ToUpperInvariant)
            .ToArray();
        return new string(chars);
    }

    private static BarSample ReadBar(CapturedFrame frame, BarWatcherSettings settings, ClientRect area)
    {
        var percent = EstimateFillPercent(frame, settings, area);
        var threshold = Math.Clamp(settings.ThresholdPercent, 1, 99);
        var recoveryThreshold = Math.Clamp(settings.ThresholdPercent + settings.HysteresisPercent, 1, 99);

        if (settings.TriggerMode == BarTriggerMode.ThresholdPixelColor)
        {
            var thresholdFilled = IsThresholdFilled(frame, settings, area, threshold);
            var recoveryFilled = IsThresholdFilled(frame, settings, area, recoveryThreshold);
            return new BarSample(percent, !thresholdFilled, recoveryFilled || percent >= recoveryThreshold);
        }

        return new BarSample(percent, percent <= threshold, percent >= recoveryThreshold);
    }

    private static bool IsThresholdFilled(CapturedFrame frame, BarWatcherSettings settings, ClientRect area, int thresholdPercent)
    {
        if (frame.IsThresholdColumnFilledFromLeadingColor(area, thresholdPercent, settings.Tolerance))
        {
            return true;
        }

        if (frame.IsThresholdColumnFilledFromEdges(area, thresholdPercent))
        {
            return true;
        }

        var rect = area.Clamp(new ClientSize(frame.Width, frame.Height));
        if (rect.IsEmpty)
        {
            return false;
        }

        var thresholdOffset = (int)Math.Round((rect.Width - 1) * Math.Clamp(thresholdPercent, 1, 99) / 100.0);
        var thresholdX = rect.X + thresholdOffset;
        var sample = frame.Average(new ClientRect(thresholdX, rect.Y, 1, rect.Height));
        return sample.DistanceTo(settings.FullColor) <= Math.Max(24, settings.Tolerance);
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

    private async Task RunMacrosAsync(
        WindowTarget target,
        IEnumerable<MacroSlotSettings> slots,
        MacroScheduler scheduler,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        foreach (var slot in slots.Where(s => s.IsEnabled).OrderBy(s => s.Order))
        {
            var slotId = $"MACRO_{slot.Order}";
            if (!scheduler.IsDue(slotId, now))
            {
                continue;
            }

            await _input.SendKeyAsync(target, slot.Key, InputActionPriority.Normal, cancellationToken).ConfigureAwait(false);
            scheduler.ScheduleNext(slotId, now, TimeSpan.FromMilliseconds(Math.Max(50, slot.IntervalSeconds * 1000)));
        }
    }

    private async Task RunClicksAsync(
        WindowTarget target,
        IEnumerable<ClickSlotSettings> slots,
        MacroScheduler scheduler,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        foreach (var slot in slots.Where(s => s.IsEnabled).OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
        {
            var slotId = $"CLICK_{slot.Name}";
            if (!scheduler.IsDue(slotId, now))
            {
                continue;
            }

            await _input.ClickAsync(target, slot.Point, InputActionPriority.Normal, cancellationToken).ConfigureAwait(false);
            scheduler.ScheduleNext(slotId, now, TimeSpan.FromMilliseconds(Math.Max(50, slot.PeriodMs)));
        }
    }

    private readonly record struct BarSample(double Percent, bool ShouldTrigger, bool IsRecovered);
}
