namespace BabeMacro.Core.Models;

public readonly record struct RgbColor(byte R, byte G, byte B)
{
    public static RgbColor Empty { get; } = new(0, 0, 0);

    public double DistanceTo(RgbColor other)
    {
        var r = R - other.R;
        var g = G - other.G;
        var b = B - other.B;
        return Math.Sqrt(r * r + g * g + b * b);
    }

    public static RgbColor Average(ReadOnlySpan<RgbColor> colors)
    {
        if (colors.IsEmpty)
        {
            return Empty;
        }

        long r = 0;
        long g = 0;
        long b = 0;
        foreach (var color in colors)
        {
            r += color.R;
            g += color.G;
            b += color.B;
        }

        return new RgbColor((byte)(r / colors.Length), (byte)(g / colors.Length), (byte)(b / colors.Length));
    }
}
