using BabeMacro.Core.Models;

namespace BabeMacro.UI.Services;

public interface IWindowHandlePickerService
{
    Task<WindowTarget?> PickTargetAsync();
}
