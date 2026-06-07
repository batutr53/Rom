using BabeMacro.Core.Models;

namespace BabeMacro.UI.Services;

public interface ISelectionOverlayService
{
    Task<ClientPoint?> PickPointAsync(WindowTarget target);
    Task<ClientRect?> PickRectangleAsync(WindowTarget target, ClientRect initialArea);
}
