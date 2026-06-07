using BabeMacro.Core.Models;
using BabeMacro.Core.Services;
using MacroApp.Licensing.Client.LicenseGate;

namespace BabeMacro.UI.Services;

public sealed class PartyBuffService : IPartyBuffService
{
    private readonly IWindowTargetingService _targeting;
    private readonly IInputRouter _input;
    private readonly IInputActionQueue _queue;
    private readonly ILogSink _log;
    private readonly ILicenseGate _licenseGate;
    private CancellationTokenSource? _cts;
    private Task? _loop;

    public PartyBuffService(
        IWindowTargetingService targeting,
        IInputRouter input,
        IInputActionQueue queue,
        ILogSink log,
        ILicenseGate licenseGate)
    {
        _targeting = targeting;
        _input = input;
        _queue = queue;
        _log = log;
        _licenseGate = licenseGate;
    }

    public bool IsRunning => _loop is { IsCompleted: false };

    public void Start(PartyBuffSettings settings, Action<IReadOnlyList<PartyBuffStatus>, string> onUpdate)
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

    private async Task RunAsync(PartyBuffSettings settings, Action<IReadOnlyList<PartyBuffStatus>, string> onUpdate, CancellationToken cancellationToken)
    {
        var runtime = settings.Members.Take(8).ToDictionary(m => m.Index, m => new BuffRuntimeState(m.Index, !m.IsEnabled ? "Kapali" : "Bekliyor"));
        _log.Info("Parti Buff", "Parti buff baslatildi");
        EmitUpdate(runtime, "Parti buff calisiyor", onUpdate);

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
                    await Task.Delay(500, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (!_targeting.TryGetTargetFromSnapshot(settings.Target, out var target))
                {
                    UpdateAllEnabled(runtime, settings.Members, "Hedef yok");
                    EmitUpdate(runtime, "Hedef pencere bulunamadi", onUpdate);
                    await Task.Delay(500, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (!HasRequiredKeys(settings))
                {
                    UpdateAllEnabled(runtime, settings.Members, "Tus ayari eksik");
                    EmitUpdate(runtime, "Buff veya AC tusu eksik", onUpdate);
                    await Task.Delay(500, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                var orderedMembers = settings.Members.OrderBy(m => m.Index).Take(8).ToList();
                var enabledMembers = orderedMembers.Where(member => member.IsEnabled).ToList();
                foreach (var member in orderedMembers.Where(member => !member.IsEnabled))
                {
                    var state = runtime[member.Index];
                    state.Status.Status = "Kapali";
                }

                if (enabledMembers.Count == 0)
                {
                    EmitUpdate(runtime, "Aktif parti uyesi yok", onUpdate);
                    await Task.Delay(1000, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                foreach (var member in enabledMembers)
                {
                    var state = runtime[member.Index];

                    if (string.IsNullOrWhiteSpace(member.SelectKey))
                    {
                        state.Status.Status = "Secim tusu yok";
                        continue;
                    }

                    state.Status.Status = "Gonderiliyor";
                    EmitUpdate(runtime, $"Uye {member.Index} buff sirasi", onUpdate);

                    await EnsureLicensedAsync(cancellationToken).ConfigureAwait(false);
                    await _queue.EnqueueAsync(
                        $"party-buff-{member.Index}",
                        InputActionPriority.Normal,
                        async ct =>
                        {
                            await _input.SendKeyAsync(target, member.SelectKey, ct).ConfigureAwait(false);
                            await Task.Delay(Math.Max(0, settings.SelectionDelayMs), ct).ConfigureAwait(false);

                            if (settings.Mode is PartyBuffMode.BuffAndAc or PartyBuffMode.OnlyBuff)
                            {
                                await _input.SendKeyAsync(target, settings.BuffKey, ct).ConfigureAwait(false);
                            }
                        },
                        cancellationToken).ConfigureAwait(false);

                    if (settings.Mode is PartyBuffMode.BuffAndAc or PartyBuffMode.OnlyBuff)
                    {
                        await Task.Delay(Math.Max(0, settings.BuffCastDelayMs), cancellationToken).ConfigureAwait(false);
                    }

                    if (settings.Mode is PartyBuffMode.BuffAndAc or PartyBuffMode.OnlyAc)
                    {
                        await EnsureLicensedAsync(cancellationToken).ConfigureAwait(false);
                        await _queue.EnqueueAsync(
                            $"party-ac-{member.Index}",
                            InputActionPriority.Normal,
                            ct => _input.SendKeyAsync(target, settings.AcKey, ct),
                            cancellationToken).ConfigureAwait(false);

                        await Task.Delay(Math.Max(0, settings.AcCastDelayMs), cancellationToken).ConfigureAwait(false);
                    }

                    if (settings.GlobalPauseBetweenMembersMs > 0)
                    {
                        await Task.Delay(settings.GlobalPauseBetweenMembersMs, cancellationToken).ConfigureAwait(false);
                    }

                    var completedAt = DateTimeOffset.UtcNow;
                    if (settings.Mode is PartyBuffMode.BuffAndAc or PartyBuffMode.OnlyBuff)
                    {
                        state.Status.LastBuffAt = completedAt;
                    }

                    if (settings.Mode is PartyBuffMode.BuffAndAc or PartyBuffMode.OnlyAc)
                    {
                        state.Status.LastAcAt = completedAt;
                    }

                    state.Status.Status = "Tamam";
                    EmitUpdate(runtime, $"Uye {member.Index} tamamlandi", onUpdate);
                }

                var waitMinutes = Math.Max(0.1, settings.CycleIntervalMinutes);
                EmitUpdate(runtime, $"Dongu tamamlandi, {waitMinutes:0.##} dk bekleniyor", onUpdate);
                await Task.Delay(TimeSpan.FromMinutes(waitMinutes), cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _log.Error("Parti Buff", "Parti buff durdu", ex);
            EmitUpdate(runtime, ex.Message, onUpdate);
        }
        finally
        {
            _log.Info("Parti Buff", "Parti buff durduruldu");
            EmitUpdate(runtime, "Parti buff durduruldu", onUpdate);
        }
    }

    private async Task EnsureLicensedAsync(CancellationToken cancellationToken)
    {
        var result = await _licenseGate.EnsureCanRunAsync("PartyBuff", cancellationToken).ConfigureAwait(false);
        if (!result.Allowed)
        {
            throw new OperationCanceledException($"Lisans doğrulanamadı: {result.Reason}", cancellationToken);
        }
    }

    private static bool HasRequiredKeys(PartyBuffSettings settings)
    {
        return settings.Mode switch
        {
            PartyBuffMode.OnlyBuff => !string.IsNullOrWhiteSpace(settings.BuffKey),
            PartyBuffMode.OnlyAc => !string.IsNullOrWhiteSpace(settings.AcKey),
            _ => !string.IsNullOrWhiteSpace(settings.BuffKey) && !string.IsNullOrWhiteSpace(settings.AcKey)
        };
    }

    private static void UpdateAllEnabled(Dictionary<int, BuffRuntimeState> runtime, IEnumerable<PartyBuffMemberSettings> members, string status)
    {
        foreach (var member in members.Take(8))
        {
            runtime[member.Index].Status.Status = member.IsEnabled ? status : "Kapali";
        }
    }

    private static void EmitUpdate(Dictionary<int, BuffRuntimeState> runtime, string message, Action<IReadOnlyList<PartyBuffStatus>, string> onUpdate)
    {
        var snapshot = runtime.Values
            .OrderBy(state => state.Status.Index)
            .Select(state => new PartyBuffStatus
            {
                Index = state.Status.Index,
                LastBuffAt = state.Status.LastBuffAt,
                LastAcAt = state.Status.LastAcAt,
                Status = state.Status.Status
            })
            .ToList();
        onUpdate(snapshot, message);
    }

    private sealed class BuffRuntimeState
    {
        public BuffRuntimeState(int index, string initialStatus)
        {
            Status = new PartyBuffStatus
            {
                Index = index,
                Status = initialStatus
            };
        }

        public PartyBuffStatus Status { get; }
    }
}
