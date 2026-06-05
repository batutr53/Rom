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
            InputDispatchMode.PostMessage => "Arka Plan Mesajı",
            InputDispatchMode.SendMessage => "Senkron Mesaj",
            InputDispatchMode.ForegroundSendInput => "Öne Al ve Gönder",
            BarTriggerMode.FillPercent => "Doluluk Yüzdesi",
            BarTriggerMode.ThresholdPixelColor => "Eşik Rengi",
            _ => value?.ToString() ?? string.Empty
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
