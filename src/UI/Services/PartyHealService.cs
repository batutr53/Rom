using BabeMacro.Core.Models;
using BabeMacro.Core.Services;
using MacroApp.Licensing.Client.LicenseGate;

namespace BabeMacro.UI.Services;

public sealed class PartyHealService : IPartyHealService
{
    private readonly IWindowTargetingService _targeting;
    private readonly IWindowCaptureService _capture;
    private readonly IInputRouter _input;
    private readonly IInputActionQueue _queue;
    private readonly ILogSink _log;
    private readonly ILicenseGate _licenseGate;
    private CancellationTokenSource? _cts;
    private Task? _loop;

    public PartyHealService(
        IWindowTargetingService targeting,
        IWindowCaptureService capture,
        IInputRouter input,
        IInputActionQueue queue,
        ILogSink log,
        ILicenseGate licenseGate)
    {
        _targeting = targeting;
        _capture = capture;
        _input = input;
        _queue = queue;
        _log = log;
        _licenseGate = licenseGate;
    }

    public bool IsRunning => _loop is { IsCompleted: false };

    public void Start(PartyHealSettings settings, Action<IReadOnlyList<PartyMemberHpStatus>, string> onUpdate)
    {
        if (IsRunning)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _loop = Task.Run(() => RunAsync(settings, onUpdate, _cts.Token));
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
            _loop = null;
        }
    }

    private async Task RunAsync(PartyHealSettings settings, Action<IReadOnlyList<PartyMemberHpStatus>, string> onUpdate, CancellationToken cancellationToken)
    {
        var runtime = settings.Members.Take(8).ToDictionary(m => m.Index, m => new HealRuntimeState(m.Index, !m.IsEnabled ? "Kapali" : "Bekliyor"));
        _log.Info("Parti Heal", "Parti heal baslatildi");
        EmitUpdate(runtime, "Parti heal calisiyor", onUpdate);

        try
        {
            await EnsureLicensedAsync(cancellationToken).ConfigureAwait(false);
            while (!cancellationToken.IsCancellationRequested)
            {
                await EnsureLicensedAsync(cancellationToken).ConfigureAwait(false);
                if (!settings.Target.HasTarget)
                {
                    UpdateAllEnabled(runtime, settings.Members, "Pencere sec");
                    EmitUpdate(runtime, "Pencere secilmedi", onUpdate);
                    await Task.Delay(400, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(settings.HealKey))
                {
                    UpdateAllEnabled(runtime, settings.Members, "Heal tusu yok");
                    EmitUpdate(runtime, "Heal tusu bos", onUpdate);
                    await Task.Delay(400, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (!_targeting.TryGetTargetFromSnapshot(settings.Target, out var target))
                {
                    UpdateAllEnabled(runtime, settings.Members, "Hedef yok");
                    EmitUpdate(runtime, "Hedef pencere bulunamadi", onUpdate);
                    await Task.Delay(500, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                var now = DateTimeOffset.UtcNow;
                PartyMemberHealSettings? candidate = null;
                HealRuntimeState? candidateState = null;
                var candidatePercent = int.MaxValue;
                var needsAreaSelection = false;
                var hasEnabledMember = false;

                using var frame = _capture.Capture(target);
                foreach (var member in settings.Members.OrderByDescending(m => m.Priority).ThenBy(m => m.Index).Take(8))
                {
                    var state = runtime[member.Index];
                    if (!member.IsEnabled)
                    {
                        state.Status.CurrentHpPercent = 0;
                        state.Status.IsBelowThreshold = false;
                        state.Status.Status = "Kapali";
                        continue;
                    }

                    hasEnabledMember = true;
                    if (!IsMemberValid(member))
                    {
                        state.Status.CurrentHpPercent = 0;
                        state.Status.IsBelowThreshold = false;
                        state.Status.Status = "Alan sec";
                        needsAreaSelection = true;
                        continue;
                    }

                    var percent = (int)Math.Round(Math.Clamp(BarReadHelper.EstimateFillPercent(frame, member), 0, 100));
                    var threshold = ResolveThreshold(settings, member);
                    state.Status.CurrentHpPercent = percent;
                    state.Status.IsBelowThreshold = percent <= threshold;

                    if (percent >= threshold + Math.Max(1, settings.HysteresisPercent))
                    {
                        state.Armed = true;
                    }

                    if (state.Status.IsBelowThreshold)
                    {
                        if (!state.Armed)
                        {
                            state.Status.Status = "Bekleme";
                        }
                        else if (now < state.NextAllowedAt)
                        {
                            state.Status.Status = "Bekleme";
                        }
                        else
                        {
                            state.Status.Status = "Dusuk";
                            if (candidate is null
                                || member.Priority > candidate.Priority
                                || (member.Priority == candidate.Priority && percent < candidatePercent))
                            {
                                candidate = member;
                                candidateState = state;
                                candidatePercent = percent;
                            }
                        }
                    }
                    else
                    {
                        state.Status.Status = "Tamam";
                    }
                }

                var message = candidate is not null
                    ? $"Uye {candidate.Index} heal sirasi"
                    : needsAreaSelection
                        ? "Aktif uyeler icin alan sec"
                        : !hasEnabledMember
                            ? "Aktif parti uyesi yok"
                        : "Taraniyor";
                EmitUpdate(runtime, message, onUpdate);

                if (candidate is not null && candidateState is not null)
                {
                    await HealMemberAsync(target, settings, candidate, candidateState, runtime, onUpdate, cancellationToken).ConfigureAwait(false);
                }

                await Task.Delay(Math.Max(40, settings.ScanIntervalMs), cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _log.Error("Parti Heal", "Parti heal durdu", ex);
            EmitUpdate(runtime, ex.Message, onUpdate);
        }
        finally
        {
            _log.Info("Parti Heal", "Parti heal durduruldu");
            EmitUpdate(runtime, "Parti heal durduruldu", onUpdate);
        }
    }

    private async Task HealMemberAsync(
        WindowTarget target,
        PartyHealSettings settings,
        PartyMemberHealSettings member,
        HealRuntimeState state,
        Dictionary<int, HealRuntimeState> runtime,
        Action<IReadOnlyList<PartyMemberHpStatus>, string> onUpdate,
        CancellationToken cancellationToken)
    {
        state.Status.Status = "Heal atiliyor";
        EmitUpdate(runtime, $"Uye {member.Index} heal aliyor", onUpdate);
        _log.Info("Parti Heal", $"Uye {member.Index} HP {state.Status.CurrentHpPercent}% -> {settings.HealKey}");

        await EnsureLicensedAsync(cancellationToken).ConfigureAwait(false);
        await _queue.EnqueueAsync(
            $"party-heal-{member.Index}",
            InputActionPriority.High,
            async ct =>
            {
                await _input.SendKeyAsync(target, member.SelectKey, ct).ConfigureAwait(false);
                await Task.Delay(Math.Max(0, settings.SelectionDelayMs), ct).ConfigureAwait(false);
                await _input.SendKeyAsync(target, settings.HealKey, ct).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);

        if (settings.HealCooldownMs > 0)
        {
            await Task.Delay(settings.HealCooldownMs, cancellationToken).ConfigureAwait(false);
        }

        if (settings.GlobalPauseBetweenActionsMs > 0)
        {
            await Task.Delay(settings.GlobalPauseBetweenActionsMs, cancellationToken).ConfigureAwait(false);
        }

        var completedAt = DateTimeOffset.UtcNow;
        state.Armed = false;
        state.NextAllowedAt = completedAt.AddMilliseconds(Math.Max(settings.HealCooldownMs, member.MinRepeatHealDelayMs));
        state.Status.LastHealAt = completedAt;
        state.Status.Status = "Iyilestirildi";
        EmitUpdate(runtime, $"Uye {member.Index} iyilestirildi", onUpdate);
    }

    private async Task EnsureLicensedAsync(CancellationToken cancellationToken)
    {
        var result = await _licenseGate.EnsureCanRunAsync("PartyHeal", cancellationToken).ConfigureAwait(false);
        if (!result.Allowed)
        {
            throw new OperationCanceledException($"Lisans doğrulanamadı: {result.Reason}", cancellationToken);
        }
    }

    private static bool IsMemberValid(PartyMemberHealSettings member)
    {
        return member.Area.Width > 0
            && member.Area.Height > 0
            && !string.IsNullOrWhiteSpace(member.SelectKey);
    }

    private static int ResolveThreshold(PartyHealSettings settings, PartyMemberHealSettings member)
    {
        return Math.Clamp(member.ThresholdPercent > 0 ? member.ThresholdPercent : settings.GlobalThresholdPercent, 1, 100);
    }

    private static void UpdateAllEnabled(Dictionary<int, HealRuntimeState> runtime, IEnumerable<PartyMemberHealSettings> members, string status)
    {
        foreach (var member in members.Take(8))
        {
            runtime[member.Index].Status.Status = member.IsEnabled ? status : "Kapali";
        }
    }

    private static void EmitUpdate(Dictionary<int, HealRuntimeState> runtime, string message, Action<IReadOnlyList<PartyMemberHpStatus>, string> onUpdate)
    {
        var snapshot = runtime.Values
            .OrderBy(state => state.Status.Index)
            .Select(state => new PartyMemberHpStatus
            {
                Index = state.Status.Index,
                CurrentHpPercent = state.Status.CurrentHpPercent,
                IsBelowThreshold = state.Status.IsBelowThreshold,
                LastHealAt = state.Status.LastHealAt,
                Status = state.Status.Status
            })
            .ToList();
        onUpdate(snapshot, message);
    }

    private sealed class HealRuntimeState
    {
        public HealRuntimeState(int index, string initialStatus)
        {
            Status = new PartyMemberHpStatus
            {
                Index = index,
                Status = initialStatus
            };
        }

        public PartyMemberHpStatus Status { get; }
        public bool Armed { get; set; } = true;
        public DateTimeOffset NextAllowedAt { get; set; } = DateTimeOffset.MinValue;
    }
}
