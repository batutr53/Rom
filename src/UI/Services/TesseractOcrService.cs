using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Rom.Core.Models;
using Rom.Core.Services;
using Tesseract;

namespace Rom.UI.Services;

public sealed partial class TesseractOcrService : ITextOcrService, IDisposable
{
    private readonly ILogSink _log;
    private readonly string _dataPath;
    private readonly object _engineGate = new();
    private TesseractEngine? _engine;
    private bool _initializationTried;

    public TesseractOcrService(ILogSink log)
    {
        _log = log;
        _dataPath = Path.Combine(AppContext.BaseDirectory, "tessdata");
        if (!Directory.Exists(_dataPath))
        {
            _dataPath = Path.Combine(Directory.GetCurrentDirectory(), "tessdata");
        }
    }

    public bool IsAvailable => File.Exists(Path.Combine(_dataPath, "eng.traineddata"));

    public Task<string> ReadTextAsync(CapturedFrame frame, ClientRect area, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryGetEngine(out var engine))
        {
            return Task.FromResult(string.Empty);
        }

        lock (_engineGate)
        {
            foreach (var candidate in BuildCandidates(frame, area))
            {
                using var pix = Pix.LoadFromMemory(candidate.Bytes);
                using var page = engine.Process(pix, candidate.Mode);
                var text = CleanText(page.GetText());
                if (!string.IsNullOrWhiteSpace(text) && text.Length >= 2)
                {
                    return Task.FromResult(text);
                }
            }
        }

        return Task.FromResult(string.Empty);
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
                _engine.SetVariable("tessedit_char_whitelist", "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 -_[]().'");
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

    private static IEnumerable<OcrCandidate> BuildCandidates(CapturedFrame frame, ClientRect area)
    {
        yield return new OcrCandidate(EncodeAreaAsPng(frame, area, scale: 3, grayscale: true, highContrast: true), PageSegMode.SingleLine);
        yield return new OcrCandidate(EncodeAreaAsPng(frame, area, scale: 3, grayscale: true, highContrast: false), PageSegMode.SingleLine);
        yield return new OcrCandidate(EncodeAreaAsPng(frame, area, scale: 2, grayscale: false, highContrast: false), PageSegMode.SingleLine);
        yield return new OcrCandidate(EncodeAreaAsPng(frame, area, scale: 3, grayscale: true, highContrast: true), PageSegMode.SingleWord);
    }

    private static byte[] EncodeAreaAsPng(CapturedFrame frame, ClientRect area, int scale, bool grayscale, bool highContrast)
    {
        var rect = area.Clamp(new ClientSize(frame.Width, frame.Height));
        var stride = rect.Width * 4;
        var pixels = new byte[stride * rect.Height];

        for (var y = 0; y < rect.Height; y++)
        {
            var sourceOffset = ((rect.Y + y) * frame.Stride) + rect.X * 4;
            var targetOffset = y * stride;
            frame.Pixels.Slice(sourceOffset, stride).CopyTo(pixels.AsSpan(targetOffset, stride));
        }

        if (grayscale)
        {
            for (var i = 0; i < pixels.Length; i += 4)
            {
                var blue = pixels[i];
                var green = pixels[i + 1];
                var red = pixels[i + 2];
                var gray = (byte)((red * 0.30) + (green * 0.59) + (blue * 0.11));
                if (highContrast)
                {
                    gray = gray >= 112 ? (byte)255 : (byte)0;
                }

                pixels[i] = gray;
                pixels[i + 1] = gray;
                pixels[i + 2] = gray;
                pixels[i + 3] = 255;
            }
        }

        var source = BitmapSource.Create(
            rect.Width,
            rect.Height,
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

    private static string CleanText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        return WhitespaceRegex().Replace(text.Trim(), " ");
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    private readonly record struct OcrCandidate(byte[] Bytes, PageSegMode Mode);
}
