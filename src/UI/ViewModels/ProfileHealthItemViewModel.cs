using System.Windows.Input;

namespace BabeMacro.UI.ViewModels;

public sealed class ProfileHealthItemViewModel
{
    public ProfileHealthItemViewModel(string severity, string scope, string message, string action, ICommand? fixCommand = null)
    {
        Severity = severity;
        Scope = scope;
        Message = message;
        Action = action;
        FixCommand = fixCommand;
    }

    public string Severity { get; }
    public string Scope { get; }
    public string Message { get; }
    public string Action { get; }
    public ICommand? FixCommand { get; }
    public bool CanFix => FixCommand is not null;
}
