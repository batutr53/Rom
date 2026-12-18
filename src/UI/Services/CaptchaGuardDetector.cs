using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using BabeMacro.Core.Models;
using BabeMacro.Core.Services;

namespace BabeMacro.UI.Services;

public static partial class CaptchaGuardDetector
{
    public static async Task<CaptchaGuardDetection> DetectAsync(
        ITextOcrService ocr,
        CapturedFrame frame,
        CaptchaGuardSettings settings,
        CancellationToken cancellationToken)
    {
        if (!settings.IsEnabled)
        {
            return CaptchaGuardDetection.None;
        }

        if (!ocr.IsAvailable)
        {
            return CaptchaGuardDetection.OcrUnavailable;
        }

        var area = settings.Area.IsEmpty
            ? new ClientRect(0, 0, frame.Width, frame.Height)
            : settings.Area.Clamp(new ClientSize(frame.Width, frame.Height));

        var text = await ocr.ReadTextAsync(frame, area, cancellationToken).ConfigureAwait(false);
        return AnalyzeText(text, settings.Keywords, settings.MinimumTextLength);
    }

    public static CaptchaGuardDetection AnalyzeText(string text, string keywords, int minimumTextLength = 1)
    {
        var normalized = Normalize(text);
        if (normalized.Length == 0)
        {
            return CaptchaGuardDetection.NoneWithText(text);
        }

        if (normalized.Length < Math.Clamp(minimumTextLength, 1, 32))
        {
            return CaptchaGuardDetection.NoneWithText(text);
        }

        foreach (var keyword in ParseKeywords(keywords))
        {
            var normalizedKeyword = Normalize(keyword);
            if (normalizedKeyword.Length > 0 && normalized.Contains(normalizedKeyword, StringComparison.Ordinal))
            {
                return CaptchaGuardDetection.Detected(text, keyword, IsMathLike(normalized));
            }
        }

        if (IsMathLike(normalized) && LooksLikeVerificationContext(normalized))
        {
            return CaptchaGuardDetection.Detected(text, "math-check", isMathLike: true);
        }

        return CaptchaGuardDetection.NoneWithText(text);
    }

    private static IEnumerable<string> ParseKeywords(string keywords)
    {
        return keywords
            .Split([';', ',', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .DefaultIfEmpty("mekanik");
    }

    private static bool LooksLikeVerificationContext(string normalized)
    {
        return normalized.Contains("=", StringComparison.Ordinal)
            || normalized.Contains("sonuc", StringComparison.Ordinal)
            || normalized.Contains("cevap", StringComparison.Ordinal)
            || normalized.Contains("kod", StringComparison.Ordinal)
            || normalized.Contains("dogrulama", StringComparison.Ordinal)
            || normalized.Contains("security", StringComparison.Ordinal)
            || normalized.Contains("verification", StringComparison.Ordinal);
    }

    private static bool IsMathLike(string normalized)
    {
        return MathExpressionRegex().IsMatch(normalized);
    }

    private static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var formD = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(formD.Length);
        foreach (var character in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            builder.Append(char.ToLowerInvariant(character));
        }

        return builder
            .ToString()
            .Normalize(NormalizationForm.FormC)
            .Replace('ı', 'i')
            .Replace('ğ', 'g')
            .Replace('ü', 'u')
            .Replace('ş', 's')
            .Replace('ö', 'o')
            .Replace('ç', 'c');
    }

    [GeneratedRegex(@"\b\d{1,3}\s*(?:\+|\-|\*|x|/)\s*\d{1,3}\b", RegexOptions.IgnoreCase)]
    private static partial Regex MathExpressionRegex();
}

public readonly record struct CaptchaGuardDetection(
    bool IsDetected,
    bool IsOcrUnavailable,
    bool IsMathLike,
    string Text,
    string MatchedSignal)
{
    public static CaptchaGuardDetection None { get; } = new(false, false, false, string.Empty, string.Empty);
    public static CaptchaGuardDetection OcrUnavailable { get; } = new(false, true, false, string.Empty, string.Empty);

    public static CaptchaGuardDetection NoneWithText(string text) => new(false, false, false, text, string.Empty);

    public static CaptchaGuardDetection Detected(string text, string matchedSignal, bool isMathLike)
    {
        return new(true, false, isMathLike, text, matchedSignal);
    }
}
