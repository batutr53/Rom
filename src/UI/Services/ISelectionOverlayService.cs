using Rom.Core.Models;

namespace Rom.UI.Services;

public interface ISelectionOverlayService
{
    Task<ClientPoint?> PickPointAsync(WindowTarget target);
    Task<ClientRect?> PickRectangleAsync(WindowTarget target, ClientRect initialArea);
}
