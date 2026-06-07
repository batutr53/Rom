namespace MacroLicense.Domain.Enums;

public enum LicenseType
{
    FreeTrial = 0,
    Paid = 1
}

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

public enum AuditSeverity
{
    Info = 0,
    Warning = 1,
    Critical = 2
}

public enum DeviceChallengePurpose
{
    RegisterDevice = 0,
    ActivateLicense = 1,
    ValidateLicense = 2,
    Heartbeat = 3
}
