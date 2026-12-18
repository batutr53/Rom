using BabeMacro.Core.Models;

namespace BabeMacro.UI.Services;

public sealed record GameModuleDefinition(
    string Id,
    string DisplayName,
    string ShortName,
    string Subtitle,
    string Description,
    string ProfileName,
    string ImagePath,
    string AccentColor,
    string Status,
    bool IsAvailable,
    GameModuleDefaults Defaults,
    IReadOnlyList<string> SharedFeatures,
    IReadOnlyList<string> ModuleFeatures);

public sealed record GameModuleDefaults(
    int Version,
    string ModuleKind,
    InputDispatchMode RecommendedInputMode,
    AutoAttackPreset DefaultPreset,
    string TargetAcquireKey,
    string BasicAttackKey,
    ClientRect HpArea,
    ClientRect MpArea,
    ClientRect TargetNameArea,
    IReadOnlyList<string> WindowTitleKeywords,
    IReadOnlyList<string> ProcessKeywords,
    IReadOnlyList<string> StarterMobs,
    string Notes);

public static class GameModuleCatalog
{
    private const string BannerImage = "pack://application:,,,/Assets/babemacro-banner.png";
    private const string IconImage = "pack://application:,,,/Assets/babemacro-icon.png";

    public static IReadOnlyList<GameModuleDefinition> Modules { get; } =
    [
        new GameModuleDefinition(
            "rise-online-mobile",
            "Rise Online Mobile",
            "Rise Mobile",
            "Hazir modul",
            "Su an gelistirdigimiz HP/MP, mob kisit, combo, client ve hesap akislari bu modulde acilir.",
            "RiseOnlineMobile",
            BannerImage,
            "#FFE2B85F",
            "Kullanilabilir",
            true,
            new GameModuleDefaults(
                1,
                "RiseOnlineMobile",
                InputDispatchMode.PostMessage,
                AutoAttackPreset.LowCpuFarm,
                "Z",
                "R",
                new ClientRect(10, 10, 160, 8),
                new ClientRect(10, 24, 160, 8),
                new ClientRect(300, 80, 220, 28),
                ["rise", "mobile", "emulator", "ldplayer", "bluestacks", "memu"],
                ["dnplayer", "hd-player", "bluestacks", "memu", "nox"],
                ["mob", "slot", "farm"],
                "Rise Online Mobile icin dusuk CPU farm ve emulator hedefleme varsayilanlari."),
            Shared(),
            ["Rise presetleri", "Mobil emulator hedefleme", "Client bazli combo", "Mekanik Guard"]),

        new GameModuleDefinition(
            "knight-online",
            "Knight Online",
            "Knight",
            "Beta modul",
            "Knight icin ayri preset, varsayilan koordinat ve oyun penceresi kurallariyla acilir.",
            "KnightOnline",
            IconImage,
            "#FF9B57FF",
            "Beta",
            true,
            new GameModuleDefaults(
                1,
                "KnightOnline",
                InputDispatchMode.PostMessage,
                AutoAttackPreset.RogueArcherFarm,
                "Z",
                "R",
                new ClientRect(18, 34, 178, 9),
                new ClientRect(18, 48, 178, 9),
                new ClientRect(430, 42, 260, 30),
                ["knight", "ko", "usko", "steam"],
                ["knight", "client", "launcher"],
                ["worm", "wolf", "apostle", "deruvish"],
                "Knight Online icin archer farm odakli baslangic ayari."),
            Shared(),
            ["Knight job presetleri", "KO mob/slot profilleri", "PK/Farm senaryolari"]),

        new GameModuleDefinition(
            "generic-mmorpg",
            "Diger MMORPG",
            "MMORPG",
            "Genel modul",
            "Ayni cekirdek uzerinden yeni oyunlar icin guvenli genel profil olarak acilir.",
            "GenericMmorpg",
            IconImage,
            "#FF59D7FF",
            "Genel",
            true,
            new GameModuleDefaults(
                1,
                "GenericMmorpg",
                InputDispatchMode.PostMessage,
                AutoAttackPreset.Custom,
                "Z",
                "R",
                new ClientRect(10, 10, 160, 8),
                new ClientRect(10, 24, 160, 8),
                new ClientRect(300, 80, 220, 28),
                ["mmorpg", "game", "emulator"],
                ["game", "client", "emulator"],
                [],
                "Yeni oyunlar icin bos ama calisir genel baslangic profili."),
            Shared(),
            ["Oyun ozel profil", "Oyun ozel OCR alanlari", "Oyun ozel tus semasi"])
        ,

        new GameModuleDefinition(
            "metin2",
            "Metin2",
            "Metin2",
            "Planlandi",
            "Metin2 icin ortak HP/MP, tus/click, OCR ve profil cekirdegi hazir; oyun ozel preset paketi sonraki modulte acilacak.",
            "Metin2",
            IconImage,
            "#FF59D7FF",
            "Yakinda",
            false,
            new GameModuleDefaults(
                1,
                "Metin2",
                InputDispatchMode.PostMessage,
                AutoAttackPreset.Custom,
                "Z",
                "Space",
                new ClientRect(10, 10, 160, 8),
                new ClientRect(10, 24, 160, 8),
                new ClientRect(280, 70, 220, 28),
                ["metin2", "metin"],
                ["metin2", "client"],
                ["metin", "slot"],
                "Metin2 icin pencere anahtar ve kalibrasyon paketi planlandi."),
            Shared(),
            ["Metin2 farm profili", "Slot OCR", "Yakinda preset paketi"]),

        new GameModuleDefinition(
            "silkroad-online",
            "Silkroad Online",
            "Silkroad",
            "Planlandi",
            "Silkroad icin ortak client, bar okuma ve input cekirdegi ayrildi; oyun ozel varsayilanlar moduler olarak eklenecek.",
            "SilkroadOnline",
            IconImage,
            "#FFE2B85F",
            "Yakinda",
            false,
            new GameModuleDefaults(
                1,
                "SilkroadOnline",
                InputDispatchMode.PostMessage,
                AutoAttackPreset.Custom,
                "Tab",
                "1",
                new ClientRect(10, 10, 160, 8),
                new ClientRect(10, 24, 160, 8),
                new ClientRect(300, 80, 240, 28),
                ["silkroad", "sro"],
                ["sro", "silkroad"],
                ["mob", "party"],
                "Silkroad icin pencere anahtar ve preset paketi planlandi."),
            Shared(),
            ["Silkroad farm profili", "Party senaryolari", "Yakinda preset paketi"])
    ];

    public static GameModuleDefinition Default => Modules[0];

    private static string[] Shared()
    {
        return
        [
            "Lisans ve hesap",
            "HP/MP bar okuma",
            "Mob ismi OCR",
            "Tus/click gonderimi",
            "Profil import/export",
            "Client yonetimi"
        ];
    }
}
