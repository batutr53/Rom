using MacroLicense.Application.Abstractions;
using MacroLicense.Application.Security;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Domain.Entities;
using MacroLicense.Domain.Enums;
using MacroLicense.Infrastructure.Audit;
using MacroLicense.Infrastructure.Crypto;
using MacroLicense.Infrastructure.Persistence;
using MacroLicense.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MacroLicense.UnitTests;

public sealed class AdminLicenseEntitlementTests
{
    [Fact]
    public async Task Extend_license_adds_days_from_existing_expiry()
    {
        var now = new DateTimeOffset(2026, 6, 7, 12, 0, 0, TimeSpan.Zero);
        await using var db = CreateDb();
        var service = CreateAdminService(db, now);
        var license = CreateLicense(LicensePlan.Paid7Days, now.AddDays(10), null);
        db.Licenses.Add(license);
        await db.SaveChangesAsync();

        var result = await service.ExtendLicenseAsync(
            license.Id,
            new ExtendLicenseRequest(7, false, "unit test"),
            Guid.NewGuid(),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(now.AddDays(17), license.ExpiresAtUtc);
        Assert.Null(license.UnlimitedClientsUntilUtc);
    }

    [Fact]
    public async Task Extend_expired_license_reactivates_from_now()
    {
        var now = new DateTimeOffset(2026, 6, 7, 12, 0, 0, TimeSpan.Zero);
        await using var db = CreateDb();
        var service = CreateAdminService(db, now);
        var license = CreateLicense(LicensePlan.Paid30Days, now.AddDays(-2), now.AddDays(-1));
        license.Status = LicenseStatus.Expired;
        db.Licenses.Add(license);
        await db.SaveChangesAsync();

        var result = await service.ExtendLicenseAsync(
            license.Id,
            new ExtendLicenseRequest(30, true, "reactivate"),
            Guid.NewGuid(),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(LicenseStatus.Active, license.Status);
        Assert.Equal(now.AddDays(30), license.ExpiresAtUtc);
        Assert.Equal(now.AddDays(30), license.UnlimitedClientsUntilUtc);
    }

    private static AdminLicenseService CreateAdminService(AppDbContext db, DateTimeOffset now)
    {
        var clock = new FakeClock(now);
        return new AdminLicenseService(db, clock, new AuditLogWriter(db, clock));
    }

    private static AppDbContext CreateDb()
    {
        return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options);
    }

    private static License CreateLicense(LicensePlan plan, DateTimeOffset expiresAtUtc, DateTimeOffset? unlimitedClientsUntilUtc)
    {
        return new License
        {
            Id = Guid.NewGuid(),
            LicenseType = LicenseType.Paid,
            Plan = plan,
            Status = LicenseStatus.Active,
            StartsAtUtc = expiresAtUtc.AddDays(-(int)plan),
            ExpiresAtUtc = expiresAtUtc,
            UnlimitedClientsUntilUtc = unlimitedClientsUntilUtc,
            CreatedAtUtc = expiresAtUtc.AddDays(-(int)plan),
            MaxDevices = 1
        };
    }
}

public sealed class LicenseClientLimitTests
{
    [Fact]
    public void Expired_30_day_client_entitlement_falls_back_to_three_clients()
    {
        var now = new DateTimeOffset(2026, 6, 7, 12, 0, 0, TimeSpan.Zero);
        using var db = CreateDb();
        var issuer = CreateIssuer(db, now);
        var license = CreateLicense(LicensePlan.Paid30Days, now.AddDays(7), now.AddMinutes(-1));

        var response = issuer.Issue(license, CreateDevice(now), Guid.NewGuid(), "1.0.0", null, suspicious: false);

        Assert.False(response.UnlimitedClients);
        Assert.Equal(3, response.MaxClients);
        Assert.Equal(now.AddMinutes(-1), response.UnlimitedClientsUntilUtc);
    }

    [Fact]
    public void Active_30_day_client_entitlement_allows_unlimited_clients()
    {
        var now = new DateTimeOffset(2026, 6, 7, 12, 0, 0, TimeSpan.Zero);
        using var db = CreateDb();
        var issuer = CreateIssuer(db, now);
        var unlimitedUntil = now.AddDays(30);
        var license = CreateLicense(LicensePlan.Paid30Days, now.AddDays(30), unlimitedUntil);

        var response = issuer.Issue(license, CreateDevice(now), Guid.NewGuid(), "1.0.0", null, suspicious: false);

        Assert.True(response.UnlimitedClients);
        Assert.Null(response.MaxClients);
        Assert.Equal(unlimitedUntil, response.UnlimitedClientsUntilUtc);
    }

    private static LicenseSessionIssuer CreateIssuer(AppDbContext db, DateTimeOffset now)
    {
        return new LicenseSessionIssuer(
            db,
            new FakeClock(now),
            new CryptoRandomService(),
            new FakeSessionTokenSigner(),
            Options.Create(new LicenseSecurityOptions()));
    }

    private static AppDbContext CreateDb()
    {
        return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options);
    }

    private static License CreateLicense(LicensePlan plan, DateTimeOffset expiresAtUtc, DateTimeOffset? unlimitedClientsUntilUtc)
    {
        return new License
        {
            Id = Guid.NewGuid(),
            LicenseType = LicenseType.Paid,
            Plan = plan,
            Status = LicenseStatus.Active,
            StartsAtUtc = expiresAtUtc.AddDays(-(int)plan),
            ExpiresAtUtc = expiresAtUtc,
            UnlimitedClientsUntilUtc = unlimitedClientsUntilUtc,
            CreatedAtUtc = expiresAtUtc.AddDays(-(int)plan),
            MaxDevices = 1
        };
    }

    private static Device CreateDevice(DateTimeOffset now)
    {
        return new Device
        {
            Id = Guid.NewGuid(),
            DeviceFingerprintHash = "DEVICE",
            DevicePublicKeyPem = "PUBLIC",
            DeviceName = "Test",
            OsVersion = "Windows",
            AppVersion = "1.0.0",
            FirstSeenIpHash = "IP",
            LastSeenIpHash = "IP",
            FirstSeenAtUtc = now,
            LastSeenAtUtc = now
        };
    }
}

internal sealed class FakeClock : IClock
{
    public FakeClock(DateTimeOffset utcNow)
    {
        UtcNow = utcNow;
    }

    public DateTimeOffset UtcNow { get; set; }
}
