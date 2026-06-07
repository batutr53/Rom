using BabeMacro.Core.Models;
using BabeMacro.Core.Services;
using BabeMacro.UI.Views;

namespace BabeMacro.UI.Services;

public sealed class WindowHandlePickerService : IWindowHandlePickerService
{
    private readonly IWindowTargetingService _targeting;
    private readonly ILogSink _log;

    public WindowHandlePickerService(IWindowTargetingService targeting, ILogSink log)
    {
        _targeting = targeting;
        _log = log;
    }

    public Task<WindowTarget?> PickTargetAsync()
    {
        var picker = new WindowHandlePickerWindow();
        if (picker.ShowDialog() != true || picker.SelectedScreenPoint is not { } point)
        {
            return Task.FromResult<WindowTarget?>(null);
        }

        try
        {
            var target = _targeting.ResolveTargetAtScreenPoint((int)Math.Round(point.X), (int)Math.Round(point.Y));
            _log.Info("Hedef", $"Pencere seçildi ana=0x{target.RootHwnd.ToInt64():X} görüntü=0x{target.RenderHwnd.ToInt64():X}");
            return Task.FromResult<WindowTarget?>(target);
        }
        catch (Exception ex)
        {
            _log.Error("Hedef", "Pencere seçimi başarısız oldu", ex);
            return Task.FromResult<WindowTarget?>(null);
        }
    }
}
