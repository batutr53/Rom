using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using BabeMacro.Core.Models;
using BabeMacro.Core.Services;
using BabeMacro.UI.ViewModels;

namespace BabeMacro.UI.Services;

public static class DiagnosticsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string AppDataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BabeMacro");

    public static string LogDirectory { get; } = Path.Combine(AppDataDirectory, "logs");

    public static string DiagnosticsDirectory { get; } = Path.Combine(AppDataDirectory, "diagnostics");

    public static string CrashDirectory { get; } = Path.Combine(AppDataDirectory, "crashes");

    public static async Task<string> ExportAsync(
        AppProfile profile,
        IProfileStore profileStore,
        LogViewModel log,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(DiagnosticsDirectory);
        var stamp = DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss");
        var zipPath = Path.Combine(DiagnosticsDirectory, $"BabeMacro-diagnostics-{stamp}.zip");
        if (File.Exists(zipPath))
        {
            File.Delete(zipPath);
        }

        await using var stream = File.Create(zipPath);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Create);

        await AddTextAsync(archive, "environment.txt", BuildEnvironment(profileStore), cancellationToken).ConfigureAwait(false);
        await AddTextAsync(archive, "runtime-log.txt", BuildRuntimeLog(log), cancellationToken).ConfigureAwait(false);
        await AddTextAsync(archive, "active-profile.json", JsonSerializer.Serialize(profile, JsonOptions), cancellationToken).ConfigureAwait(false);
        await AddTextAsync(archive, "module-pack-manifest.txt", GameModulePackService.BuildManifestText(), cancellationToken).ConfigureAwait(false);
        await AddTextAsync(archive, "qa-report.txt", BuildQaReport(profile), cancellationToken).ConfigureAwait(false);
        await AddTextAsync(archive, "performance-advice.txt", BuildPerformanceAdvice(profile), cancellationToken).ConfigureAwait(false);

        AddDirectoryFiles(archive, LogDirectory, "logs");
        AddDirectoryFiles(archive, profileStore.ProfilesDirectory, "profiles");
        AddDirectoryFiles(archive, CrashDirectory, "crashes");

        return zipPath;
    }

    public static string WriteCrashReport(string source, Exception exception)
    {
        Directory.CreateDirectory(CrashDirectory);
        var path = Path.Combine(CrashDirectory, $"crash-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.txt");
        File.WriteAllText(path, BuildCrashText(source, exception), Encoding.UTF8);
        return path;
    }

    private static async Task AddTextAsync(ZipArchive archive, string entryName, string content, CancellationToken cancellationToken)
    {
        var entry = archive.CreateEntry(entryName, CompressionLevel.Fastest);
        await using var entryStream = entry.Open();
        await using var writer = new StreamWriter(entryStream, Encoding.UTF8);
        await writer.WriteAsync(content.AsMemory(), cancellationToken).ConfigureAwait(false);
    }

    private static void AddDirectoryFiles(ZipArchive archive, string directory, string entryPrefix)
    {
        if (!Directory.Exists(directory))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly))
        {
            var entryName = $"{entryPrefix}/{Path.GetFileName(file)}";
            archive.CreateEntryFromFile(file, entryName, CompressionLevel.Fastest);
        }
    }

    private static string BuildEnvironment(IProfileStore profileStore)
    {
        var assembly = Assembly.GetEntryAssembly() ?? typeof(DiagnosticsService).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "unknown";

        var builder = new StringBuilder();
        builder.AppendLine("BabeMacro diagnostics");
        builder.AppendLine($"Created: {DateTimeOffset.Now:O}");
        builder.AppendLine($"Version: {version}");
        builder.AppendLine($"OS: {Environment.OSVersion}");
        builder.AppendLine($".NET: {Environment.Version}");
        builder.AppendLine($"BaseDirectory: {AppContext.BaseDirectory}");
        builder.AppendLine($"CurrentDirectory: {Directory.GetCurrentDirectory()}");
        builder.AppendLine($"ProfilesDirectory: {profileStore.ProfilesDirectory}");
        builder.AppendLine($"LogDirectory: {LogDirectory}");
        builder.AppendLine($"MachineName: {Environment.MachineName}");
        builder.AppendLine($"ProcessorCount: {Environment.ProcessorCount}");
        builder.AppendLine($"Is64BitProcess: {Environment.Is64BitProcess}");
        return builder.ToString();
    }

    private static string BuildRuntimeLog(LogViewModel log)
    {
        var builder = new StringBuilder();
        foreach (var entry in log.SnapshotEntries().OrderBy(entry => entry.Time))
        {
            builder.AppendLine($"{entry.Time:O}\t{entry.Level}\t{entry.Source}\t{entry.Message}");
        }

        return builder.ToString();
    }

    private static string BuildQaReport(AppProfile profile)
    {
        var module = GameModuleCatalog.Modules.FirstOrDefault(item => string.Equals(item.Id, profile.GameModuleId, StringComparison.OrdinalIgnoreCase))
            ?? GameModuleCatalog.Default;
        return MacroQaService.BuildReportText(MacroQaService.Analyze(profile, module));
    }

    private static string BuildPerformanceAdvice(AppProfile profile)
    {
        var advice = PerformanceAdvisorService.Analyze(profile.Clients);
        var builder = new StringBuilder();
        builder.AppendLine("BabeMacro performance advice");
        builder.AppendLine($"Risk: {advice.RiskScore}/100");
        builder.AppendLine($"AverageLoopMs: {advice.AverageLoopMs:F0}");
        builder.AppendLine($"RecommendedUiMode: {advice.RecommendedUiMode}");
        builder.AppendLine($"RecommendedClientPreset: {advice.RecommendedClientPreset}");
        builder.AppendLine($"SlowClients: {string.Join(", ", advice.SlowClients.DefaultIfEmpty("-"))}");
        foreach (var recommendation in advice.Recommendations)
        {
            builder.AppendLine($"Recommendation: {recommendation}");
        }

        return builder.ToString();
    }

    private static string BuildCrashText(string source, Exception exception)
    {
        var builder = new StringBuilder();
        builder.AppendLine("BabeMacro crash report");
        builder.AppendLine($"Created: {DateTimeOffset.Now:O}");
        builder.AppendLine($"Source: {source}");
        builder.AppendLine(exception.ToString());
        return builder.ToString();
    }
}
