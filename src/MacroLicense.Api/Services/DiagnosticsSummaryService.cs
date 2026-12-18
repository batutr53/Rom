using System.IO.Compression;
using System.Text.Json;
using MacroLicense.Contracts.RequestResponseContracts;

namespace MacroLicense.Api.Services;

public static class DiagnosticsSummaryService
{
    public static async Task<AdminDiagnosticsSummaryResponse> SummarizeAsync(IFormFile file, CancellationToken cancellationToken)
    {
        await using var input = file.OpenReadStream();
        using var archive = new ZipArchive(input, ZipArchiveMode.Read, leaveOpen: false);

        var environment = await ReadEntryAsync(archive, "environment.txt", cancellationToken).ConfigureAwait(false);
        var runtimeLog = await ReadEntryAsync(archive, "runtime-log.txt", cancellationToken).ConfigureAwait(false);
        var profileJson = await ReadEntryAsync(archive, "active-profile.json", cancellationToken).ConfigureAwait(false);
        var qaReport = await ReadEntryAsync(archive, "qa-report.txt", cancellationToken).ConfigureAwait(false);
        var performanceAdvice = await ReadEntryAsync(archive, "performance-advice.txt", cancellationToken).ConfigureAwait(false);

        var profile = ParseProfile(profileJson);
        var errors = runtimeLog
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => line.Contains("\tError\t", StringComparison.OrdinalIgnoreCase)
                || line.Contains("\tWarning\t", StringComparison.OrdinalIgnoreCase))
            .Reverse()
            .Take(8)
            .Reverse()
            .ToList();

        var enabledWithoutTarget = profile.Clients.Count(client => client.IsEnabled && !client.HasTarget);
        var issues = BuildIssues(environment, profile, errors, enabledWithoutTarget);
        var recommendations = BuildRecommendations(profile, errors, enabledWithoutTarget);
        var qaScore = ReadScore(qaReport, "Score");
        var qaWarnings = ReadQaWarnings(qaReport);
        var performanceRecommendations = ReadPerformanceRecommendations(performanceAdvice);
        var healthScore = Math.Clamp(100 - (errors.Count * 8) - (enabledWithoutTarget * 14) - (issues.Count * 5) - (qaWarnings.Count * 2), 0, 100);
        var classification = Classify(profile, issues, recommendations, errors, qaWarnings, performanceRecommendations, enabledWithoutTarget, healthScore);

        return new AdminDiagnosticsSummaryResponse(
            file.FileName,
            ReadEnvironmentValue(environment, "Version"),
            ReadEnvironmentValue(environment, "OS"),
            ReadEnvironmentValue(environment, "MachineName"),
            profile.Name,
            $"{profile.GameModuleName} ({profile.GameModuleId})",
            profile.Clients.Count,
            profile.Clients.Count(client => client.IsEnabled),
            profile.Clients.Count(client => client.HasTarget),
            errors.Count,
            healthScore,
            qaScore,
            qaWarnings,
            performanceRecommendations,
            errors,
            issues,
            recommendations,
            classification.PrimaryCategory,
            classification.Severity,
            classification.SuggestedAction,
            classification.CustomerReply);
    }

    private static async Task<string> ReadEntryAsync(ZipArchive archive, string entryName, CancellationToken cancellationToken)
    {
        var entry = archive.GetEntry(entryName);
        if (entry is null)
        {
            return string.Empty;
        }

        await using var stream = entry.Open();
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
    }

    private static DiagnosticsProfile ParseProfile(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new DiagnosticsProfile();
        }

        try
        {
            return JsonSerializer.Deserialize<DiagnosticsProfile>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new DiagnosticsProfile();
        }
        catch
        {
            return new DiagnosticsProfile();
        }
    }

    private static string ReadEnvironmentValue(string environment, string key)
    {
        foreach (var line in environment.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var prefix = $"{key}:";
            if (line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return line[prefix.Length..].Trim();
            }
        }

        return "-";
    }

    private static List<string> BuildIssues(string environment, DiagnosticsProfile profile, IReadOnlyList<string> errors, int enabledWithoutTarget)
    {
        var issues = new List<string>();
        if (string.IsNullOrWhiteSpace(environment))
        {
            issues.Add("environment.txt bulunamadi veya bos.");
        }

        if (profile.Clients.Count == 0)
        {
            issues.Add("Aktif profil icinde client kaydi bulunamadi.");
        }

        if (enabledWithoutTarget > 0)
        {
            issues.Add($"{enabledWithoutTarget} aktif client hedef pencereye bagli degil.");
        }

        if (errors.Count > 0)
        {
            issues.Add($"{errors.Count} son hata/uyari kaydi bulundu.");
        }

        return issues;
    }

    private static List<string> BuildRecommendations(DiagnosticsProfile profile, IReadOnlyList<string> errors, int enabledWithoutTarget)
    {
        var recommendations = new List<string>();
        if (enabledWithoutTarget > 0)
        {
            recommendations.Add("Kullaniciya Client sekmesinden Pencere Sec islemini yaptir veya hedefsiz clientlari pasife al.");
        }

        if (profile.Clients.Count >= 4)
        {
            recommendations.Add("Coklu client icin Akilli Performans veya Coklu Client presetini uygula.");
        }

        if (errors.Count > 0)
        {
            recommendations.Add("Runtime log son hata satirlarini destek kaydina ekle ve ayni zaman araligindaki lisans/audit kayitlarini kontrol et.");
        }

        if (recommendations.Count == 0)
        {
            recommendations.Add("Belirgin sorun yok. Profil yedegi aldirip kullanim senaryosunu dogrula.");
        }

        return recommendations;
    }

    private static int ReadScore(string text, string key)
    {
        foreach (var line in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!line.StartsWith($"{key}:", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var raw = line.Split(':', 2)[1].Split('/', 2)[0].Trim();
            if (int.TryParse(raw, out var score))
            {
                return Math.Clamp(score, 0, 100);
            }
        }

        return 0;
    }

    private static IReadOnlyList<string> ReadQaWarnings(string text)
    {
        return text
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => line.Contains("\tWarn\t", StringComparison.OrdinalIgnoreCase) || line.Contains("\tFail\t", StringComparison.OrdinalIgnoreCase))
            .Take(10)
            .ToList();
    }

    private static IReadOnlyList<string> ReadPerformanceRecommendations(string text)
    {
        return text
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => line.StartsWith("Recommendation:", StringComparison.OrdinalIgnoreCase))
            .Select(line => line.Split(':', 2)[1].Trim())
            .Take(10)
            .ToList();
    }

    private static DiagnosticsClassification Classify(
        DiagnosticsProfile profile,
        IReadOnlyList<string> issues,
        IReadOnlyList<string> recommendations,
        IReadOnlyList<string> errors,
        IReadOnlyList<string> qaWarnings,
        IReadOnlyList<string> performanceRecommendations,
        int enabledWithoutTarget,
        int healthScore)
    {
        var text = string.Join(" ", issues.Concat(recommendations).Concat(errors).Concat(qaWarnings).Concat(performanceRecommendations));
        string category;
        string action;

        if (enabledWithoutTarget > 0 || text.Contains("hedef", StringComparison.OrdinalIgnoreCase) || text.Contains("target", StringComparison.OrdinalIgnoreCase))
        {
            category = "Hedef pencere";
            action = "Hedefsiz clientleri pasife al veya kullaniciya Pencere Sec adimini tekrar yaptir.";
        }
        else if (text.Contains("license", StringComparison.OrdinalIgnoreCase) || text.Contains("lisans", StringComparison.OrdinalIgnoreCase) || text.Contains("session", StringComparison.OrdinalIgnoreCase))
        {
            category = "Lisans / oturum";
            action = "Kullanici hesabindaki aktif lisansi, cihaz eslesmesini ve audit log kayitlarini kontrol et.";
        }
        else if (profile.Clients.Count >= 4 || text.Contains("performans", StringComparison.OrdinalIgnoreCase) || text.Contains("loop", StringComparison.OrdinalIgnoreCase) || text.Contains("CPU", StringComparison.OrdinalIgnoreCase))
        {
            category = "Performans";
            action = "Akilli Performans veya Coklu Client presetini uygula, OCR/guard araliklarini artir ve gereksiz clientleri kapat.";
        }
        else if (text.Contains("OCR", StringComparison.OrdinalIgnoreCase) || text.Contains("guard", StringComparison.OrdinalIgnoreCase) || text.Contains("alan", StringComparison.OrdinalIgnoreCase))
        {
            category = "OCR / mekanik guard";
            action = "HP/MP, mob OCR ve mekanik guard alanlarini yeniden sectir; okunabilirlik testini tekrarla.";
        }
        else if (profile.Clients.Count == 0 || text.Contains("profil", StringComparison.OrdinalIgnoreCase))
        {
            category = "Profil";
            action = "Kullaniciya profil import/export ve QA Center oto duzeltme akisini uygulat.";
        }
        else
        {
            category = "Genel kontrol";
            action = "Belirgin sorun yoksa profil yedegi aldir, uygulama surumunu ve kullanim senaryosunu dogrula.";
        }

        var severity = healthScore switch
        {
            < 40 => "Critical",
            < 70 => "High",
            < 90 => "Normal",
            _ => "Low"
        };
        var reply = severity is "Critical" or "High"
            ? $"Diagnostics incelendi. Oncelikli alan: {category}. Lutfen BabeMacro icinde QA/Oto Duzelt'i calistirip {action}"
            : $"Diagnostics temiz gorunuyor. Oncelikli alan: {category}. {action}";

        return new DiagnosticsClassification(category, severity, action, reply);
    }

    private sealed record DiagnosticsClassification(
        string PrimaryCategory,
        string Severity,
        string SuggestedAction,
        string CustomerReply);

    private sealed class DiagnosticsProfile
    {
        public string Name { get; set; } = "-";
        public string GameModuleId { get; set; } = "-";
        public string GameModuleName { get; set; } = "-";
        public List<DiagnosticsClient> Clients { get; set; } = [];
    }

    private sealed class DiagnosticsClient
    {
        public string Name { get; set; } = "-";
        public bool IsEnabled { get; set; }
        public DiagnosticsTarget? Target { get; set; }
        public bool HasTarget => Target?.RootHwnd != 0 && Target?.RenderHwnd != 0;
    }

    private sealed class DiagnosticsTarget
    {
        public long RootHwnd { get; set; }
        public long RenderHwnd { get; set; }
    }
}
