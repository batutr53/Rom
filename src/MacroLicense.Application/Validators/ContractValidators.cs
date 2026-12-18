using System.Text.RegularExpressions;
using FluentValidation;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Contracts.SharedEnums;

namespace MacroLicense.Application.Validators;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(12)
            .Matches("[A-Z]").Matches("[a-z]").Matches("[0-9]");
        RuleFor(x => x.DeviceFingerprintHash).Must(BeSha256Like).WithMessage("Device fingerprint hash must be SHA-256 hex or base64.");
        RuleFor(x => x.DevicePublicKeyPem).Must(BePublicKeyPem);
    }

    private static bool BeSha256Like(string value) => ValidationPatterns.IsSha256Like(value);
    private static bool BePublicKeyPem(string value) => ValidationPatterns.IsPublicKeyPem(value);
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().Must(BeLoginIdentifier).WithMessage("Email or admin username is invalid.");
        RuleFor(x => x.Password).NotEmpty();
        RuleFor(x => x.DeviceFingerprintHash).Must(ValidationPatterns.IsSha256Like);
        RuleFor(x => x.DevicePublicKeyPem).Must(ValidationPatterns.IsPublicKeyPem);
    }

    private static bool BeLoginIdentifier(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return value.Contains('@', StringComparison.Ordinal)
            ? Regex.IsMatch(value, "^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$")
            : Regex.IsMatch(value, "^[a-zA-Z0-9._-]{3,64}$");
    }
}

public sealed class StartTrialRequestValidator : AbstractValidator<StartTrialRequest>
{
    public StartTrialRequestValidator()
    {
        When(x => !string.IsNullOrWhiteSpace(x.Email) || !string.IsNullOrWhiteSpace(x.Password), () =>
        {
            RuleFor(x => x.Email).NotEmpty().EmailAddress();
            RuleFor(x => x.Password).NotEmpty().MinimumLength(12);
        });

        RuleFor(x => x.DeviceFingerprintHash).Must(ValidationPatterns.IsSha256Like);
        RuleFor(x => x.DevicePublicKeyPem).Must(ValidationPatterns.IsPublicKeyPem);
        RuleFor(x => x.AppVersion).NotEmpty().MaximumLength(64);
    }
}

public sealed class ActivateLicenseRequestValidator : AbstractValidator<ActivateLicenseRequest>
{
    public ActivateLicenseRequestValidator()
    {
        RuleFor(x => x.LicenseKey).NotEmpty().Matches("^BMK-[A-Z0-9]+-[A-Z0-9]+-[A-Z0-9]+$");
        RuleFor(x => x.DeviceFingerprintHash).Must(ValidationPatterns.IsSha256Like);
        RuleFor(x => x.DevicePublicKeyPem).Must(ValidationPatterns.IsPublicKeyPem);
        RuleFor(x => x.ChallengeNonce).MinimumLength(22);
        RuleFor(x => x.Signature).NotEmpty();
    }
}

public sealed class ValidateLicenseRequestValidator : AbstractValidator<ValidateLicenseRequest>
{
    public ValidateLicenseRequestValidator()
    {
        RuleFor(x => x.LicenseId).NotEmpty();
        RuleFor(x => x.DeviceId).NotEmpty();
        RuleFor(x => x.DeviceFingerprintHash).Must(ValidationPatterns.IsSha256Like);
        RuleFor(x => x.Nonce).MinimumLength(22);
        RuleFor(x => x.Signature).NotEmpty();
    }
}

public sealed class HeartbeatRequestValidator : AbstractValidator<HeartbeatRequest>
{
    public HeartbeatRequestValidator()
    {
        RuleFor(x => x.LicenseId).NotEmpty();
        RuleFor(x => x.DeviceId).NotEmpty();
        RuleFor(x => x.SessionToken).NotEmpty();
        RuleFor(x => x.Nonce).MinimumLength(22);
        RuleFor(x => x.Signature).NotEmpty();
    }
}

public sealed class GenerateLicenseKeysRequestValidator : AbstractValidator<GenerateLicenseKeysRequest>
{
    public GenerateLicenseKeysRequestValidator()
    {
        RuleFor(x => x.Plan).Must(plan => plan is LicensePlan.Paid7Days or LicensePlan.Paid15Days or LicensePlan.Paid30Days);
        RuleFor(x => x.Count).InclusiveBetween(1, 1000);
        RuleFor(x => x.Notes).MaximumLength(512);
    }
}

internal static partial class ValidationPatterns
{
    private static readonly Regex Sha256Hex = new("^[A-Fa-f0-9]{64}$", RegexOptions.Compiled);
    private static readonly Regex Base64Hash = new("^[A-Za-z0-9+/]{43}=|[A-Za-z0-9_-]{43}$", RegexOptions.Compiled);

    public static bool IsSha256Like(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return Sha256Hex.IsMatch(value) || Base64Hash.IsMatch(value);
    }

    public static bool IsPublicKeyPem(string value)
    {
        return !string.IsNullOrWhiteSpace(value)
            && value.Contains("BEGIN PUBLIC KEY", StringComparison.Ordinal)
            && value.Contains("END PUBLIC KEY", StringComparison.Ordinal);
    }
}
