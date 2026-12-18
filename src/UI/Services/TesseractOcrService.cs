using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BabeMacro.Core.Models;
using BabeMacro.Core.Services;
using Tesseract;

namespace BabeMacro.UI.Services;

public sealed partial class TesseractOcrService : ITextOcrService, IDisposable
{
    private const string EnglishDataFileName = "eng.traineddata";
    private const string EmbeddedEnglishDataResource = "BabeMacro.tessdata.eng.traineddata";
    private readonly ILogSink _log;
    private readonly string _dataPath;
    private readonly object _engineGate = new();
    private TesseractEngine? _engine;
    private bool _initializationTried;

    public TesseractOcrService(ILogSink log)
    {
        _log = log;
        _dataPath = ResolveDataPath(log);
    }

    public bool IsAvailable => File.Exists(Path.Combine(_dataPath, EnglishDataFileName));

    public Task<string> ReadTextAsync(CapturedFrame frame, ClientRect area, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetEngine(out var engine))
        {
            return Task.FromResult(string.Empty);
        }

        OcrResult best = default;
        lock (_engineGate)
        {
            foreach (var candidate in BuildCandidates(frame, area))
            {
                using var pix = Pix.LoadFromMemory(candidate.Bytes);
                using var page = engine.Process(pix, candidate.Mode);
                var text = CleanText(page.GetText());
                var score = ScoreResult(text, page.GetMeanConfidence(), candidate.Weight);
                if (score > best.Score)
                {
                    best = new OcrResult(text, score);
                }
            }
        }

        return Task.FromResult(best.Score >= 0.30 ? best.Text : string.Empty);
    }

    public void Dispose()
    {
        lock (_engineGate)
        {
            _engine?.Dispose();
        }
    }

    private bool TryGetEngine(out TesseractEngine engine)
    {
        lock (_engineGate)
        {
            if (_engine is not null)
            {
                engine = _engine;
                return true;
            }

            if (_initializationTried || !IsAvailable)
            {
                engine = null!;
                return false;
            }

            _initializationTried = true;
            try
            {
                _engine = new TesseractEngine(_dataPath, "eng", EngineMode.LstmOnly);
                _engine.SetVariable("tessedit_char_whitelist", "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 -_[]().'+*/=?:,!");
                _engine.SetVariable("classify_bln_numeric_mode", "0");
                _engine.SetVariable("preserve_interword_spaces", "1");
                engine = _engine;
                _log.Info("OCR", $"Tesseract hazir: {_dataPath}");
                return true;
            }
            catch (Exception ex)
            {
                _log.Error("OCR", "Tesseract baslatilamadi", ex);
                engine = null!;
                return false;
            }
        }
    }

    private static string ResolveDataPath(ILogSink log)
    {
        var basePath = Path.Combine(AppContext.BaseDirectory, "tessdata");
        if (HasEnglishData(basePath))
        {
            return basePath;
        }

        var currentPath = Path.Combine(Directory.GetCurrentDirectory(), "tessdata");
        if (HasEnglishData(currentPath))
        {
            return currentPath;
        }

        var localPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BabeMacro",
            "tessdata");

        try
        {
            Directory.CreateDirectory(localPath);
            var targetPath = Path.Combine(localPath, EnglishDataFileName);
            if (!File.Exists(targetPath) || new FileInfo(targetPath).Length == 0)
            {
                using var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedEnglishDataResource);
                if (resource is not null)
                {
                    using var file = File.Create(targetPath);
                    resource.CopyTo(file);
                }
            }

            if (HasEnglishData(localPath))
            {
                return localPath;
            }
        }
        catch (Exception ex)
        {
            log.Error("OCR", "Gomulu OCR dosyasi acilamadi", ex);
        }

        return basePath;
    }

    private static bool HasEnglishData(string path)
    {
        return File.Exists(Path.Combine(path, EnglishDataFileName));
    }

    private static IEnumerable<OcrCandidate> BuildCandidates(CapturedFrame frame, ClientRect area)
    {
        yield return new OcrCandidate(EncodeAreaAsPng(frame, area, scale: 4, OcrImageMode.TextColorMask), PageSegMode.SingleLine, 1.25);
        yield return new OcrCandidate(EncodeAreaAsPng(frame, area, scale: 5, OcrImageMode.TextColorMaskDilated), PageSegMode.SingleLine, 1.20);
        yield return new OcrCandidate(EncodeAreaAsPng(frame, area, scale: 4, OcrImageMode.BrightTextOnWhite), PageSegMode.SingleLine, 1.05);
        yield return new OcrCandidate(EncodeAreaAsPng(frame, area, scale: 4, OcrImageMode.BrightTextOnWhite), PageSegMode.SingleWord, 0.95);
        yield return new OcrCandidate(EncodeAreaAsPng(frame, area, scale: 4, OcrImageMode.TextColorMaskDilated), PageSegMode.SingleBlock, 0.92);
        yield return new OcrCandidate(EncodeAreaAsPng(frame, area, scale: 3, OcrImageMode.BrightTextOnWhite), PageSegMode.SparseText, 0.88);
        yield return new OcrCandidate(EncodeAreaAsPng(frame, area, scale: 3, OcrImageMode.Grayscale), PageSegMode.SingleLine, 0.75);
        yield return new OcrCandidate(EncodeAreaAsPng(frame, area, scale: 2, OcrImageMode.Color), PageSegMode.SingleLine, 0.60);
    }

    private static byte[] EncodeAreaAsPng(CapturedFrame frame, ClientRect area, int scale, OcrImageMode mode)
    {
        var rect = area.Clamp(new ClientSize(frame.Width, frame.Height));
        var padding = mode is OcrImageMode.TextColorMask or OcrImageMode.TextColorMaskDilated or OcrImageMode.BrightTextOnWhite ? 4 : 1;
        var paddedWidth = rect.Width + padding * 2;
        var paddedHeight = rect.Height + padding * 2;
        var stride = paddedWidth * 4;
        var pixels = new byte[stride * paddedHeight];
        Array.Fill<byte>(pixels, 255);

        for (var y = 0; y < rect.Height; y++)
        {
            var sourceOffset = ((rect.Y + y) * frame.Stride) + rect.X * 4;
            var targetOffset = ((y + padding) * stride) + padding * 4;
            frame.Pixels.Slice(sourceOffset, rect.Width * 4).CopyTo(pixels.AsSpan(targetOffset, rect.Width * 4));
        }

        ApplyPreprocessing(pixels, paddedWidth, paddedHeight, stride, mode);

        var source = BitmapSource.Create(
            paddedWidth,
            paddedHeight,
            96,
            96,
            PixelFormats.Bgra32,
            null,
            pixels,
            stride);

        BitmapSource bitmap = source;
        if (scale > 1)
        {
            var transformed = new TransformedBitmap(source, new ScaleTransform(scale, scale));
            transformed.Freeze();
            bitmap = transformed;
        }

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static void ApplyPreprocessing(byte[] pixels, int width, int height, int stride, OcrImageMode mode)
    {
        if (mode == OcrImageMode.Color)
        {
            return;
        }

        if (mode == OcrImageMode.Grayscale)
        {
            for (var i = 0; i < pixels.Length; i += 4)
            {
                var blue = pixels[i];
                var green = pixels[i + 1];
                var red = pixels[i + 2];
                var gray = ToGray(red, green, blue);

                pixels[i] = gray;
                pixels[i + 1] = gray;
                pixels[i + 2] = gray;
                pixels[i + 3] = 255;
            }

            return;
        }

        var mask = new bool[width * height];
        for (var y = 0; y < height; y++)
        {
            var row = y * stride;
            for (var x = 0; x < width; x++)
            {
                var offset = row + x * 4;
                var blue = pixels[offset];
                var green = pixels[offset + 1];
                var red = pixels[offset + 2];
                mask[(y * width) + x] = mode switch
                {
                    OcrImageMode.TextColorMask or OcrImageMode.TextColorMaskDilated => IsLikelyGameText(red, green, blue),
                    OcrImageMode.BrightTextOnWhite => ToGray(red, green, blue) >= 135,
                    _ => false
                };
            }
        }

        if (mode == OcrImageMode.TextColorMaskDilated)
        {
            mask = Dilate(mask, width, height);
        }

        for (var y = 0; y < height; y++)
        {
            var row = y * stride;
            for (var x = 0; x < width; x++)
            {
                var value = mask[(y * width) + x] ? (byte)0 : (byte)255;
                var offset = row + x * 4;
                pixels[offset] = value;
                pixels[offset + 1] = value;
                pixels[offset + 2] = value;
                pixels[offset + 3] = 255;
            }
        }
    }

    private static bool[] Dilate(bool[] source, int width, int height)
    {
        var target = new bool[source.Length];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var found = false;
                for (var dy = -1; dy <= 1 && !found; dy++)
                {
                    var yy = y + dy;
                    if (yy < 0 || yy >= height)
                    {
                        continue;
                    }

                    for (var dx = -1; dx <= 1; dx++)
                    {
                        var xx = x + dx;
                        if (xx >= 0 && xx < width && source[(yy * width) + xx])
                        {
                            found = true;
                            break;
                        }
                    }
                }

                target[(y * width) + x] = found;
            }
        }

        return target;
    }

    private static byte ToGray(byte red, byte green, byte blue)
    {
        return (byte)((red * 0.30) + (green * 0.59) + (blue * 0.11));
    }

    private static bool IsLikelyGameText(byte red, byte green, byte blue)
    {
        var max = Math.Max(red, Math.Max(green, blue));
        var min = Math.Min(red, Math.Min(green, blue));
        var saturation = max - min;
        var gray = ToGray(red, green, blue);

        var yellowName = red >= 145 && green >= 115 && blue <= 150 && red + green >= blue * 2;
        var redName = red >= 135 && green <= 125 && blue <= 135 && red - Math.Max(green, blue) >= 35;
        var whiteName = gray >= 165 && min >= 105;
        var saturatedName = max >= 135 && saturation >= 45 && gray >= 105;
        return yellowName || redName || whiteName || saturatedName;
    }

    private static string CleanText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var cleaned = UnsupportedCharactersRegex().Replace(text, " ");
        cleaned = WhitespaceRegex().Replace(cleaned.Trim(), " ");
        cleaned = LevelPrefixRegex().Replace(cleaned, string.Empty);
        cleaned = WhitespaceRegex().Replace(cleaned.Trim(), " ");
        cleaned = TrimNoiseRegex().Replace(cleaned, string.Empty);
        return cleaned.Length > 42 ? cleaned[..42].Trim() : cleaned;
    }

    private static double ScoreResult(string text, float confidence, double candidateWeight)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        var letters = text.Count(char.IsLetter);
        var digits = text.Count(char.IsDigit);
        var useful = letters + digits;
        var mathLike = digits >= 2 && text.Any(ch => ch is '+' or '*' or '/' or '=' or '?');
        if ((!mathLike && letters < 2) || useful < 2)
        {
            return 0;
        }

        var confidenceScore = confidence > 1 ? confidence / 100.0 : confidence;
        confidenceScore = Math.Clamp(confidenceScore, 0, 1);
        var usefulRatio = useful / (double)Math.Max(1, text.Length);
        var lengthScore = Math.Clamp(useful / 8.0, 0.35, 1.0);
        var noisePenalty = text.Count(ch => !char.IsLetterOrDigit(ch) && ch is not (' ' or '-' or '_' or '+' or '*' or '/' or '=' or '?' or ':' or ',' or '!')) * 0.12;
        return Math.Max(0, ((confidenceScore * 0.62) + (usefulRatio * 0.25) + (lengthScore * 0.13) - noisePenalty) * candidateWeight);
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"[^A-Za-z0-9 \-_\[\]\(\)'.\+\*/=\?:,!]")]
    private static partial Regex UnsupportedCharactersRegex();

    [GeneratedRegex(@"^\s*[\[\(]?\s*(?:lv|lvl|level|lev|l)\s*[\.\-:]?\s*\d{1,3}\s*[\]\)]?\s*", RegexOptions.IgnoreCase)]
    private static partial Regex LevelPrefixRegex();

    [GeneratedRegex(@"^[^A-Za-z0-9]+|[^A-Za-z0-9]+$")]
    private static partial Regex TrimNoiseRegex();

    private readonly record struct OcrCandidate(byte[] Bytes, PageSegMode Mode, double Weight);

    private readonly record struct OcrResult(string Text, double Score);

    private enum OcrImageMode
    {
        Color,
        Grayscale,
        BrightTextOnWhite,
        TextColorMask,
        TextColorMaskDilated
    }
}
