namespace BabeMacro.Core.Models;

public sealed record WindowCandidate(
    nint Hwnd,
    string Title,
    string ProcessName,
    int ProcessId,
    ClientSize ClientSize)
{
    public string DisplayName => $"{Title} [{ProcessName}:{ProcessId}] 0x{Hwnd.ToInt64():X}";
}

public sealed record WindowTarget(
    nint RootHwnd,
    nint RenderHwnd,
    string Title,
    string ProcessName,
    int ProcessId,
    ClientSize ClientSize,
    ClientRect ScreenBounds)
{
    public bool IsAlive => RootHwnd != 0 && RenderHwnd != 0;
}
