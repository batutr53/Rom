using System.Diagnostics;
using System.Runtime.InteropServices;
using BabeMacro.Core.Models;
using BabeMacro.Core.Services;
using BabeMacro.Input.Native;

namespace BabeMacro.Input;

public sealed class WindowTargetingService : IWindowTargetingService
{
    public IReadOnlyList<WindowCandidate> EnumerateTopLevelWindows()
    {
        var windows = new List<WindowCandidate>();

        NativeMethods.EnumWindows((hwnd, _) =>
        {
            if (!NativeMethods.IsWindowVisible(hwnd))
            {
                return true;
            }

            var title = GetWindowTitle(hwnd);
            if (string.IsNullOrWhiteSpace(title) || !TryGetClientSize(hwnd, out var size) || size.IsEmpty)
            {
                return true;
            }

            var (processName, processId) = GetProcessInfo(hwnd);
            windows.Add(new WindowCandidate(hwnd, title, processName, processId, size));
            return true;
        }, 0);

        return windows
            .OrderBy(w => w.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(w => w.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public WindowTarget ResolveTarget(nint rootHwnd)
    {
        if (rootHwnd == 0 || !NativeMethods.IsWindow(rootHwnd))
        {
            throw new InvalidOperationException("Pencere tanıtıcısı geçerli değil.");
        }

        var renderHwnd = FindBestRenderChild(rootHwnd);
        if (!TryGetClientSize(renderHwnd, out var size) || size.IsEmpty)
        {
            throw new InvalidOperationException("Hedef goruntu alaninin kullanilabilir client boyutu yok.");
        }

        var title = GetWindowTitle(rootHwnd);
        var (processName, processId) = GetProcessInfo(rootHwnd);
        var bounds = GetScreenBounds(renderHwnd, size);

        return new WindowTarget(rootHwnd, renderHwnd, title, processName, processId, size, bounds);
    }

    public WindowTarget ResolveTargetAtScreenPoint(int screenX, int screenY)
    {
        var point = new NativeMethods.POINT { X = screenX, Y = screenY };
        var clickedHwnd = NativeMethods.WindowFromPoint(point);
        if (clickedHwnd == 0)
        {
            throw new InvalidOperationException("Tıklanan noktada pencere bulunamadı.");
        }

        var rootHwnd = NativeMethods.GetAncestor(clickedHwnd, NativeMethods.GA_ROOT);
        if (rootHwnd == 0)
        {
            rootHwnd = clickedHwnd;
        }

        return ResolveTarget(rootHwnd);
    }

    public bool TryGetTargetFromSnapshot(WindowTargetSnapshot snapshot, out WindowTarget target)
    {
        target = default!;
        var root = (nint)snapshot.RootHwnd;
        if (root == 0 || !NativeMethods.IsWindow(root))
        {
            return false;
        }

        try
        {
            target = ResolveTarget(root);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static nint FindBestRenderChild(nint rootHwnd)
    {
        var rootSize = TryGetClientSize(rootHwnd, out var rootClientSize) ? rootClientSize : new ClientSize(0, 0);
        var candidates = new List<(nint Hwnd, int Area)>();

        NativeMethods.EnumChildWindows(rootHwnd, (child, _) =>
        {
            if (!NativeMethods.IsWindowVisible(child) || !TryGetClientSize(child, out var childSize) || childSize.IsEmpty)
            {
                return true;
            }

            var area = childSize.Width * childSize.Height;
            if (area >= 1024)
            {
                candidates.Add((child, area));
            }

            return true;
        }, 0);

        if (candidates.Count == 0)
        {
            return rootHwnd;
        }

        var rootArea = Math.Max(1, rootSize.Width * rootSize.Height);
        return candidates
            .Where(c => c.Area >= rootArea * 0.20)
            .DefaultIfEmpty(candidates.MaxBy(c => c.Area))
            .MaxBy(c => c.Area)
            .Hwnd;
    }

    private static string GetWindowTitle(nint hwnd)
    {
        var length = Math.Max(1, NativeMethods.GetWindowTextLength(hwnd));
        var chars = new char[length + 1];
        var copied = NativeMethods.GetWindowText(hwnd, chars, chars.Length);
        return copied <= 0 ? string.Empty : new string(chars, 0, copied);
    }

    private static (string ProcessName, int ProcessId) GetProcessInfo(nint hwnd)
    {
        NativeMethods.GetWindowThreadProcessId(hwnd, out var pid);
        try
        {
            using var process = Process.GetProcessById((int)pid);
            return (process.ProcessName, process.Id);
        }
        catch
        {
            return ("unknown", (int)pid);
        }
    }

    private static bool TryGetClientSize(nint hwnd, out ClientSize size)
    {
        size = default;
        if (!NativeMethods.GetClientRect(hwnd, out var rect))
        {
            return false;
        }

        size = new ClientSize(rect.Right - rect.Left, rect.Bottom - rect.Top);
        return true;
    }

    private static ClientRect GetScreenBounds(nint hwnd, ClientSize size)
    {
        var point = new NativeMethods.POINT();
        if (!NativeMethods.ClientToScreen(hwnd, ref point))
        {
            throw new InvalidOperationException($"ClientToScreen başarısız oldu: {Marshal.GetLastWin32Error()}");
        }

        return new ClientRect(point.X, point.Y, size.Width, size.Height);
    }
}
