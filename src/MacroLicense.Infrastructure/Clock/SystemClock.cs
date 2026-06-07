using MacroLicense.Application.Abstractions;

namespace MacroLicense.Infrastructure.Clock;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
