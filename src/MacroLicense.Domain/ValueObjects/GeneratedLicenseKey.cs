using MacroLicense.Domain.Enums;

namespace MacroLicense.Domain.ValueObjects;

public sealed record GeneratedLicenseKey(
    string PlainTextKey,
    string KeyId,
    string SecretHash,
    string Checksum,
    LicensePlan Plan);
