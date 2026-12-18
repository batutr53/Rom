using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace BabeMacro.UI.Services;

public sealed class UpdateManifestService
{
    private const string ManifestEnvironmentVariable = "BABEMACRO_UPDATE_MANIFEST";
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(8)
    };

    public string CurrentVersion { get; } = ResolveCurrentVersion();

    public async Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken)
    {
        var source = ResolveManifestSource();
        if (string.IsNullOrWhiteSpace(source))
        {
            return UpdateCheckResult.NotConfigured(CurrentVersion);
        }

        try
        {
            var json = await ReadManifestAsync(source, cancellationToken).ConfigureAwait(false);
            var manifest = JsonSerializer.Deserialize<UpdateManifest>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (manifest is null || string.IsNullOrWhiteSpace(manifest.Version))
            {
                return UpdateCheckResult.Failed(CurrentVersion, source, "Manifest okunamadi.");
            }

            var updateAvailable = CompareVersions(manifest.Version, CurrentVersion) > 0;
            return new UpdateCheckResult(
                CurrentVersion,
                source,
                manifest,
                updateAvailable,
                false,
                updateAvailable ? $"Yeni surum hazir: {manifest.Version}" : $"Guncel surum: {CurrentVersion}");
        }
        catch (Exception ex)
        {
            return UpdateCheckResult.Failed(CurrentVersion, source, ex.Message);
        }
    }

    public static bool TryOpenPackage(UpdateManifest? manifest)
    {
        if (manifest is null || string.IsNullOrWhiteSpace(manifest.PackageUrl))
        {
            return false;
        }

        Process.Start(new ProcessStartInfo(manifest.PackageUrl)
        {
            UseShellExecute = true
        });
        return true;
    }

    public async Task<PreparedUpdateResult> DownloadAndPrepareAsync(UpdateManifest manifest, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(manifest.PackageUrl))
        {
            return PreparedUpdateResult.Failed("Manifestte paket adresi yok.");
        }

        Directory.CreateDirectory(UpdateDirectories.StagingDirectory);
        var fileName = $"BabeMacro-{manifest.Version}.exe";
        var packagePath = Path.Combine(UpdateDirectories.StagingDirectory, fileName);

        if (!File.Exists(packagePath) || !MatchesHash(packagePath, manifest.Sha256))
        {
            await DownloadFileAsync(manifest.PackageUrl, packagePath, cancellationToken).ConfigureAwait(false);
        }

        if (!MatchesHash(packagePath, manifest.Sha256))
        {
            return PreparedUpdateResult.Failed("Indirilen paket SHA256 dogrulamayi gecemedi.");
        }

        var currentExe = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName ?? string.Empty;
        if (string.IsNullOrWhiteSpace(currentExe) || !File.Exists(currentExe))
        {
            return PreparedUpdateResult.Failed("Calisan uygulama dosyasi bulunamadi.");
        }

        var helperPath = CreateUpdateHelper(packagePath, currentExe, Process.GetCurrentProcess().Id);
        return new PreparedUpdateResult(true, packagePath, helperPath, "Guncelleme indirildi ve kuruluma hazir.");
    }

    public static bool TryRunPreparedUpdate(PreparedUpdateResult result)
    {
        if (!result.IsReady || string.IsNullOrWhiteSpace(result.HelperScriptPath) || !File.Exists(result.HelperScriptPath))
        {
            return false;
        }

        Process.Start(new ProcessStartInfo("powershell.exe")
        {
            UseShellExecute = true,
            Arguments = $"-ExecutionPolicy Bypass -File \"{result.HelperScriptPath}\""
        });
        return true;
    }

    private static async Task<string> ReadManifestAsync(string source, CancellationToken cancellationToken)
    {
        if (Uri.TryCreate(source, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return await Http.GetStringAsync(uri, cancellationToken).ConfigureAwait(false);
        }

        return await File.ReadAllTextAsync(source, cancellationToken).ConfigureAwait(false);
    }

    private static async Task DownloadFileAsync(string source, string targetPath, CancellationToken cancellationToken)
    {
        var tempPath = $"{targetPath}.{Guid.NewGuid():N}.tmp";
        try
        {
            if (Uri.TryCreate(source, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                await using var input = await Http.GetStreamAsync(uri, cancellationToken).ConfigureAwait(false);
                await using var output = File.Create(tempPath);
                await input.CopyToAsync(output, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                File.Copy(source, tempPath, overwrite: true);
            }

            File.Move(tempPath, targetPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static bool MatchesHash(string path, string expectedSha256)
    {
        if (string.IsNullOrWhiteSpace(expectedSha256))
        {
            return true;
        }

        if (!File.Exists(path))
        {
            return false;
        }

        using var stream = File.OpenRead(path);
        var hash = Convert.ToHexString(SHA256.HashData(stream));
        return string.Equals(hash, expectedSha256, StringComparison.OrdinalIgnoreCase);
    }

    private static string CreateUpdateHelper(string packagePath, string currentExe, int processId)
    {
        Directory.CreateDirectory(UpdateDirectories.HelperDirectory);
        Directory.CreateDirectory(UpdateDirectories.BackupDirectory);
        var helperPath = Path.Combine(UpdateDirectories.HelperDirectory, $"install-update-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.ps1");
        var backupPath = Path.Combine(UpdateDirectories.BackupDirectory, $"BabeMacro-backup-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.exe");
        var script = $$"""
$ErrorActionPreference = "Stop"
$packagePath = "{{EscapePowerShell(packagePath)}}"
$currentExe = "{{EscapePowerShell(currentExe)}}"
$backupPath = "{{EscapePowerShell(backupPath)}}"
$processId = {{processId}}

try {
    Wait-Process -Id $processId -Timeout 45
} catch {
}

try {
    if (Test-Path -LiteralPath $currentExe) {
        Copy-Item -LiteralPath $currentExe -Destination $backupPath -Force
    }

    Copy-Item -LiteralPath $packagePath -Destination $currentExe -Force
    Start-Process -FilePath $currentExe
} catch {
    if ((Test-Path -LiteralPath $backupPath) -and (Test-Path -LiteralPath $currentExe)) {
        Copy-Item -LiteralPath $backupPath -Destination $currentExe -Force
        Start-Process -FilePath $currentExe
    }

    throw
}
""";
        File.WriteAllText(helperPath, script);
        return helperPath;
    }

    private static string EscapePowerShell(string value) => value.Replace("`", "``").Replace("\"", "`\"");

    private static string ResolveManifestSource()
    {
        var configured = Environment.GetEnvironmentVariable(ManifestEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured;
        }

        foreach (var candidate in EnumerateLocalManifestCandidates())
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return string.Empty;
    }

    private static IEnumerable<string> EnumerateLocalManifestCandidates()
    {
        yield return Path.Combine(AppContext.BaseDirectory, "update", "latest.json");
        yield return Path.Combine(AppContext.BaseDirectory, "latest.json");

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        for (var index = 0; directory is not null && index < 6; index++, directory = directory.Parent)
        {
            yield return Path.Combine(directory.FullName, "build", "update", "latest.json");
            yield return Path.Combine(directory.FullName, "dist", "latest.json");
        }
    }

    private static string ResolveCurrentVersion()
    {
        var assembly = Assembly.GetEntryAssembly() ?? typeof(UpdateManifestService).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "0.0.0";
        return StripBuildMetadata(version);
    }

    private static int CompareVersions(string left, string right)
    {
        if (Version.TryParse(StripBuildMetadata(left), out var leftVersion)
            && Version.TryParse(StripBuildMetadata(right), out var rightVersion))
        {
            return leftVersion.CompareTo(rightVersion);
        }

        return string.Compare(left, right, StringComparison.OrdinalIgnoreCase);
    }

    private static string StripBuildMetadata(string version)
    {
        var clean = version.Split('+', StringSplitOptions.TrimEntries)[0];
        return clean.Split('-', StringSplitOptions.TrimEntries)[0];
    }
}

public static class UpdateDirectories
{
    public static string RootDirectory { get; } = Path.Combine(DiagnosticsService.AppDataDirectory, "updates");
    public static string StagingDirectory { get; } = Path.Combine(RootDirectory, "staging");
    public static string HelperDirectory { get; } = Path.Combine(RootDirectory, "helpers");
    public static string BackupDirectory { get; } = Path.Combine(RootDirectory, "backups");
}

public sealed record UpdateManifest
{
    public string Version { get; init; } = string.Empty;
    public string Channel { get; init; } = "local";
    public string PackageUrl { get; init; } = string.Empty;
    public string ManifestUrl { get; init; } = string.Empty;
    public string Sha256 { get; init; } = string.Empty;
    public long SizeBytes { get; init; }
    public DateTimeOffset? ReleasedAtUtc { get; init; }
    public IReadOnlyList<string> Notes { get; init; } = [];
}

public sealed record UpdateCheckResult(
    string CurrentVersion,
    string ManifestSource,
    UpdateManifest? Manifest,
    bool IsUpdateAvailable,
    bool IsFailure,
    string Message)
{
    public static UpdateCheckResult NotConfigured(string currentVersion) => new(
        currentVersion,
        string.Empty,
        null,
        false,
        false,
        "Guncelleme manifesti tanimli degil.");

    public static UpdateCheckResult Failed(string currentVersion, string source, string message) => new(
        currentVersion,
        source,
        null,
        false,
        true,
        $"Guncelleme kontrolu basarisiz: {message}");
}

public sealed record PreparedUpdateResult(
    bool IsReady,
    string PackagePath,
    string HelperScriptPath,
    string Message)
{
    public static PreparedUpdateResult Failed(string message) => new(false, string.Empty, string.Empty, message);
}
