using System.Windows.Input;
using BabeMacro.Core.Models;

namespace BabeMacro.UI.ViewModels;

public sealed class PartyMemberHealViewModel : ObservableObject
{
    private int _currentHpPercent;
    private string _status = "Bekliyor";
    private string _lastHealText = "-";

    public PartyMemberHealViewModel(PartyMemberHealSettings model, ICommand pickAreaCommand, ICommand testReadCommand)
    {
        Model = model;
        PickAreaCommand = pickAreaCommand;
        TestReadCommand = testReadCommand;
    }

    public PartyMemberHealSettings Model { get; }
    public ICommand PickAreaCommand { get; }
    public ICommand TestReadCommand { get; }

    public int Index => Model.Index;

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

    public string SelectKey
    {
        get => Model.SelectKey;
        set
        {
            if (Model.SelectKey != value)
            {
                Model.SelectKey = value;
                OnPropertyChanged();
            }
        }
    }

    public int X
    {
        get => Model.Area.X;
        set => SetArea(new ClientRect(value, Model.Area.Y, Model.Area.Width, Model.Area.Height));
    }

    public int Y
    {
        get => Model.Area.Y;
        set => SetArea(new ClientRect(Model.Area.X, value, Model.Area.Width, Model.Area.Height));
    }

    public int Width
    {
        get => Model.Area.Width;
        set => SetArea(new ClientRect(Model.Area.X, Model.Area.Y, value, Model.Area.Height));
    }

    public int Height
    {
        get => Model.Area.Height;
        set => SetArea(new ClientRect(Model.Area.X, Model.Area.Y, Model.Area.Width, value));
    }

    public string ReferenceColorHex
    {
        get => FormatColor(Model.ReferenceColor);
        set
        {
            if (TryParseColor(value, out var color))
            {
                Model.ReferenceColor = color;
                OnPropertyChanged();
            }
        }
    }

    public double ColorTolerance
    {
        get => Model.ColorTolerance;
        set
        {
            if (Math.Abs(Model.ColorTolerance - value) > double.Epsilon)
            {
                Model.ColorTolerance = value;
                OnPropertyChanged();
            }
        }
    }

    public int ThresholdPercent
    {
        get => Model.ThresholdPercent;
        set
        {
            if (Model.ThresholdPercent != value)
            {
                Model.ThresholdPercent = value;
                OnPropertyChanged();
            }
        }
    }

    public int MinRepeatHealDelayMs
    {
        get => Model.MinRepeatHealDelayMs;
        set
        {
            if (Model.MinRepeatHealDelayMs != value)
            {
                Model.MinRepeatHealDelayMs = value;
                OnPropertyChanged();
            }
        }
    }

    public int Priority
    {
        get => Model.Priority;
        set
        {
            if (Model.Priority != value)
            {
                Model.Priority = value;
                OnPropertyChanged();
            }
        }
    }

    public int CurrentHpPercent
    {
        get => _currentHpPercent;
        private set => SetProperty(ref _currentHpPercent, value);
    }

    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public string LastHealText
    {
        get => _lastHealText;
        private set => SetProperty(ref _lastHealText, value);
    }

    public void SetArea(ClientRect area)
    {
        Model.Area = area;
        OnPropertyChanged(nameof(X));
        OnPropertyChanged(nameof(Y));
        OnPropertyChanged(nameof(Width));
        OnPropertyChanged(nameof(Height));
    }

    public void SetReferenceColor(RgbColor color)
    {
        Model.ReferenceColor = color;
        OnPropertyChanged(nameof(ReferenceColorHex));
    }

    public void UpdateStatus(PartyMemberHpStatus status)
    {
        CurrentHpPercent = status.CurrentHpPercent;
        Status = status.Status;
        LastHealText = status.LastHealAt?.ToLocalTime().ToString("HH:mm:ss") ?? "-";
    }

    private static string FormatColor(RgbColor color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private static bool TryParseColor(string? text, out RgbColor color)
    {
        color = RgbColor.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var value = text.Trim().TrimStart('#');
        if (value.Length != 6)
        {
            return false;
        }

        if (!byte.TryParse(value[..2], System.Globalization.NumberStyles.HexNumber, null, out var r)
            || !byte.TryParse(value.Substring(2, 2), System.Globalization.NumberStyles.HexNumber, null, out var g)
            || !byte.TryParse(value.Substring(4, 2), System.Globalization.NumberStyles.HexNumber, null, out var b))
        {
            return false;
        }

        color = new RgbColor(r, g, b);
        return true;
    }
}
