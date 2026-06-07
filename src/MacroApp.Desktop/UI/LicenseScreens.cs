namespace MacroApp.Desktop.UI;

public sealed class LoginWindow
{
    public string Email { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}

public sealed class RegisterWindow
{
    public string Email { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}

public sealed class ActivateLicenseWindow
{
    public string LicenseKey { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}

public sealed class LicenseStatusWindow
{
    public string Plan { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? LastHeartbeatAtUtc { get; set; }
    public bool IsDeviceBound { get; set; }
}
