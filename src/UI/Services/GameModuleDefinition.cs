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
    IReadOnlyList<string> SharedFeatures,
    IReadOnlyList<string> ModuleFeatures);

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
            Shared(),
            ["Rise presetleri", "Mobil emulator hedefleme", "Client bazli combo", "Mekanik Guard"]),

        new GameModuleDefinition(
            "knight-online",
            "Knight Online",
            "Knight",
            "Yeni modul alani",
            "Knight icin ayri preset, varsayilan koordinat ve oyun penceresi kurallari bu modulle eklenecek.",
            "KnightOnline",
            IconImage,
            "#FF9B57FF",
            "Yakinda",
            false,
            Shared(),
            ["Knight job presetleri", "KO mob/slot profilleri", "PK/Farm senaryolari"]),

        new GameModuleDefinition(
            "generic-mmorpg",
            "Diger MMORPG",
            "MMORPG",
            "Genisleme alani",
            "Ayni cekirdek uzerinden yeni oyunlara ozel moduller eklemek icin hazir slot.",
            "GenericMmorpg",
            IconImage,
            "#FF59D7FF",
            "Planlandi",
            false,
            Shared(),
            ["Oyun ozel profil", "Oyun ozel OCR alanlari", "Oyun ozel tus semasi"])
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
