using MacroLicense.Application.Abstractions;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Domain.Entities;
using MacroLicense.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace MacroLicense.Infrastructure.Services;

public sealed class DeviceRegistry
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;

    public DeviceRegistry(AppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<(Device Device, bool IsNew)> GetOrCreateAsync(
        string deviceFingerprintHash,
        string devicePublicKeyPem,
        string deviceName,
        string osVersion,
        string appVersion,
        string ipHash,
        Guid? userId,
        CancellationToken cancellationToken)
    {
        var normalizedFingerprint = deviceFingerprintHash.Trim();
        var device = await _db.Devices
            .FirstOrDefaultAsync(x => x.DeviceFingerprintHash == normalizedFingerprint, cancellationToken)
            .ConfigureAwait(false);

        if (device is not null)
        {
            device.UserId ??= userId;
            if (string.IsNullOrWhiteSpace(device.DevicePublicKeyPem) || !IsValidPublicKeyPem(device.DevicePublicKeyPem))
            {
                device.DevicePublicKeyPem = devicePublicKeyPem;
            }
            device.DeviceName = deviceName;
            device.OsVersion = osVersion;
            device.AppVersion = appVersion;
            device.LastSeenIpHash = ipHash;
            device.LastSeenAtUtc = _clock.UtcNow;
            return (device, false);
        }

        device = new Device
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            DeviceFingerprintHash = normalizedFingerprint,
            DevicePublicKeyPem = devicePublicKeyPem,
            DeviceName = deviceName,
            OsVersion = osVersion,
            AppVersion = appVersion,
            FirstSeenIpHash = ipHash,
            LastSeenIpHash = ipHash,
            FirstSeenAtUtc = _clock.UtcNow,
            LastSeenAtUtc = _clock.UtcNow
        };

        _db.Devices.Add(device);
        return (device, true);
    }

    private static bool IsValidPublicKeyPem(string publicKeyPem)
    {
        try
        {
            using var key = ECDsa.Create();
            key.ImportFromPem(publicKeyPem);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    public Task<Device?> FindAsync(Guid deviceId, CancellationToken cancellationToken)
    {
        return _db.Devices.FirstOrDefaultAsync(x => x.Id == deviceId, cancellationToken);
    }
}
