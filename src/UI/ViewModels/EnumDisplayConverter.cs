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
            AutoAttackPreset.Custom => "Ozel",
            AutoAttackPreset.WarriorCombo => "Warrior Combo",
            AutoAttackPreset.WarriorFarm => "Warrior Farm",
            AutoAttackPreset.WarriorPk => "Warrior PK",
            AutoAttackPreset.RogueArcher => "Rogue Archer 3-5",
            AutoAttackPreset.RogueArcherFarm => "Archer Farm",
            AutoAttackPreset.RogueArcherPk => "Archer PK",
            AutoAttackPreset.RogueAssassin => "Rogue Assassin",
            AutoAttackPreset.RogueAssassinPk => "Assassin PK",
            AutoAttackPreset.PriestSupport => "Priest Support",
            AutoAttackPreset.PriestDebuff => "Priest Debuff",
            AutoAttackPreset.MageFarm => "Mage Farm",
            AutoAttackPreset.MageBoss => "Mage Boss",
            AutoAttackPreset.LowCpuFarm => "Low CPU Farm",
            ClientPerformanceMode.DusukYuk => "Dusuk Yuk",
            ClientPerformanceMode.Dengeli => "Dengeli",
            ClientPerformanceMode.HizliTepki => "Hizli Tepki",
            UiPerformanceMode.Akici => "Akici",
            UiPerformanceMode.Dengeli => "Dengeli",
            UiPerformanceMode.DetayliIzleme => "Detayli Izleme",
            ClientPerformancePreset.CokluClient => "Coklu Client",
            ClientPerformancePreset.DengeliFarm => "Dengeli Farm",
            ClientPerformancePreset.HizliTepki => "Hizli Tepki",
            ClientPerformancePreset.DetayliTest => "Detayli Test",
            MonitorClientFilter.TumClientlar => "Tum Clientlar",
            MonitorClientFilter.Calisanlar => "Calisanlar",
            MonitorClientFilter.Aktifler => "Aktifler",
            MonitorClientFilter.Hatalilar => "Hatalilar",
            MonitorClientFilter.Kritikler => "Kritikler",
            MonitorClientFilter.GuardBekleyenler => "Guard Bekleyenler",
            _ => value?.ToString() ?? string.Empty
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
