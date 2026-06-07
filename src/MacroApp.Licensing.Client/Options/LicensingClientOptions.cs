namespace MacroApp.Licensing.Client.Options;

public sealed class LicensingClientOptions
{
    public Uri ApiBaseUri { get; set; } = new("https://localhost:5001");
    public string AppVersion { get; set; } = "1.0.0";
    public string StorageDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "BabeMacro",
        "license");
    public string SessionFileName { get; set; } = "session.dat";
    public string DeviceKeyFileName { get; set; } = "device-key.dat";
    public TimeSpan RefreshBeforeExpiry { get; set; } = TimeSpan.FromMinutes(2);
    public TimeSpan HeartbeatInterval { get; set; } = TimeSpan.FromMinutes(4);
    public TimeSpan HeartbeatJitter { get; set; } = TimeSpan.FromSeconds(45);
}
