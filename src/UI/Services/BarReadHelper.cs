using BabeMacro.Core.Models;
using BabeMacro.Core.Services;

namespace BabeMacro.UI.Services;

internal static class BarReadHelper
{
    public static double EstimateFillPercent(CapturedFrame frame, PartyMemberHealSettings settings)
    {
        var area = settings.Area.Clamp(new ClientSize(frame.Width, frame.Height));
        var dominantPercent = frame.EstimateFillPercentByDominantColor(area, settings.ReferenceColor, settings.ColorTolerance);
        if (dominantPercent is > 0 and < 100)
        {
            return dominantPercent;
        }

        var leadingPercent = frame.EstimateFillPercentFromLeadingColor(area, settings.ColorTolerance);
        if (leadingPercent is > 0 and < 100)
        {
            return leadingPercent;
        }

        var configuredPercent = frame.EstimateFillPercent(area, settings.ReferenceColor, RgbColor.Empty, settings.ColorTolerance);
        if (configuredPercent is > 0 and < 100)
        {
            return configuredPercent;
        }

        return frame.EstimateFillPercentFromEdges(area);
    }

    public static RgbColor SampleLeadingColor(CapturedFrame frame, ClientRect area)
    {
        var rect = area.Clamp(new ClientSize(frame.Width, frame.Height));
        var edgeWidth = Math.Clamp(rect.Width / 16, 1, 5);
        return frame.Average(new ClientRect(rect.X, rect.Y, edgeWidth, rect.Height));
    }
}
