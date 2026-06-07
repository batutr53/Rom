using BabeMacro.Core.Models;

namespace BabeMacro.Core.Services;

public interface IInputSender
{
    Task SendKeyAsync(WindowTarget target, string key, InputActionPriority priority, CancellationToken cancellationToken);
    Task ClickAsync(WindowTarget target, ClientPoint point, InputActionPriority priority, CancellationToken cancellationToken);
}

public interface IInputActionQueue
{
    Task EnqueueAsync(string name, InputActionPriority priority, Func<CancellationToken, Task> action, CancellationToken cancellationToken);
}

public interface IPartyHealService
{
    bool IsRunning { get; }
    void Start(PartyHealSettings settings, Action<IReadOnlyList<PartyMemberHpStatus>, string> onUpdate);
    Task StopAsync();
}

public interface IPartyBuffService
{
    bool IsRunning { get; }
    void Start(PartyBuffSettings settings, Action<IReadOnlyList<PartyBuffStatus>, string> onUpdate);
    Task StopAsync();
}
