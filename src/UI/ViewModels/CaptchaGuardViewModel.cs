using BabeMacro.Core.Models;

namespace BabeMacro.UI.ViewModels;

public sealed class CaptchaGuardViewModel : ObservableObject
{
    private string _lastResult = "Hazir";

    public CaptchaGuardViewModel(CaptchaGuardSettings model)
    {
        Model = model;
    }

    public CaptchaGuardSettings Model { get; }

    public bool IsEnabled
    {
        get => Model.IsEnabled;
        set
        {
            if (Model.IsEnabled != value)
            {
                Model.IsEnabled = value;
                OnPropertyChanged();
            }
        }
    }

    public int ScanIntervalMs
    {
        get => Model.ScanIntervalMs;
        set
        {
            var safeValue = Math.Clamp(value, 500, 10000);
            if (Model.ScanIntervalMs != safeValue)
            {
                Model.ScanIntervalMs = safeValue;
                OnPropertyChanged();
            }
        }
    }

    public int MinimumTextLength
    {
        get => Model.MinimumTextLength;
        set
        {
            var safeValue = Math.Clamp(value, 1, 32);
            if (Model.MinimumTextLength != safeValue)
            {
                Model.MinimumTextLength = safeValue;
                OnPropertyChanged();
            }
        }
    }

    public bool BringTargetToFront
    {
        get => Model.BringTargetToFront;
        set
        {
            if (Model.BringTargetToFront != value)
            {
                Model.BringTargetToFront = value;
                OnPropertyChanged();
            }
        }
    }

    public string Keywords
    {
        get => Model.Keywords;
        set
        {
            if (Model.Keywords != value)
            {
                Model.Keywords = value;
                OnPropertyChanged();
            }
        }
    }

    public string AreaText => Model.Area.IsEmpty
        ? "Tum client"
        : $"{Model.Area.X},{Model.Area.Y} {Model.Area.Width}x{Model.Area.Height}";

    public string LastResult
    {
        get => _lastResult;
        private set => SetProperty(ref _lastResult, value);
    }

    public void SetArea(ClientRect area)
    {
        Model.Area = area;
        OnPropertyChanged(nameof(AreaText));
    }

    public void ClearArea()
    {
        Model.Area = ClientRect.Empty;
        OnPropertyChanged(nameof(AreaText));
    }

    public void SetResult(string result)
    {
        LastResult = result;
    }

    public void RefreshFromModel()
    {
        OnPropertyChanged(nameof(IsEnabled));
        OnPropertyChanged(nameof(ScanIntervalMs));
        OnPropertyChanged(nameof(MinimumTextLength));
        OnPropertyChanged(nameof(BringTargetToFront));
        OnPropertyChanged(nameof(Keywords));
        OnPropertyChanged(nameof(AreaText));
    }
}
