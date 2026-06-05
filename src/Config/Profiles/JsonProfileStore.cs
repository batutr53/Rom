using System.Text.Json;
using System.Text.Json.Serialization;
using Rom.Core.Models;
using Rom.Core.Services;

namespace Rom.Config.Profiles;

public sealed class JsonProfileStore : IProfileStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonProfileStore()
        : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ROM", "profiles"))
    {
    }

    public JsonProfileStore(string profilesDirectory)
    {
        ProfilesDirectory = profilesDirectory;
    }

    public string ProfilesDirectory { get; }

    public async Task<AppProfile> LoadAsync(string profileName, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(ProfilesDirectory);
        var path = GetPath(profileName);
        if (!File.Exists(path))
        {
            var profile = new AppProfile { Name = profileName };
            await SaveAsync(profile, cancellationToken).ConfigureAwait(false);
            return profile;
        }

        await using var stream = File.OpenRead(path);
        var loaded = await JsonSerializer.DeserializeAsync<AppProfile>(stream, SerializerOptions, cancellationToken)
            .ConfigureAwait(false);

        var result = loaded ?? new AppProfile { Name = profileName };
        EnsureEightClients(result);
        return result;
    }

    public async Task SaveAsync(AppProfile profile, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(ProfilesDirectory);
        EnsureEightClients(profile);
        var path = GetPath(profile.Name);
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, profile, SerializerOptions, cancellationToken).ConfigureAwait(false);
    }

    private string GetPath(string profileName)
    {
        var safeName = string.Join("_", profileName.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
        return Path.Combine(ProfilesDirectory, $"{safeName}.json");
    }

    private static void EnsureEightClients(AppProfile profile)
    {
        profile.Clients ??= [];
        for (var index = profile.Clients.Count + 1; index <= 8; index++)
        {
            profile.Clients.Add(ClientProfile.CreateDefault(index));
        }

        foreach (var client in profile.Clients)
        {
            if (client.MacroSlots.Count == 0)
            {
                client.MacroSlots = Enumerable.Range(1, 8).Select(MacroSlotSettings.CreateDefault).ToList();
            }

            if (client.ClickSlots.Count == 0)
            {
                client.ClickSlots =
                [
                    new ClickSlotSettings { Name = "Y", PeriodMs = 1000 },
                    new ClickSlotSettings { Name = "Extra1", PeriodMs = 1500 },
                    new ClickSlotSettings { Name = "Extra2", PeriodMs = 2000 },
                    new ClickSlotSettings { Name = "Extra3", PeriodMs = 2500 }
                ];
            }
        }
    }
}
