namespace MacroLicense.Contracts.RequestResponseContracts;

public sealed record ApiErrorResponse(string Code, string Message, string? CorrelationId = null);

public sealed record DeviceInfoDto(
    string DeviceName,
    string OsVersion,
    string AppVersion);

public sealed record LicenseFeatureSet(IReadOnlyList<string> Features)
{
    public static LicenseFeatureSet DefaultMacroFeatures { get; } = new(new[]
    {
        "Macro.Start",
        "AutoHpMp",
        "AutoAttack",
        "PartyHeal",
        "PartyBuff"
    });
}
