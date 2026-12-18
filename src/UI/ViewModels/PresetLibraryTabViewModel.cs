using System.Collections.ObjectModel;
using System.Windows.Input;

namespace BabeMacro.UI.ViewModels;

public sealed class PresetLibraryTabViewModel : ObservableObject
{
    private readonly Action<PresetLibraryItemViewModel?> _applySelected;
    private readonly Action<PresetLibraryItemViewModel?> _applyAll;
    private PresetLibraryItemViewModel? _selectedPreset;
    private string _summary = "Hazir preset sec ve secili clienta uygula.";
    private string _searchText = string.Empty;
    private string _selectedSourceFilter = "Tum kaynaklar";
    private string _selectedTagFilter = "Tum etiketler";

    public PresetLibraryTabViewModel(
        ObservableCollection<PresetLibraryItemViewModel> presets,
        Action<PresetLibraryItemViewModel?> applySelected,
        Action<PresetLibraryItemViewModel?> applyAll,
        Action saveUserPreset,
        Action<PresetLibraryItemViewModel?> deleteUserPreset)
    {
        Presets = presets;
        FilteredPresets = new ObservableCollection<PresetLibraryItemViewModel>();
        SourceFilters = new ObservableCollection<string>();
        TagFilters = new ObservableCollection<string>();
        _applySelected = applySelected;
        _applyAll = applyAll;
        SaveUserPresetCommand = new RelayCommand(saveUserPreset);
        DeleteUserPresetCommand = new RelayCommand(() => deleteUserPreset(SelectedPreset), () => SelectedPreset?.IsUserPreset == true);
        _selectedPreset = presets.FirstOrDefault();
        ApplySelectedCommand = new RelayCommand(ApplySelected, () => SelectedPreset is not null);
        ApplyAllCommand = new RelayCommand(ApplyAll, () => SelectedPreset is not null);
        RefreshCatalog();
    }

    public string Header => "Presetler";
    public bool ShowStatusDot => false;
    public ObservableCollection<PresetLibraryItemViewModel> Presets { get; }
    public ObservableCollection<PresetLibraryItemViewModel> FilteredPresets { get; }
    public ObservableCollection<string> SourceFilters { get; }
    public ObservableCollection<string> TagFilters { get; }
    public ICommand ApplySelectedCommand { get; }
    public ICommand ApplyAllCommand { get; }
    public ICommand SaveUserPresetCommand { get; }
    public ICommand DeleteUserPresetCommand { get; }

    public PresetLibraryItemViewModel? SelectedPreset
    {
        get => _selectedPreset;
        set
        {
            if (SetProperty(ref _selectedPreset, value))
            {
                Summary = value is null ? "Preset secilmedi." : $"{value.Name}: {value.Description}";
                (ApplySelectedCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (ApplyAllCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (DeleteUserPresetCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
            {
                ApplyFilters();
            }
        }
    }

    public string SelectedSourceFilter
    {
        get => _selectedSourceFilter;
        set
        {
            if (SetProperty(ref _selectedSourceFilter, value ?? "Tum kaynaklar"))
            {
                ApplyFilters();
            }
        }
    }

    public string SelectedTagFilter
    {
        get => _selectedTagFilter;
        set
        {
            if (SetProperty(ref _selectedTagFilter, value ?? "Tum etiketler"))
            {
                ApplyFilters();
            }
        }
    }

    public string FilterSummary => $"{FilteredPresets.Count}/{Presets.Count} preset gorunuyor";

    public void RefreshSelection()
    {
        if (SelectedPreset is null && Presets.Count > 0)
        {
            SelectedPreset = Presets[0];
        }

        RefreshCatalog();
    }

    public void RefreshCatalog()
    {
        ResetFilters(SourceFilters, ["Tum kaynaklar", .. Presets.Select(item => item.SourceText).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(item => item)]);
        ResetFilters(TagFilters, ["Tum etiketler", .. Presets
            .SelectMany(item => item.Item.Tags.Split([';', ',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item)]);
        ApplyFilters();
    }

    private void ApplySelected()
    {
        _applySelected(SelectedPreset);
    }

    private void ApplyAll()
    {
        _applyAll(SelectedPreset);
    }

    private void ApplyFilters()
    {
        var q = SearchText.Trim();
        var filtered = Presets.Where(item =>
        {
            var matchesText = string.IsNullOrWhiteSpace(q)
                || item.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                || item.Description.Contains(q, StringComparison.OrdinalIgnoreCase)
                || item.MetadataText.Contains(q, StringComparison.OrdinalIgnoreCase);
            var matchesSource = SelectedSourceFilter == "Tum kaynaklar"
                || string.Equals(item.SourceText, SelectedSourceFilter, StringComparison.OrdinalIgnoreCase);
            var matchesTag = SelectedTagFilter == "Tum etiketler"
                || item.Item.Tags.Split([';', ',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Any(tag => string.Equals(tag, SelectedTagFilter, StringComparison.OrdinalIgnoreCase));
            return matchesText && matchesSource && matchesTag;
        }).ToList();

        FilteredPresets.Clear();
        foreach (var item in filtered)
        {
            FilteredPresets.Add(item);
        }

        if (SelectedPreset is null || !FilteredPresets.Contains(SelectedPreset))
        {
            SelectedPreset = FilteredPresets.FirstOrDefault();
        }

        OnPropertyChanged(nameof(FilterSummary));
    }

    private static void ResetFilters(ObservableCollection<string> target, IEnumerable<string> values)
    {
        var current = target.ToList();
        var next = values.ToList();
        if (current.SequenceEqual(next, StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        target.Clear();
        foreach (var item in next)
        {
            target.Add(item);
        }
    }
}
