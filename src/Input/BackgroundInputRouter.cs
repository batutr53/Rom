using System.Runtime.InteropServices;
using BabeMacro.Core.Models;
using BabeMacro.Core.Services;
using BabeMacro.Input.Native;

namespace BabeMacro.Input;

public sealed class BackgroundInputRouter : IInputRouter
{
    private readonly ILogSink _log;

    public BackgroundInputRouter(ILogSink log)
    {
        _log = log;
    }

    public InputDispatchMode Mode { get; set; } = InputDispatchMode.PostMessage;

    public Task SendKeyAsync(WindowTarget target, string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!KeyMapper.TryMap(key, out var virtualKey))
        {
            _log.Warn("Giriş", $"Desteklenmeyen tuş: '{key}'.");
            return Task.CompletedTask;
        }

        var scanCode = (int)NativeMethods.MapVirtualKey((uint)virtualKey, NativeMethods.MAPVK_VK_TO_VSC);
        var downParam = 1 | (scanCode << 16);
        var upParam = 1 | (scanCode << 16) | (1 << 30) | unchecked((int)0x80000000);

        Dispatch(target.RenderHwnd, NativeMethods.WM_KEYDOWN, virtualKey, downParam);
        Dispatch(target.RenderHwnd, NativeMethods.WM_KEYUP, virtualKey, upParam);
        _log.Info("Giriş", $"Tuş {key} -> 0x{target.RenderHwnd.ToInt64():X}");
        return Task.CompletedTask;
    }

    public Task ClickAsync(WindowTarget target, ClientPoint point, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var x = Math.Clamp(point.X, 0, Math.Max(0, target.ClientSize.Width - 1));
        var y = Math.Clamp(point.Y, 0, Math.Max(0, target.ClientSize.Height - 1));
        var lParam = PackPoint(x, y);

        Dispatch(target.RenderHwnd, NativeMethods.WM_MOUSEMOVE, 0, lParam);
        Dispatch(target.RenderHwnd, NativeMethods.WM_LBUTTONDOWN, NativeMethods.MK_LBUTTON, lParam);
        Dispatch(target.RenderHwnd, NativeMethods.WM_LBUTTONUP, 0, lParam);
        _log.Info("Giriş", $"Tıklama {x},{y} -> 0x{target.RenderHwnd.ToInt64():X}");
        return Task.CompletedTask;
    }

    private void Dispatch(nint hwnd, int message, int wParam, int lParam)
    {
        switch (Mode)
        {
            case InputDispatchMode.SendMessage:
                NativeMethods.SendMessage(hwnd, message, wParam, lParam);
                break;
            case InputDispatchMode.ForegroundSendInput:
                ForegroundSendInput(hwnd, message, wParam);
                break;
            default:
                if (!NativeMethods.PostMessage(hwnd, message, wParam, lParam))
                {
                    _log.Warn("Giriş", $"PostMessage 0x{message:X} başarısız oldu. Win32={Marshal.GetLastWin32Error()}");
                }
                break;
        }
    }

    private static void ForegroundSendInput(nint hwnd, int message, int virtualKey)
    {
        if (message is not (NativeMethods.WM_KEYDOWN or NativeMethods.WM_KEYUP))
        {
            return;
        }

        NativeMethods.SetForegroundWindow(hwnd);
        var input = new NativeMethods.INPUT
        {
            Type = NativeMethods.INPUT_KEYBOARD,
            U = new NativeMethods.InputUnion
            {
                Ki = new NativeMethods.KEYBDINPUT
                {
                    Vk = (ushort)virtualKey,
                    Flags = message == NativeMethods.WM_KEYUP ? NativeMethods.KEYEVENTF_KEYUP : 0
                }
            }
        };

        NativeMethods.SendInput(1, [input], Marshal.SizeOf<NativeMethods.INPUT>());
    }

    private static int PackPoint(int x, int y)
    {
        return (y << 16) | (x & 0xFFFF);
    }
}
