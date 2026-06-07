using BabeMacro.Core.Models;
using BabeMacro.Core.Services;

namespace BabeMacro.Core.Testing;

public sealed class MockResourceReader : IResourceReader
{
    public int HpPercent { get; set; } = 100;
    public int MpPercent { get; set; } = 100;

    public int ReadHpPercent(ClientProfile profile, CapturedFrame frame) => HpPercent;

    public int ReadMpPercent(ClientProfile profile, CapturedFrame frame) => MpPercent;
}

public sealed class MockPartyReader : IPartyReader
{
    public IReadOnlyList<PartyMemberStatus> Members { get; set; } = [];

    public IReadOnlyList<PartyMemberStatus> ReadParty(ClientProfile profile, CapturedFrame frame) => Members;
}

public sealed class MockTargetReader : ITargetReader
{
    public TargetStatus Target { get; set; } = new();

    public TargetStatus ReadTarget(ClientProfile profile, CapturedFrame frame) => Target;
}

public sealed class MockInputAdapter : IInputAdapter
{
    public List<string> PressedKeys { get; } = [];
    public List<ClientPoint> Clicks { get; } = [];

    public Task PressKeyAsync(WindowTarget target, string key, CancellationToken cancellationToken)
    {
        PressedKeys.Add(key);
        return Task.CompletedTask;
    }

    public Task ClickAsync(WindowTarget target, ClientPoint point, CancellationToken cancellationToken)
    {
        Clicks.Add(point);
        return Task.CompletedTask;
    }
}

public static class MacroPolicyChecks
{
    public static bool HpIntentIsCreatedBelowThreshold()
    {
        var cooldowns = new BabeMacro.Core.Automation.CooldownManager();
        var policy = new BabeMacro.Core.Automation.SelfSustainPolicy(cooldowns);
        var hp = BarWatcherSettings.CreateHpDefault();
        hp.IsEnabled = true;
        hp.ThresholdPercent = 60;
        var intent = policy.Evaluate(hp, 48, shouldTrigger: true, isRecovered: false, DateTimeOffset.UtcNow);
        return intent.Type == ActionIntentType.UseSelfHpPotion;
    }

    public static bool MpIntentIsCreatedBelowThreshold()
    {
        var cooldowns = new BabeMacro.Core.Automation.CooldownManager();
        var policy = new BabeMacro.Core.Automation.SelfSustainPolicy(cooldowns);
        var mp = BarWatcherSettings.CreateMpDefault();
        mp.IsEnabled = true;
        mp.ThresholdPercent = 45;
        var intent = policy.Evaluate(mp, 32, shouldTrigger: true, isRecovered: false, DateTimeOffset.UtcNow);
        return intent.Type == ActionIntentType.UseSelfMpPotion;
    }

    public static bool HighestPriorityIntentWins()
    {
        var resolver = new BabeMacro.Core.Automation.IntentResolver();
        var now = DateTimeOffset.UtcNow;
        var selected = resolver.Resolve(
            [
                new ActionIntent { Type = ActionIntentType.CastAttackSkill, Priority = 100, Key = "1" },
                new ActionIntent { Type = ActionIntentType.UseSelfHpPotion, Priority = 1000, Key = "F1", InterruptsCast = true }
            ],
            now,
            hasCastLock: false);

        return selected.Type == ActionIntentType.UseSelfHpPotion;
    }
}
