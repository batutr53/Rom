using BabeMacro.Core.Models;
using BabeMacro.UI.Views;

namespace BabeMacro.UI.Services;

public sealed class SelectionOverlayService : ISelectionOverlayService
{
    public Task<ClientPoint?> PickPointAsync(WindowTarget target)
    {
        var window = SelectionOverlayWindow.ForPoint(target);
        window.ShowActivated = true;
        window.Activate();
        var result = window.ShowDialog() == true ? window.SelectedPoint : null;
        return Task.FromResult(result);
    }

    public Task<ClientRect?> PickRectangleAsync(WindowTarget target, ClientRect initialArea)
    {
        var window = SelectionOverlayWindow.ForRectangle(target, initialArea);
        window.ShowActivated = true;
        window.Activate();
        var result = window.ShowDialog() == true ? window.SelectedRect : null;
        return Task.FromResult(result);
    }
}
