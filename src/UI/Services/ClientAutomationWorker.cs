using Rom.Core.Models;
using Rom.Core.Services;

namespace Rom.UI.Services;

public sealed class ClientAutomationWorker
{
    private readonly IWindowTargetingService _targeting;
    private readonly IWindowCaptureService _capture;
    private readonly IInputSender _input;
    private readonly ILogSink _log;
    private CancellationTokenSource? _cts;
    private Task? _loop;

    public ClientAutomationWorker(
        IWindowTargetingService targeting,
        IWindowCaptureService capture,
        IInputSender input,
        ILogSink log)
    {
        _targeting = targeting;
        _capture = capture;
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
        var macroDue = profile.MacroSlots.ToDictionary(s => s, _ => DateTimeOffset.UtcNow);
        var clickDue = profile.ClickSlots.ToDictionary(s => s, _ => DateTimeOffset.UtcNow);
        var barStates = new Dictionary<BarWatcherSettings, BarRuntimeState>
        {
            [profile.Hp] = new(),
            [profile.Mp] = new()
        };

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
                await RunBarsAsync(profile, target, stats, barStates, now, cancellationToken).ConfigureAwait(false);
                await RunMacrosAsync(target, profile.MacroSlots, macroDue, now, cancellationToken).ConfigureAwait(false);
                await RunClicksAsync(target, profile.ClickSlots, clickDue, now, cancellationToken).ConfigureAwait(false);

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

    private async Task RunBarsAsync(
        ClientProfile profile,
        WindowTarget target,
        ClientRuntimeStats stats,
        Dictionary<BarWatcherSettings, BarRuntimeState> states,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (!profile.Hp.IsEnabled && !profile.Mp.IsEnabled)
        {
            return;
        }

        using var frame = _capture.Capture(target);
        await EvaluateBarAsync(target, profile.Hp, states[profile.Hp], frame, now, percent => stats.LastHpPercent = percent, stats, cancellationToken)
            .ConfigureAwait(false);
        await EvaluateBarAsync(target, profile.Mp, states[profile.Mp], frame, now, percent => stats.LastMpPercent = percent, stats, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task EvaluateBarAsync(
        WindowTarget target,
        BarWatcherSettings settings,
        BarRuntimeState state,
        CapturedFrame frame,
        DateTimeOffset now,
        Action<double> setPercent,
        ClientRuntimeStats stats,
        CancellationToken cancellationToken)
    {
        if (!settings.IsEnabled)
        {
            return;
        }

        var area = settings.Area.Clamp(new ClientSize(frame.Width, frame.Height));
        var sample = ReadBar(frame, settings, area);
        setPercent(sample.Percent);
        stats.LastSampleColor = frame.Average(area);

        if (sample.IsRecovered)
        {
            state.Armed = true;
        }

        if (state.Armed && sample.ShouldTrigger && now >= state.NextAllowedAt)
        {
            await _input.SendKeyAsync(target, settings.Key, InputActionPriority.High, cancellationToken).ConfigureAwait(false);
            state.Armed = false;
            state.NextAllowedAt = now.AddMilliseconds(settings.CooldownMs);
            stats.LastInputAt = now;
            stats.LastMessage = $"{settings.Name} {sample.Percent:F1}% <= {settings.ThresholdPercent}% -> {settings.Key}";
        }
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
        Dictionary<MacroSlotSettings, DateTimeOffset> dueTimes,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        foreach (var slot in slots.Where(s => s.IsEnabled).OrderBy(s => s.Order))
        {
            if (!dueTimes.TryGetValue(slot, out var due) || now < due)
            {
                continue;
            }

            await _input.SendKeyAsync(target, slot.Key, InputActionPriority.Normal, cancellationToken).ConfigureAwait(false);
            dueTimes[slot] = GetNextDue(due, now, TimeSpan.FromMilliseconds(Math.Max(50, slot.IntervalSeconds * 1000)));
        }
    }

    private static DateTimeOffset GetNextDue(DateTimeOffset previousDue, DateTimeOffset now, TimeSpan interval)
    {
        var nextDue = previousDue + interval;
        while (nextDue <= now)
        {
            nextDue += interval;
        }

        return nextDue;
    }

    private async Task RunClicksAsync(
        WindowTarget target,
        IEnumerable<ClickSlotSettings> slots,
        Dictionary<ClickSlotSettings, DateTimeOffset> dueTimes,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        foreach (var slot in slots.Where(s => s.IsEnabled).OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (!dueTimes.TryGetValue(slot, out var due) || now < due)
            {
                continue;
            }

            await _input.ClickAsync(target, slot.Point, InputActionPriority.Normal, cancellationToken).ConfigureAwait(false);
            dueTimes[slot] = now.AddMilliseconds(Math.Max(50, slot.PeriodMs));
        }
    }

    private sealed class BarRuntimeState
    {
        public bool Armed { get; set; } = true;
        public DateTimeOffset NextAllowedAt { get; set; } = DateTimeOffset.MinValue;
    }

    private readonly record struct BarSample(double Percent, bool ShouldTrigger, bool IsRecovered);
}
