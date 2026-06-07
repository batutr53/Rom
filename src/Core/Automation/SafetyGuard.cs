using BabeMacro.Core.Models;

namespace BabeMacro.Core.Automation;

public sealed class SafetyGuard
{
    public bool CanRun(MacroSnapshot snapshot, out string reason)
    {
        if (!snapshot.Window.IsBound)
        {
            reason = "Pencere bagli degil";
            return false;
        }

        if (!snapshot.Window.IsAvailable)
        {
            reason = "Pencere ulasilabilir degil";
            return false;
        }

        if (snapshot.Faults.HasFault)
        {
            reason = snapshot.Faults.Message;
            return false;
        }

        reason = string.Empty;
        return true;
    }
}
