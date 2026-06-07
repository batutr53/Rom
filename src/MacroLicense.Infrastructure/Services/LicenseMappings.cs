namespace MacroLicense.Infrastructure.Services;

internal static class LicenseMappings
{
    public static MacroLicense.Contracts.SharedEnums.LicensePlan ToContract(MacroLicense.Domain.Enums.LicensePlan plan)
    {
        return Enum.Parse<MacroLicense.Contracts.SharedEnums.LicensePlan>(plan.ToString());
    }

    public static MacroLicense.Domain.Enums.LicensePlan ToDomain(MacroLicense.Contracts.SharedEnums.LicensePlan plan)
    {
        return Enum.Parse<MacroLicense.Domain.Enums.LicensePlan>(plan.ToString());
    }

    public static MacroLicense.Contracts.SharedEnums.LicenseKeyStatus ToContract(MacroLicense.Domain.Enums.LicenseKeyStatus status)
    {
        return Enum.Parse<MacroLicense.Contracts.SharedEnums.LicenseKeyStatus>(status.ToString());
    }

    public static MacroLicense.Domain.Enums.DeviceChallengePurpose ToDomain(MacroLicense.Contracts.SharedEnums.DeviceChallengePurpose purpose)
    {
        return Enum.Parse<MacroLicense.Domain.Enums.DeviceChallengePurpose>(purpose.ToString());
    }
}
