using MacroLicense.Contracts.SharedEnums;

namespace MacroApp.Licensing.Client.SessionManager;

public sealed record ClientLicenseSession(
    Guid LicenseId,
    Guid DeviceId,
    LicensePlan Plan,
    DateTimeOffset LicenseExpiresAtUtc,
    string SessionToken,
    DateTimeOffset SessionExpiresAtUtc,
    DateTimeOffset OfflineGraceUntilUtc,
    int? MaxClients,
    bool UnlimitedClients,
    DateTimeOffset? UnlimitedClientsUntilUtc,
    IReadOnlyList<string> Features,
    DateTimeOffset ServerTimeUtc,
    DateTimeOffset SavedAtUtc)
{
    public bool IsOnlineSessionValid(DateTimeOffset nowUtc) => SessionExpiresAtUtc > nowUtc;
    public bool IsWithinOfflineGrace(DateTimeOffset nowUtc) => OfflineGraceUntilUtc > nowUtc;
    public int EffectiveMaxClients(DateTimeOffset nowUtc) => UnlimitedClients && (UnlimitedClientsUntilUtc is null || UnlimitedClientsUntilUtc > nowUtc)
        ? int.MaxValue
        : MaxClients ?? 3;
}
