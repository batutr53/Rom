using System.Runtime.InteropServices;
using BabeMacro.Capture.Native;
using BabeMacro.Core.Models;
using BabeMacro.Core.Services;

namespace BabeMacro.Capture;

public sealed class WindowCaptureService : IWindowCaptureService
{
    private readonly ILogSink _log;
    private readonly Dictionary<nint, CaptureMode> _preferredModes = new();

    public WindowCaptureService(ILogSink log)
    {
        _log = log;
    }

    public CapturedFrame Capture(WindowTarget target)
    {
        if (target.ClientSize.IsEmpty)
        {
            throw new InvalidOperationException("Hedef client boyutu bos.");
        }

        foreach (var mode in EnumerateModes(target.RootHwnd))
        {
            if (TryCapture(target, mode, out var frame) && frame is not null && !IsLikelyBlank(frame))
            {
                _preferredModes[target.RootHwnd] = mode;
                return frame;
            }

            frame?.Dispose();
        }

        throw new InvalidOperationException("Goruntu okuma BitBlt, PrintWindow ve ekran yedegiyle basarisiz oldu.");
    }

    private IEnumerable<CaptureMode> EnumerateModes(nint rootHwnd)
    {
        if (_preferredModes.TryGetValue(rootHwnd, out var preferred))
        {
            yield return preferred;
        }

        foreach (var mode in new[] { CaptureMode.ScreenBitBlt, CaptureMode.WindowBitBlt, CaptureMode.PrintWindow })
        {
            if (!_preferredModes.TryGetValue(rootHwnd, out var cached) || cached != mode)
            {
                yield return mode;
            }
        }
    }

    private bool TryCapture(WindowTarget target, CaptureMode mode, out CapturedFrame? frame)
    {
        return mode switch
        {
            CaptureMode.WindowBitBlt => TryCaptureWithWindowBitBlt(target, out frame),
            CaptureMode.PrintWindow => TryCaptureWithPrintWindow(target, out frame),
            _ => TryCaptureWithScreenBitBlt(target, out frame)
        };
    }

    private bool TryCaptureWithWindowBitBlt(WindowTarget target, out CapturedFrame? frame)
    {
        var width = target.ClientSize.Width;
        var height = target.ClientSize.Height;
        frame = null;

        var sourceDc = GdiNativeMethods.GetDC(target.RenderHwnd);
        if (sourceDc == 0)
        {
            _log.Warn("Goruntu", $"GetDC basarisiz oldu. Win32={Marshal.GetLastWin32Error()}");
            return false;
        }

        nint memoryDc = 0;
        nint bitmap = 0;
        nint previous = 0;
        nint bits = 0;
        byte[]? bytes = null;

        try
        {
            CreateCaptureSurface(sourceDc, width, height, out memoryDc, out bitmap, out previous, out bits, out bytes);
            var ok = GdiNativeMethods.BitBlt(
                memoryDc,
                0,
                0,
                width,
                height,
                sourceDc,
                0,
                0,
                GdiNativeMethods.SRCCOPY | GdiNativeMethods.CAPTUREBLT);

            if (!ok)
            {
                _log.Warn("Goruntu", $"Pencere BitBlt basarisiz oldu. Win32={Marshal.GetLastWin32Error()}");
                return false;
            }

            Marshal.Copy(bits, bytes!, 0, bytes!.Length);
            frame = new CapturedFrame(width, height, width * 4, bytes);
            return true;
        }
        catch (Exception ex)
        {
            _log.Warn("Goruntu", $"Pencere BitBlt basarisiz oldu. {ex.Message}");
            return false;
        }
        finally
        {
            ReleaseCaptureSurface(memoryDc, bitmap, previous);
            GdiNativeMethods.ReleaseDC(target.RenderHwnd, sourceDc);
        }
    }

    private bool TryCaptureWithPrintWindow(WindowTarget target, out CapturedFrame? frame)
    {
        var width = target.ClientSize.Width;
        var height = target.ClientSize.Height;
        frame = null;

        var referenceDc = GdiNativeMethods.GetDC(0);
        if (referenceDc == 0)
        {
            _log.Warn("Goruntu", $"PrintWindow icin ekran GetDC basarisiz oldu. Win32={Marshal.GetLastWin32Error()}");
            return false;
        }

        nint memoryDc = 0;
        nint bitmap = 0;
        nint previous = 0;
        nint bits = 0;
        byte[]? bytes = null;

        try
        {
            CreateCaptureSurface(referenceDc, width, height, out memoryDc, out bitmap, out previous, out bits, out bytes);
            if (!GdiNativeMethods.PrintWindow(target.RenderHwnd, memoryDc, GdiNativeMethods.PW_CLIENTONLY))
            {
                _log.Warn("Goruntu", $"PrintWindow basarisiz oldu. Win32={Marshal.GetLastWin32Error()}");
                return false;
            }

            Marshal.Copy(bits, bytes!, 0, bytes!.Length);
            frame = new CapturedFrame(width, height, width * 4, bytes);
            return true;
        }
        catch (Exception ex)
        {
            _log.Warn("Goruntu", $"PrintWindow goruntu okuma basarisiz oldu. {ex.Message}");
            return false;
        }
        finally
        {
            ReleaseCaptureSurface(memoryDc, bitmap, previous);
            GdiNativeMethods.ReleaseDC(0, referenceDc);
        }
    }

    private bool TryCaptureWithScreenBitBlt(WindowTarget target, out CapturedFrame? frame)
    {
        var width = target.ClientSize.Width;
        var height = target.ClientSize.Height;
        frame = null;

        var screenDc = GdiNativeMethods.GetDC(0);
        if (screenDc == 0)
        {
            _log.Warn("Goruntu", $"Ekran GetDC basarisiz oldu. Win32={Marshal.GetLastWin32Error()}");
            return false;
        }

        nint memoryDc = 0;
        nint bitmap = 0;
        nint previous = 0;
        nint bits = 0;
        byte[]? bytes = null;

        try
        {
            CreateCaptureSurface(screenDc, width, height, out memoryDc, out bitmap, out previous, out bits, out bytes);
            var ok = GdiNativeMethods.BitBlt(
                memoryDc,
                0,
                0,
                width,
                height,
                screenDc,
                target.ScreenBounds.X,
                target.ScreenBounds.Y,
                GdiNativeMethods.SRCCOPY | GdiNativeMethods.CAPTUREBLT);

            if (!ok)
            {
                _log.Warn("Goruntu", $"Ekran BitBlt basarisiz oldu. Win32={Marshal.GetLastWin32Error()}");
                return false;
            }

            Marshal.Copy(bits, bytes!, 0, bytes!.Length);
            frame = new CapturedFrame(width, height, width * 4, bytes);
            return true;
        }
        catch (Exception ex)
        {
            _log.Warn("Goruntu", $"Ekran BitBlt goruntu okuma basarisiz oldu. {ex.Message}");
            return false;
        }
        finally
        {
            ReleaseCaptureSurface(memoryDc, bitmap, previous);
            GdiNativeMethods.ReleaseDC(0, screenDc);
        }
    }

    private static void CreateCaptureSurface(
        nint referenceDc,
        int width,
        int height,
        out nint memoryDc,
        out nint bitmap,
        out nint previous,
        out nint bits,
        out byte[] bytes)
    {
        memoryDc = GdiNativeMethods.CreateCompatibleDC(referenceDc);
        if (memoryDc == 0)
        {
            throw new InvalidOperationException($"CreateCompatibleDC basarisiz oldu. Win32={Marshal.GetLastWin32Error()}");
        }

        var info = CreateBitmapInfo(width, height);
        bitmap = GdiNativeMethods.CreateDIBSection(referenceDc, ref info, GdiNativeMethods.DIB_RGB_COLORS, out bits, 0, 0);
        if (bitmap == 0 || bits == 0)
        {
            throw new InvalidOperationException($"CreateDIBSection basarisiz oldu. Win32={Marshal.GetLastWin32Error()}");
        }

        previous = GdiNativeMethods.SelectObject(memoryDc, bitmap);
        bytes = new byte[width * height * 4];
    }

    private static void ReleaseCaptureSurface(nint memoryDc, nint bitmap, nint previous)
    {
        if (previous != 0 && memoryDc != 0)
        {
            GdiNativeMethods.SelectObject(memoryDc, previous);
        }

        if (bitmap != 0)
        {
            GdiNativeMethods.DeleteObject(bitmap);
        }

        if (memoryDc != 0)
        {
            GdiNativeMethods.DeleteDC(memoryDc);
        }
    }

    private static bool IsLikelyBlank(CapturedFrame frame)
    {
        var pixels = frame.Pixels;
        if (pixels.Length < 4)
        {
            return true;
        }

        var firstB = pixels[0];
        var firstG = pixels[1];
        var firstR = pixels[2];
        var maxSamples = Math.Min(frame.Width * frame.Height, 256);
        var step = Math.Max(1, (frame.Width * frame.Height) / maxSamples);

        for (var i = 1; i < maxSamples; i++)
        {
            var pixel = i * step;
            var offset = pixel * 4;
            if (offset + 2 >= pixels.Length)
            {
                break;
            }

            if (Math.Abs(pixels[offset] - firstB) > 2
                || Math.Abs(pixels[offset + 1] - firstG) > 2
                || Math.Abs(pixels[offset + 2] - firstR) > 2)
            {
                return false;
            }
        }

        return firstB < 8 && firstG < 8 && firstR < 8;
    }

    private static GdiNativeMethods.BITMAPINFO CreateBitmapInfo(int width, int height)
    {
        return new GdiNativeMethods.BITMAPINFO
        {
            Header = new GdiNativeMethods.BITMAPINFOHEADER
            {
                Size = (uint)Marshal.SizeOf<GdiNativeMethods.BITMAPINFOHEADER>(),
                Width = width,
                Height = -height,
                Planes = 1,
                BitCount = 32,
                Compression = GdiNativeMethods.BI_RGB,
                SizeImage = (uint)(width * height * 4)
            }
        };
    }

    private enum CaptureMode
    {
        ScreenBitBlt,
        WindowBitBlt,
        PrintWindow
    }
}
