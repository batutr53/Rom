using BabeMacro.Core.Models;

namespace BabeMacro.Core.Automation;

public static class AutoAttackPresetFactory
{
    public static string Describe(AutoAttackPreset preset)
    {
        return preset switch
        {
            AutoAttackPreset.WarriorCombo => "Warrior icin hizli combo, skill sonrasi R ve orta gecikme. Manuel testten sonra cooldownlari sinifa gore incelt.",
            AutoAttackPreset.WarriorFarm => "Farm icin daha sakin warrior dongusu. CPU ve hedef yenileme dengeli tutulur.",
            AutoAttackPreset.WarriorPk => "PK icin agresif warrior burst. Dusuk gecikme kullanir, pencere/input stabilitesi iyi olmalidir.",
            AutoAttackPreset.RogueArcher => "Rogue archer 3-5 temel dongusu. Hedef kilitliyken stabil ve dusuk skill listesiyle calisir.",
            AutoAttackPreset.RogueArcherFarm => "Archer farm icin 3-5 odakli dusuk riskli preset. Knight modulu icin baslangic onerisi.",
            AutoAttackPreset.RogueArcherPk => "Archer PK icin daha hizli 3-5 ve burst slotu. Gecikmeleri oyun durumuna gore test et.",
            AutoAttackPreset.RogueAssassin => "Assassin farm/combo icin Spike, Thrust, Pierce, Cut sirasi. Skill sonrasi R aktiftir.",
            AutoAttackPreset.RogueAssassinPk => "Assassin PK icin dusuk gecikmeli burst + minor slotu. Performans modu Hizli Tepki ile daha iyi calisir.",
            AutoAttackPreset.PriestSupport => "Support priest icin hedef saldiri kapali, debuff odakli sakin akis. Party modulleriyle birlikte kullan.",
            AutoAttackPreset.PriestDebuff => "Priest debuff icin Malice/Parasite/Torment dongusu. Cast sureleri bilerek yuksek tutulur.",
            AutoAttackPreset.MageFarm => "Mage alan farm icin sirali ve daha uzun cast beklemeli preset.",
            AutoAttackPreset.MageBoss => "Mage boss icin tek hedef skill dongusu. Cast ve cooldownlari boss senaryosuna gore ayarla.",
            AutoAttackPreset.LowCpuFarm => "Dusuk CPU farm icin yavas hedef yenileme, jitter ve sirali skill. Rise Mobile varsayilanidir.",
            _ => "Ozel preset. Tum gecikme, skill ve hedef ayarlari client bazli elle yonetilir."
        };
    }

    public static AutoAttackSettings? Create(AutoAttackPreset preset)
    {
        return preset switch
        {
            AutoAttackPreset.WarriorCombo => CreatePresetSettings(preset, AutoAttackExecutionMode.Combo, 900, 120, true, 90,
                [CreateSkill("Warrior 1", "1", 850, 0, 100), CreateSkill("Warrior 2", "2", 950, 0, 99), CreateSkill("Warrior 3", "3", 1200, 0, 98), CreateSkill("Warrior 4", "4", 1600, 0, 97)]),
            AutoAttackPreset.WarriorFarm => CreatePresetSettings(preset, AutoAttackExecutionMode.Combo, 1000, 140, true, 120,
                [CreateSkill("Farm 1", "1", 1200, 0, 100), CreateSkill("Farm 2", "2", 1400, 0, 95), CreateSkill("Farm 3", "3", 1800, 0, 90)]),
            AutoAttackPreset.WarriorPk => CreatePresetSettings(preset, AutoAttackExecutionMode.Combo, 650, 85, true, 70,
                [CreateSkill("Burst 1", "1", 650, 0, 100), CreateSkill("Burst 2", "2", 750, 0, 99), CreateSkill("Burst 3", "3", 950, 0, 98), CreateSkill("Finisher", "4", 1500, 0, 90)]),
            AutoAttackPreset.RogueArcher or AutoAttackPreset.RogueArcherFarm => CreatePresetSettings(preset, AutoAttackExecutionMode.Combo, 850, 90, false, 70,
                [CreateSkill("Archer 3", "3", 350, 0, 100), CreateSkill("Archer 5", "5", 350, 0, 99)]),
            AutoAttackPreset.RogueArcherPk => CreatePresetSettings(preset, AutoAttackExecutionMode.Combo, 700, 80, false, 55,
                [CreateSkill("3 Shot", "3", 320, 0, 100), CreateSkill("5 Shot", "5", 320, 0, 99), CreateSkill("Burst", "6", 900, 0, 90)]),
            AutoAttackPreset.RogueAssassin => CreatePresetSettings(preset, AutoAttackExecutionMode.Combo, 800, 90, true, 80,
                [CreateSkill("Spike", "1", 1100, 0, 100), CreateSkill("Thrust", "2", 1000, 0, 99), CreateSkill("Pierce", "3", 900, 0, 98), CreateSkill("Cut", "4", 900, 0, 97)]),
            AutoAttackPreset.RogueAssassinPk => CreatePresetSettings(preset, AutoAttackExecutionMode.Combo, 620, 75, true, 65,
                [CreateSkill("Spike", "1", 950, 0, 100), CreateSkill("Thrust", "2", 850, 0, 99), CreateSkill("Pierce", "3", 780, 0, 98), CreateSkill("Minor", "7", 420, 0, 90)]),
            AutoAttackPreset.PriestSupport => CreatePresetSettings(preset, AutoAttackExecutionMode.Sirali, 1500, 250, false, 250,
                [CreateSkill("Debuff", "1", 9000, 450, 100), CreateSkill("Malice", "2", 12000, 450, 90)], isEnabled: false, isTargetAcquireEnabled: false, basicAttackKey: ""),
            AutoAttackPreset.PriestDebuff => CreatePresetSettings(preset, AutoAttackExecutionMode.Sirali, 1100, 240, false, 180,
                [CreateSkill("Malice", "1", 7000, 350, 100), CreateSkill("Parasite", "2", 14000, 450, 90), CreateSkill("Torment", "3", 18000, 500, 80)], basicAttackKey: ""),
            AutoAttackPreset.MageFarm => CreatePresetSettings(preset, AutoAttackExecutionMode.Sirali, 1200, 250, false, 220,
                [CreateSkill("Alan 1", "1", 3000, 500, 100), CreateSkill("Alan 2", "2", 3500, 500, 90), CreateSkill("Alan 3", "3", 4500, 650, 80)]),
            AutoAttackPreset.MageBoss => CreatePresetSettings(preset, AutoAttackExecutionMode.Sirali, 1000, 180, false, 180,
                [CreateSkill("Boss 1", "1", 1800, 450, 100), CreateSkill("Boss 2", "2", 2200, 450, 95), CreateSkill("Boss 3", "3", 2800, 500, 90)]),
            AutoAttackPreset.LowCpuFarm => CreatePresetSettings(preset, AutoAttackExecutionMode.Sirali, 1800, 450, false, 350,
                [CreateSkill("Low 1", "1", 2500, 150, 100), CreateSkill("Low 2", "2", 3500, 150, 90)]),
            _ => null
        };
    }

    private static AutoAttackSettings CreatePresetSettings(
        AutoAttackPreset preset,
        AutoAttackExecutionMode mode,
        int targetRefreshMs,
        int attackTickMs,
        bool sendBasicAfterSkill,
        int skillGlobalDelayMs,
        List<AttackSkillSettings> skills,
        bool isEnabled = true,
        bool isTargetAcquireEnabled = true,
        string basicAttackKey = "R")
    {
        return new AutoAttackSettings
        {
            Preset = preset,
            IsEnabled = isEnabled,
            ExecutionMode = mode,
            IsTargetAcquireEnabled = isTargetAcquireEnabled,
            TargetAcquireKey = "Z",
            TargetRefreshIntervalMs = targetRefreshMs,
            TargetAcquireBurstCount = preset is AutoAttackPreset.WarriorPk or AutoAttackPreset.RogueAssassinPk ? 2 : 1,
            TargetAcquireBurstDelayMs = 55,
            BasicAttackKey = basicAttackKey,
            AttackTickMs = attackTickMs,
            BasicAttackBurstCount = 1,
            BasicAttackBurstDelayMs = 35,
            BasicAttackRandomJitterMs = preset is AutoAttackPreset.LowCpuFarm ? 120 : 0,
            SendBasicAttackAfterSkill = sendBasicAfterSkill,
            SkillGlobalDelayMs = skillGlobalDelayMs,
            Skills = skills
        };
    }

    private static AttackSkillSettings CreateSkill(string name, string key, int cooldownMs, int castMs, int priority)
    {
        return new AttackSkillSettings
        {
            Name = name,
            Key = key,
            CooldownMs = cooldownMs,
            CastMs = castMs,
            Priority = priority,
            IsEnabled = true
        };
    }
}
