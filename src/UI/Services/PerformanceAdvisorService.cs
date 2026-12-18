using BabeMacro.Core.Models;

namespace BabeMacro.UI.Services;

public static class PerformanceAdvisorService
{
    public static PerformanceAdvice Analyze(IReadOnlyCollection<ClientProfile> clients)
    {
        var loops = clients.Select(client => client.Stats.LastLoopMs).Where(value => value > 0).ToList();
        var averageLoop = loops.Count == 0 ? 0 : loops.Average();
        var slowClients = clients
            .Where(client => client.Stats.LastLoopMs >= 140)
            .OrderByDescending(client => client.Stats.LastLoopMs)
            .Select(client => $"{client.Name} {client.Stats.LastLoopMs}ms")
            .Take(5)
            .ToList();
        var enabled = clients.Count(client => client.IsEnabled);
        var highResponse = clients.Count(client => client.PerformanceMode == ClientPerformanceMode.HizliTepki);
        var risk = Math.Clamp((int)Math.Round(averageLoop / 2.0 + slowClients.Count * 12 + Math.Max(0, enabled - 3) * 10 + highResponse * 4), 0, 100);
        var mode = risk >= 70 ? UiPerformanceMode.Akici : risk >= 35 ? UiPerformanceMode.Dengeli : UiPerformanceMode.DetayliIzleme;
        var preset = risk >= 70 ? ClientPerformancePreset.CokluClient : ClientPerformancePreset.DengeliFarm;
        var recommendations = new List<string>();

        if (enabled > 3)
        {
            recommendations.Add("4+ client icin CokluClient presetini ve Akici UI modunu kullan.");
        }

        if (slowClients.Count > 0)
        {
            recommendations.Add("Yavas clientlarda OCR araligini artir, preview aktifligini azalt ve hedef OCR alanini daralt.");
        }

        if (highResponse > 1 && enabled > 2)
        {
            recommendations.Add("Birden fazla HizliTepki client UI surukleme ve capture yukunu artirir; sadece ana clientta kullan.");
        }

        if (recommendations.Count == 0)
        {
            recommendations.Add("Performans normal; detayli izleme veya dengeli mod kullanilabilir.");
        }

        return new PerformanceAdvice(risk, averageLoop, slowClients, mode, preset, recommendations);
    }
}

public sealed record PerformanceAdvice(
    int RiskScore,
    double AverageLoopMs,
    IReadOnlyList<string> SlowClients,
    UiPerformanceMode RecommendedUiMode,
    ClientPerformancePreset RecommendedClientPreset,
    IReadOnlyList<string> Recommendations)
{
    public string Summary => RiskScore >= 70
        ? $"Yuksek risk {RiskScore}/100 - {RecommendedUiMode} + {RecommendedClientPreset}"
        : RiskScore >= 35
            ? $"Orta risk {RiskScore}/100 - {RecommendedUiMode} + {RecommendedClientPreset}"
            : $"Dusuk risk {RiskScore}/100 - {RecommendedUiMode}";
}
