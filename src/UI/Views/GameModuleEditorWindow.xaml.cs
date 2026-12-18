using System.Windows;
using BabeMacro.Core.Models;
using BabeMacro.UI.Services;

namespace BabeMacro.UI.Views;

public partial class GameModuleEditorWindow : Window
{
    private readonly GameModuleProfileSettings _target;

    public GameModuleEditorWindow(GameModuleProfileSettings target, GameModuleDefinition module)
    {
        InitializeComponent();
        WindowThemeService.Apply(this);
        _target = target;
        ModuleName = module.DisplayName;
        ModuleKind = string.IsNullOrWhiteSpace(target.ModuleKind) ? module.Defaults.ModuleKind : target.ModuleKind;
        SelectedInputMode = Enum.TryParse<InputDispatchMode>(target.RecommendedInputMode, out var inputMode)
            ? inputMode
            : module.Defaults.RecommendedInputMode;
        SelectedDefaultPreset = target.DefaultPreset;
        WindowTitleKeywordsText = string.Join(Environment.NewLine, target.WindowTitleKeywords);
        ProcessKeywordsText = string.Join(Environment.NewLine, target.ProcessKeywords);
        Notes = target.Notes;
        DataContext = this;
    }

    public string ModuleName { get; }
    public string ModuleKind { get; set; }
    public IEnumerable<InputDispatchMode> InputModes { get; } = Enum.GetValues<InputDispatchMode>();
    public InputDispatchMode SelectedInputMode { get; set; }
    public IEnumerable<AutoAttackPreset> AutoAttackPresets { get; } = Enum.GetValues<AutoAttackPreset>();
    public AutoAttackPreset SelectedDefaultPreset { get; set; }
    public string WindowTitleKeywordsText { get; set; }
    public string ProcessKeywordsText { get; set; }
    public string Notes { get; set; }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        _target.ModuleKind = string.IsNullOrWhiteSpace(ModuleKind) ? _target.ModuleKind : ModuleKind.Trim();
        _target.RecommendedInputMode = SelectedInputMode.ToString();
        _target.DefaultPreset = SelectedDefaultPreset;
        _target.WindowTitleKeywords = ParseList(WindowTitleKeywordsText);
        _target.ProcessKeywords = ParseList(ProcessKeywordsText);
        _target.Notes = Notes?.Trim() ?? string.Empty;
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private static List<string> ParseList(string value)
    {
        return (value ?? string.Empty)
            .Split(['\r', '\n', ';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
