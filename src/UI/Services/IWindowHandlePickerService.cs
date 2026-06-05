using Rom.Core.Models;

namespace Rom.UI.Services;

public interface IWindowHandlePickerService
{
    Task<WindowTarget?> PickTargetAsync();
}
