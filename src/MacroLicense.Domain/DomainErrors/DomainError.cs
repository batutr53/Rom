namespace MacroLicense.Domain.DomainErrors;

public sealed record DomainError(string Code, string Message)
{
    public static DomainError TrialAlreadyUsed { get; } = new("TrialAlreadyUsed", "Free trial was already claimed for this device or network.");
    public static DomainError LicenseInvalid { get; } = new("LicenseInvalid", "License is not valid for this device.");
    public static DomainError ReplayDetected { get; } = new("ReplayDetected", "Nonce was already used.");
    public static DomainError SignatureInvalid { get; } = new("SignatureInvalid", "Device signature is invalid.");
}
