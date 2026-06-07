namespace MacroLicense.Contracts.SharedEnums;

public enum LicensePlan
{
    Free3Days = 3,
    Paid7Days = 7,
    Paid15Days = 15,
    Paid30Days = 30
}

public enum LicenseStatus
{
    Active = 0,
    Expired = 1,
    Revoked = 2,
    Suspended = 3
}

public enum LicenseKeyStatus
{
    Generated = 0,
    Activated = 1,
    Revoked = 2,
    Expired = 3
}

public enum DeviceChallengePurpose
{
    RegisterDevice = 0,
    ActivateLicense = 1,
    ValidateLicense = 2,
    Heartbeat = 3
}
