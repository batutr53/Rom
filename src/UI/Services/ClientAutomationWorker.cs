using BabeMacro.Core.Models;
using BabeMacro.Core.Services;
using BabeMacro.Core.Automation;
using MacroApp.Licensing.Client.LicenseGate;
using System.Runtime.InteropServices;

namespace BabeMacro.UI.Services;

public sealed class ClientAutomationWorker
{
    private readonly IWindowTargetingService _targeting;
    private readonly IWindowCaptureService _capture;
    private readonly ITextOcrService _ocr;
    private readonly IInputSender _input;
    private readonly ILogSink _log;
    private readonly ILicenseGate _licenseGate;
    private CancellationTokenSource? _cts;
    private Task? _loop;
    private readonly IntentResolver _intentResolver = new();
    private DateTimeOffset _nextLicenseCheckUtc = DateTimeOffset.MinValue;

    public ClientAutomationWorker(
        IWindowTargetingService targeting,
        IWindowCaptureService capture,
        ITextOcrService ocr,
        IInputSender input,
        ILogSink log,
        ILicenseGate licenseGate)
    {
        _targeting = targeting;
        _capture = capture;
        _ocr = ocr;
        _input = input;
        _log = log;
        _licenseGate = licenseGate;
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
        var targetAcquireScheduler = new MacroScheduler();
        var targetOcrScheduler = new MacroScheduler();
        var attackScheduler = new MacroScheduler();
        var captchaScheduler = new MacroScheduler();

        var stats = profile.Stats;
        stats.IsRunning = true;
        stats.CaptchaDetected = false;
        stats.LastCaptchaText = string.Empty;
        stats.CaptchaDetectedAt = null;
        stats.LastMessage = "Çalışıyor";
        onStats(stats);

        try
        {
            await EnsureLicensedAsync("Macro.Start", forceServerAwareCheck: true, cancellationToken).ConfigureAwait(false);
            while (!cancellationToken.IsCancellationRequested)
            {
                await EnsureLicensedAsync("Macro.Start", forceServerAwareCheck: false, cancellationToken).ConfigureAwait(false);
                if (!_targeting.TryGetTargetFromSnapshot(profile.Target, out var target))
                {
                    stats.LastMessage = "Hedef pencere bulunamadı";
                    onStats(stats);
                    await Task.Delay(500, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                var now = DateTimeOffset.UtcNow;
                if (await RunCaptchaGuardAsync(profile, target, stats, captchaScheduler, now, cancellationToken).ConfigureAwait(false))
                {
                    onStats(stats);
                    throw new CaptchaGuardStopException();
                }

                var highPriorityAction = await RunBarsAsync(profile, target, stats, selfSustain, now, cancellationToken).ConfigureAwait(false);
                if (!highPriorityAction)
                {
                    await RunAutoAttackAsync(target, profile.AutoAttack, attackScheduler, targetAcquireScheduler, targetOcrScheduler, stats, now, cancellationToken).ConfigureAwait(false);
                    await RunMacrosAsync(target, profile.MacroSlots, macroScheduler, now, cancellationToken).ConfigureAwait(false);
                    await RunClicksAsync(target, profile.ClickSlots, clickScheduler, now, cancellationToken).ConfigureAwait(false);
                }

                onStats(stats);
                await Task.Delay(GetLoopDelay(profile.PerformanceMode), cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (CaptchaGuardStopException)
        {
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
            if (!stats.CaptchaDetected)
            {
                stats.LastMessage = "Durduruldu";
            }

            onStats(stats);
        }
    }

    private async Task EnsureLicensedAsync(string featureName, bool forceServerAwareCheck, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        if (!forceServerAwareCheck && _licenseGate.HasValidSession() && now < _nextLicenseCheckUtc)
        {
            return;
        }

        var result = await _licenseGate.EnsureCanRunAsync(featureName, cancellationToken).ConfigureAwait(false);
        if (!result.Allowed)
        {
            throw new OperationCanceledException($"Lisans doğrulanamadı: {result.Reason}", cancellationToken);
        }

        _nextLicenseCheckUtc = now.AddSeconds(15);
    }

    private async Task<bool> RunCaptchaGuardAsync(
        ClientProfile profile,
        WindowTarget target,
        ClientRuntimeStats stats,
        MacroScheduler scheduler,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var settings = profile.CaptchaGuard;
        if (!settings.IsEnabled || !scheduler.IsDue("CAPTCHA_GUARD", now))
        {
            return false;
        }

        scheduler.ScheduleNext("CAPTCHA_GUARD", now, TimeSpan.FromMilliseconds(Math.Clamp(settings.ScanIntervalMs, 500, 10000)));
        using var frame = _capture.Capture(target);
        var detection = await CaptchaGuardDetector.DetectAsync(_ocr, frame, settings, cancellationToken).ConfigureAwait(false);
        if (detection.IsOcrUnavailable)
        {
            stats.LastMessage = "Mekanik Guard: OCR hazir degil";
            return false;
        }

        if (!detection.IsDetected)
        {
            return false;
        }

        stats.CaptchaDetected = true;
        stats.CaptchaDetectedAt = DateTimeOffset.UtcNow;
        stats.LastCaptchaText = detection.IsMathLike
            ? "Matematikli mekanik sinyali"
            : "Mekanik sinyali";
        stats.LastMessage = "Mekanik algilandi. Makro durdu; manuel cozum gerekiyor.";
        _log.Warn(profile.Name, stats.LastMessage);
        BringTargetToFront(target);
        return true;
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
            await EnsureLicensedAsync("AutoHpMp", forceServerAwareCheck: false, cancellationToken).ConfigureAwait(false);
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
        MacroScheduler attackScheduler,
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

        await EnsureLicensedAsync("AutoAttack", forceServerAwareCheck: false, cancellationToken).ConfigureAwait(false);

        if (settings.IsOcrEnabled)
        {
            var allowed = await EvaluateTargetNameAsync(target, settings, targetOcrScheduler, stats, now, cancellationToken).ConfigureAwait(false);
            if (!allowed)
            {
                stats.LastMessage = string.IsNullOrWhiteSpace(stats.LastTargetName)
                    ? "Mob okunamadi: oto atak bekliyor"
                    : $"Listede yok: {stats.LastTargetName}";
                return;
            }
        }

        if (settings.IsTargetAcquireEnabled && targetAcquireScheduler.IsDue("AUTO_TARGET", now))
        {
            await EnsureLicensedAsync("AutoAttack", forceServerAwareCheck: false, cancellationToken).ConfigureAwait(false);
            await _input.SendKeyAsync(target, settings.TargetAcquireKey, InputActionPriority.Normal, cancellationToken).ConfigureAwait(false);
            targetAcquireScheduler.ScheduleNext("AUTO_TARGET", now, TimeSpan.FromMilliseconds(Math.Max(100, settings.TargetRefreshIntervalMs)));
            stats.LastInputAt = now;
            stats.LastMessage = $"Hedef sec -> {settings.TargetAcquireKey}";
        }

        var dueSkills = settings.Skills
            .Where(skill => skill.IsEnabled && !string.IsNullOrWhiteSpace(skill.Key))
            .Where(skill => attackScheduler.IsDue(GetSkillScheduleId(skill), now))
            .OrderByDescending(skill => skill.Priority)
            .ThenBy(skill => skill.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (dueSkills.Count > 0)
        {
            var selectedSkills = settings.ExecutionMode == AutoAttackExecutionMode.Combo
                ? dueSkills
                : [dueSkills[0]];

            foreach (var skill in selectedSkills)
            {
                await EnsureLicensedAsync("AutoAttack", forceServerAwareCheck: false, cancellationToken).ConfigureAwait(false);
                await _input.SendKeyAsync(target, skill.Key, InputActionPriority.Low, cancellationToken).ConfigureAwait(false);
                skill.LastExecutedAt = DateTimeOffset.UtcNow;
                skill.NextDueAt = attackScheduler.ScheduleNext(GetSkillScheduleId(skill), now, ResolveAttackInterval(skill.CooldownMs, skill.RandomJitterMs));
                stats.LastInputAt = DateTimeOffset.UtcNow;
                stats.LastMessage = $"{skill.Name} -> {skill.Key}";

                if (skill.CastMs > 0)
                {
                    await Task.Delay(Math.Max(0, skill.CastMs), cancellationToken).ConfigureAwait(false);
                }
            }

            return;
        }

        if (settings.IsTargetAcquireEnabled && targetAcquireScheduler.IsDue("AUTO_TARGET", now))
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(settings.BasicAttackKey) && attackScheduler.IsDue("AUTO_BASIC_ATTACK", now))
        {
            await EnsureLicensedAsync("AutoAttack", forceServerAwareCheck: false, cancellationToken).ConfigureAwait(false);
            await _input.SendKeyAsync(target, settings.BasicAttackKey, InputActionPriority.Low, cancellationToken).ConfigureAwait(false);
            settings.BasicAttackNextDueAt = attackScheduler.ScheduleNext("AUTO_BASIC_ATTACK", now, ResolveAttackInterval(settings.AttackTickMs, settings.BasicAttackRandomJitterMs));
            stats.LastInputAt = DateTimeOffset.UtcNow;
            stats.LastMessage = $"Temel atak -> {settings.BasicAttackKey}";
            return;
        }
    }

    private static string GetSkillScheduleId(AttackSkillSettings skill)
    {
        return $"AUTO_SKILL_{skill.Name}_{skill.Key}";
    }

    private static int GetLoopDelay(ClientPerformanceMode mode)
    {
        return mode switch
        {
            ClientPerformanceMode.HizliTepki => 18,
            ClientPerformanceMode.DusukYuk => 60,
            _ => 30
        };
    }

    private static TimeSpan ResolveAttackInterval(int baseMs, int jitterMs)
    {
        var safeBase = Math.Max(50, baseMs);
        var safeJitter = Math.Max(0, jitterMs);
        if (safeJitter == 0)
        {
            return TimeSpan.FromMilliseconds(safeBase);
        }

        var offset = Random.Shared.Next(-safeJitter, safeJitter + 1);
        return TimeSpan.FromMilliseconds(Math.Max(50, safeBase + offset));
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
            .Any(name => read.Equals(name, StringComparison.Ordinal));
    }

    private static string NormalizeName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        value = System.Text.RegularExpressions.Regex.Replace(
            value,
            @"^\s*[\[\(]?\s*(?:lv|lvl|level|lev|l)\s*[\.\-:]?\s*\d{1,3}\s*[\]\)]?\s*",
            string.Empty,
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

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

            await EnsureLicensedAsync("Macro.Start", forceServerAwareCheck: false, cancellationToken).ConfigureAwait(false);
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

            await EnsureLicensedAsync("Macro.Start", forceServerAwareCheck: false, cancellationToken).ConfigureAwait(false);
            await _input.ClickAsync(target, slot.Point, InputActionPriority.Normal, cancellationToken).ConfigureAwait(false);
            scheduler.ScheduleNext(slotId, now, TimeSpan.FromMilliseconds(Math.Max(50, slot.PeriodMs)));
        }
    }

    private static void BringTargetToFront(WindowTarget target)
    {
        var hwnd = target.RootHwnd != nint.Zero ? target.RootHwnd : target.RenderHwnd;
        if (hwnd != nint.Zero)
        {
            SetForegroundWindow(hwnd);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint hWnd);

    private readonly record struct BarSample(double Percent, bool ShouldTrigger, bool IsRecovered);

    private sealed class CaptchaGuardStopException : Exception;
}
