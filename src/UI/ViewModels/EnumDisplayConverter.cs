using System.Globalization;
using System.Windows.Data;
using Rom.Core.Models;

namespace Rom.UI.ViewModels;

public sealed class EnumDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            InputDispatchMode.PostMessage => "Arka Plan Mesaji",
            InputDispatchMode.SendMessage => "Senkron Mesaj",
            InputDispatchMode.ForegroundSendInput => "One Al ve Gonder",
            BarTriggerMode.FillPercent => "Doluluk Yuzdesi",
            BarTriggerMode.ThresholdPixelColor => "Esik Rengi",
            PartyBuffMode.BuffAndAc => "Buff + AC",
            PartyBuffMode.OnlyBuff => "Sadece Buff",
            PartyBuffMode.OnlyAc => "Sadece AC",
            _ => value?.ToString() ?? string.Empty
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
