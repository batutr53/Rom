using BabeMacro.Core.Models;

namespace BabeMacro.Core.Services;

public interface IWindowTargetingService
{
    IReadOnlyList<WindowCandidate> EnumerateTopLevelWindows();
    WindowTarget ResolveTarget(nint rootHwnd);
    WindowTarget ResolveTargetAtScreenPoint(int screenX, int screenY);
    bool TryGetTargetFromSnapshot(WindowTargetSnapshot snapshot, out WindowTarget target);
}

public interface IInputRouter
{
    InputDispatchMode Mode { get; set; }
    Task SendKeyAsync(WindowTarget target, string key, CancellationToken cancellationToken);
    Task ClickAsync(WindowTarget target, ClientPoint point, CancellationToken cancellationToken);
}

public interface IWindowCaptureService
{
    CapturedFrame Capture(WindowTarget target);
}

public interface IProfileStore
{
    string ProfilesDirectory { get; }
    Task<AppProfile> LoadAsync(string profileName, CancellationToken cancellationToken);
    Task SaveAsync(AppProfile profile, CancellationToken cancellationToken);
}

public interface ICooldownManager
{
    bool Ready(string actionId, DateTimeOffset now);
    void Start(string actionId, TimeSpan duration, DateTimeOffset now);
    TimeSpan Remaining(string actionId, DateTimeOffset now);
}

public interface IResourceReader
{
    int ReadHpPercent(ClientProfile profile, CapturedFrame frame);
    int ReadMpPercent(ClientProfile profile, CapturedFrame frame);
}

public interface IPartyReader
{
    IReadOnlyList<PartyMemberStatus> ReadParty(ClientProfile profile, CapturedFrame frame);
}

public interface ITargetReader
{
    TargetStatus ReadTarget(ClientProfile profile, CapturedFrame frame);
}

public interface ITextOcrService
{
    bool IsAvailable { get; }
    Task<string> ReadTextAsync(CapturedFrame frame, ClientRect area, CancellationToken cancellationToken);
}

public interface IInputAdapter
{
    Task PressKeyAsync(WindowTarget target, string key, CancellationToken cancellationToken);
    Task ClickAsync(WindowTarget target, ClientPoint point, CancellationToken cancellationToken);
}

public interface ILogSink
{
    void Info(string source, string message);
    void Warn(string source, string message);
    void Error(string source, string message, Exception exception);
}

public sealed class CapturedFrame : IDisposable
{
    private readonly byte[] _pixels;

    public CapturedFrame(int width, int height, int stride, byte[] pixels)
    {
        Width = width;
        Height = height;
        Stride = stride;
        _pixels = pixels;
    }

    public int Width { get; }
    public int Height { get; }
    public int Stride { get; }
    public ReadOnlySpan<byte> Pixels => _pixels;

    public RgbColor GetPixel(int x, int y)
    {
        x = Math.Clamp(x, 0, Width - 1);
        y = Math.Clamp(y, 0, Height - 1);
        var offset = (y * Stride) + (x * 4);
        return new RgbColor(_pixels[offset + 2], _pixels[offset + 1], _pixels[offset]);
    }

    public RgbColor Average(ClientRect area)
    {
        var rect = area.Clamp(new ClientSize(Width, Height));
        long r = 0;
        long g = 0;
        long b = 0;
        long count = 0;

        for (var y = rect.Y; y < rect.Bottom; y++)
        {
            var row = y * Stride;
            for (var x = rect.X; x < rect.Right; x++)
            {
                var offset = row + x * 4;
                b += _pixels[offset];
                g += _pixels[offset + 1];
                r += _pixels[offset + 2];
                count++;
            }
        }

        return count == 0
            ? RgbColor.Empty
            : new RgbColor((byte)(r / count), (byte)(g / count), (byte)(b / count));
    }

    public double EstimateFillPercent(ClientRect area, RgbColor fullColor, RgbColor emptyColor, double tolerance)
    {
        var rect = area.Clamp(new ClientSize(Width, Height));
        if (rect.IsEmpty)
        {
            return 0;
        }

        var filledColumns = 0;
        for (var x = rect.X; x < rect.Right; x++)
        {
            var column = Average(new ClientRect(x, rect.Y, 1, rect.Height));
            var distanceToFull = column.DistanceTo(fullColor);
            var distanceToEmpty = column.DistanceTo(emptyColor);
            if (distanceToFull <= tolerance || distanceToFull < distanceToEmpty)
            {
                filledColumns++;
            }
        }

        return filledColumns * 100.0 / rect.Width;
    }

    public double EstimateFillPercentByDominantColor(ClientRect area, RgbColor fullColor, double tolerance)
    {
        var rect = area.Clamp(new ClientSize(Width, Height));
        if (rect.IsEmpty)
        {
            return 0;
        }

        var filledColumns = 0;
        var yStart = rect.Height > 4 ? rect.Y + 1 : rect.Y;
        var yEnd = rect.Height > 4 ? rect.Bottom - 1 : rect.Bottom;
        var sampledHeight = Math.Max(1, yEnd - yStart);
        var requiredPixels = Math.Max(1, sampledHeight / 5);
        for (var x = rect.X; x < rect.Right; x++)
        {
            var matches = 0;
            for (var y = yStart; y < yEnd; y++)
            {
                if (IsFilledPixel(GetPixel(x, y), fullColor, tolerance))
                {
                    matches++;
                }
            }

            if (matches >= requiredPixels)
            {
                filledColumns++;
            }
        }

        return filledColumns * 100.0 / rect.Width;
    }

    public double EstimateFillPercentFromEdges(ClientRect area)
    {
        var rect = area.Clamp(new ClientSize(Width, Height));
        if (rect.IsEmpty)
        {
            return 0;
        }

        var edgeWidth = Math.Clamp(rect.Width / 12, 1, 6);
        var filledColor = Average(new ClientRect(rect.X, rect.Y, edgeWidth, rect.Height));
        var emptyColor = Average(new ClientRect(rect.Right - edgeWidth, rect.Y, edgeWidth, rect.Height));
        var filledColumns = 0;

        for (var x = rect.X; x < rect.Right; x++)
        {
            var column = Average(new ClientRect(x, rect.Y, 1, rect.Height));
            if (column.DistanceTo(filledColor) <= column.DistanceTo(emptyColor))
            {
                filledColumns++;
            }
        }

        return filledColumns * 100.0 / rect.Width;
    }

    public double EstimateFillPercentFromLeadingColor(ClientRect area, double tolerance)
    {
        var rect = area.Clamp(new ClientSize(Width, Height));
        if (rect.IsEmpty)
        {
            return 0;
        }

        var edgeWidth = Math.Clamp(rect.Width / 16, 1, 5);
        var filledColor = Average(new ClientRect(rect.X, rect.Y, edgeWidth, rect.Height));
        var maxDistance = Math.Max(24, tolerance);
        var filledColumns = 0;

        for (var x = rect.X; x < rect.Right; x++)
        {
            var column = Average(new ClientRect(x, rect.Y, 1, rect.Height));
            if (column.DistanceTo(filledColor) <= maxDistance || HasSimilarDominantChannel(column, filledColor))
            {
                filledColumns++;
            }
        }

        return filledColumns * 100.0 / rect.Width;
    }

    public bool IsThresholdColumnFilledFromEdges(ClientRect area, int thresholdPercent)
    {
        var rect = area.Clamp(new ClientSize(Width, Height));
        if (rect.IsEmpty)
        {
            return false;
        }

        var edgeWidth = Math.Clamp(rect.Width / 12, 1, 6);
        var filledColor = Average(new ClientRect(rect.X, rect.Y, edgeWidth, rect.Height));
        var emptyColor = Average(new ClientRect(rect.Right - edgeWidth, rect.Y, edgeWidth, rect.Height));
        var thresholdOffset = (int)Math.Round((rect.Width - 1) * Math.Clamp(thresholdPercent, 1, 99) / 100.0);
        var thresholdX = rect.X + thresholdOffset;
        var sample = Average(new ClientRect(thresholdX, rect.Y, 1, rect.Height));
        return sample.DistanceTo(filledColor) <= sample.DistanceTo(emptyColor);
    }

    public bool IsThresholdColumnFilledFromLeadingColor(ClientRect area, int thresholdPercent, double tolerance)
    {
        var rect = area.Clamp(new ClientSize(Width, Height));
        if (rect.IsEmpty)
        {
            return false;
        }

        var edgeWidth = Math.Clamp(rect.Width / 16, 1, 5);
        var filledColor = Average(new ClientRect(rect.X, rect.Y, edgeWidth, rect.Height));
        var thresholdOffset = (int)Math.Round((rect.Width - 1) * Math.Clamp(thresholdPercent, 1, 99) / 100.0);
        var thresholdX = rect.X + thresholdOffset;
        var sample = Average(new ClientRect(thresholdX, rect.Y, 1, rect.Height));
        return sample.DistanceTo(filledColor) <= Math.Max(24, tolerance) || HasSimilarDominantChannel(sample, filledColor);
    }

    private static bool HasSimilarDominantChannel(RgbColor sample, RgbColor filledColor)
    {
        var filledDominant = Math.Max(filledColor.R, Math.Max(filledColor.G, filledColor.B));
        if (filledDominant < 35)
        {
            return false;
        }

        var sampleDominant = Math.Max(sample.R, Math.Max(sample.G, sample.B));
        if (sampleDominant < filledDominant * 0.45)
        {
            return false;
        }

        var filledChannel = filledColor.R >= filledColor.G && filledColor.R >= filledColor.B
            ? 0
            : filledColor.G >= filledColor.B ? 1 : 2;
        var sampleChannel = sample.R >= sample.G && sample.R >= sample.B
            ? 0
            : sample.G >= sample.B ? 1 : 2;

        return filledChannel == sampleChannel;
    }

    private static bool IsFilledPixel(RgbColor sample, RgbColor fullColor, double tolerance)
    {
        if (sample.DistanceTo(fullColor) <= tolerance)
        {
            return true;
        }

        var fullDominant = Math.Max(fullColor.R, Math.Max(fullColor.G, fullColor.B));
        if (fullDominant < 40)
        {
            return false;
        }

        if (fullColor.R >= fullColor.G && fullColor.R >= fullColor.B)
        {
            return sample.R >= Math.Max(38, fullDominant * 0.25)
                && sample.R >= sample.G * 1.12
                && sample.R >= sample.B * 1.08;
        }

        if (fullColor.G >= fullColor.B)
        {
            return sample.G >= Math.Max(38, fullDominant * 0.25)
                && sample.G >= sample.R * 1.10
                && sample.G >= sample.B * 1.05;
        }

        return sample.B >= Math.Max(38, fullDominant * 0.25)
            && sample.B >= sample.R * 1.25
            && sample.B >= sample.G * 0.95;
    }

    public void Dispose()
    {
    }
}
