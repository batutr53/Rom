using System.Globalization;
using System.Windows.Data;
using BabeMacro.Core.Models;

namespace BabeMacro.UI.ViewModels;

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
            AutoAttackExecutionMode.Sirali => "Sirali",
            AutoAttackExecutionMode.Combo => "Combo",
            ClientPerformanceMode.DusukYuk => "Dusuk Yuk",
            ClientPerformanceMode.Dengeli => "Dengeli",
            ClientPerformanceMode.HizliTepki => "Hizli Tepki",
            _ => value?.ToString() ?? string.Empty
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
