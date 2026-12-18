using System.Collections.ObjectModel;
using System.Windows.Input;
using BabeMacro.UI.Services;

namespace BabeMacro.UI.ViewModels;

public sealed class QaCenterTabViewModel : ObservableObject
{
    private ProfileTemplateItemViewModel? _selectedTemplate;
    private string _summary = "QA bekliyor.";
    private string _performanceSummary = "Performans olculmedi.";
    private string _moduleSummary = "Modul paketi bekliyor.";
    private string _operationsSummary = "Operasyon ozeti bekliyor.";

    public QaCenterTabViewModel(
        IEnumerable<GameModulePackInfo> modulePacks,
        IEnumerable<ProfileTemplateItem> templates,
        ICommand refreshCommand,
        ICommand exportQaProfilesCommand,
        ICommand exportModuleManifestCommand,
        ICommand applyTemplateCommand,
        ICommand autoFixCommand,
        ICommand saveClientTemplateCommand,
        ICommand disableTargetlessClientsCommand,
        ICommand applySmartPerformanceCommand)
    {
        ModulePacks = new ObservableCollection<GameModulePackInfo>(modulePacks);
        Templates = new ObservableCollection<ProfileTemplateItemViewModel>(templates.Select(item => new ProfileTemplateItemViewModel(item)));
        Items = new ObservableCollection<MacroQaItemViewModel>();
        RefreshCommand = refreshCommand;
        ExportQaProfilesCommand = exportQaProfilesCommand;
        ExportModuleManifestCommand = exportModuleManifestCommand;
        ApplyTemplateCommand = applyTemplateCommand;
        AutoFixCommand = autoFixCommand;
        SaveClientTemplateCommand = saveClientTemplateCommand;
        DisableTargetlessClientsCommand = disableTargetlessClientsCommand;
        ApplySmartPerformanceCommand = applySmartPerformanceCommand;
        SelectedTemplate = Templates.FirstOrDefault();
    }

    public string Header => "QA";
    public bool ShowStatusDot => false;
    public ObservableCollection<GameModulePackInfo> ModulePacks { get; }
    public ObservableCollection<ProfileTemplateItemViewModel> Templates { get; }
    public ObservableCollection<MacroQaItemViewModel> Items { get; }
    public ICommand RefreshCommand { get; }
    public ICommand ExportQaProfilesCommand { get; }
    public ICommand ExportModuleManifestCommand { get; }
    public ICommand ApplyTemplateCommand { get; }
    public ICommand AutoFixCommand { get; }
    public ICommand SaveClientTemplateCommand { get; }
    public ICommand DisableTargetlessClientsCommand { get; }
    public ICommand ApplySmartPerformanceCommand { get; }

    public ProfileTemplateItemViewModel? SelectedTemplate
    {
        get => _selectedTemplate;
        set
        {
            if (SetProperty(ref _selectedTemplate, value))
            {
                if (ApplyTemplateCommand is RelayCommand relay)
                {
                    relay.RaiseCanExecuteChanged();
                }
                else if (ApplyTemplateCommand is AsyncRelayCommand asyncRelay)
                {
                    asyncRelay.RaiseCanExecuteChanged();
                }

                OnPropertyChanged(nameof(SelectedTemplatePreview));
            }
        }
    }

    public string SelectedTemplatePreview => SelectedTemplate?.PreviewText ?? "Sablon secilmedi.";

    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    public string PerformanceSummary
    {
        get => _performanceSummary;
        private set => SetProperty(ref _performanceSummary, value);
    }

    public string ModuleSummary
    {
        get => _moduleSummary;
        private set => SetProperty(ref _moduleSummary, value);
    }

    public string OperationsSummary
    {
        get => _operationsSummary;
        private set => SetProperty(ref _operationsSummary, value);
    }

    public void SetReport(MacroQaReport report, PerformanceAdvice advice, string moduleSummary, string operationsSummary)
    {
        Items.Clear();
        foreach (var item in report.Items)
        {
            Items.Add(new MacroQaItemViewModel(item));
        }

        Summary = $"{report.Score}/100 - {report.Summary}";
        PerformanceSummary = $"{advice.Summary} / {string.Join(" | ", advice.Recommendations)}";
        ModuleSummary = moduleSummary;
        OperationsSummary = operationsSummary;
    }
}

public sealed class MacroQaItemViewModel
{
    public MacroQaItemViewModel(MacroQaItem item)
    {
        Scope = item.Scope;
        Status = item.Status.ToString();
        Message = item.Message;
        Action = item.Action;
    }

    public string Scope { get; }
    public string Status { get; }
    public string Message { get; }
    public string Action { get; }
}

public sealed class ProfileTemplateItemViewModel
{
    public ProfileTemplateItemViewModel(ProfileTemplateItem item)
    {
        Item = item;
    }

    public ProfileTemplateItem Item { get; }
    public string Name => Item.Name;
    public string ModuleName => Item.ModuleName;
    public string Description => Item.Description;
    public string ClientCountText => $"{Item.Profile.Clients.Count} client";
    public string PreviewText
    {
        get
        {
            var clients = Item.Profile.Clients;
            var enabled = clients.Count(client => client.IsEnabled);
            var groups = clients
                .GroupBy(client => client.GroupName)
                .Select(group => $"{group.Key}: {group.Count()}")
                .ToList();
            var actions = clients.Select(client =>
            {
                var enabledParts = new List<string>();
                if (client.AutoAttack.IsEnabled)
                {
                    enabledParts.Add("atak");
                }

                if (client.PartyHeal.IsEnabled)
                {
                    enabledParts.Add("heal");
                }

                if (client.PartyBuff.IsEnabled)
                {
                    enabledParts.Add("buff");
                }

                return $"{client.Name} ({client.GroupName}, {(client.IsEnabled ? "aktif" : "pasif")}, {(enabledParts.Count == 0 ? "hazir" : string.Join("+", enabledParts))})";
            });

            return $"{Item.ModuleName} / {clients.Count} client / {enabled} aktif / {string.Join(", ", groups)}\n{string.Join(" | ", actions)}";
        }
    }
}
