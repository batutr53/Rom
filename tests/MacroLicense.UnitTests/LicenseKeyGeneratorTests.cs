using MacroLicense.Application.Abstractions;
using MacroLicense.Application.Security;
using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Domain.Enums;
using MacroLicense.Domain.Entities;
using MacroLicense.Infrastructure.Audit;
using MacroLicense.Infrastructure.Clock;
using MacroLicense.Infrastructure.Crypto;
using MacroLicense.Infrastructure.Persistence;
using MacroLicense.Infrastructure.Redis;
using MacroLicense.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MacroLicense.UnitTests;

public sealed class LicenseKeyGeneratorTests
{
    [Fact]
    public void Generated_key_roundtrips_without_plaintext_secret_storage()
    {
        Environment.SetEnvironmentVariable("MACRO_LICENSE_PEPPER", "unit-test-pepper-with-enough-entropy");
        var generator = CreateGenerator();

        var generated = generator.Generate(LicensePlan.Paid30Days);
        var parsed = generator.TryParse(generated.PlainTextKey);

        Assert.NotNull(parsed);
        Assert.Equal(generated.KeyId, parsed!.KeyId);
        Assert.True(generator.VerifySecret(generated.SecretHash, parsed.Secret));
        Assert.DoesNotContain(parsed.Secret, generated.SecretHash, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Invalid_key_checksum_is_rejected()
    {
        Environment.SetEnvironmentVariable("MACRO_LICENSE_PEPPER", "unit-test-pepper-with-enough-entropy");
        var generator = CreateGenerator();
        var generated = generator.Generate(LicensePlan.Paid7Days);
        var parts = generated.PlainTextKey.Split('-');
        parts[3] = parts[3][0] == 'A' ? "BBBBBBB" : "AAAAAAA";
        var tampered = string.Join('-', parts);

        Assert.Null(generator.TryParse(tampered));
    }

    private static LicenseKeyGenerator CreateGenerator()
    {
        var options = Options.Create(new LicenseSecurityOptions());
        var jwt = Options.Create(new JwtOptions());
        return new LicenseKeyGenerator(new CryptoRandomService(), new ServerSecretProvider(options, jwt));
    }
}

public sealed class TrialServiceTests
{
    [Fact]
    public async Task Same_public_ip_cannot_claim_second_trial()
    {
        var db = CreateDb();
        var service = CreateTrialService(db);

        var first = await service.StartTrialAsync(CreateTrial("DEVICE_A"), Context("IP_HASH_A"), CancellationToken.None);
        var second = await service.StartTrialAsync(CreateTrial("DEVICE_B"), Context("IP_HASH_A"), CancellationToken.None);

        Assert.True(first.Succeeded);
        Assert.False(second.Succeeded);
        Assert.Equal("TrialAlreadyUsed", second.Code);
    }

    [Fact]
    public async Task Same_device_cannot_claim_second_trial_from_different_ip()
    {
        var db = CreateDb();
        var service = CreateTrialService(db);

        var first = await service.StartTrialAsync(CreateTrial("DEVICE_A"), Context("IP_HASH_A"), CancellationToken.None);
        var second = await service.StartTrialAsync(CreateTrial("DEVICE_A"), Context("IP_HASH_B"), CancellationToken.None);

        Assert.True(first.Succeeded);
        Assert.False(second.Succeeded);
        Assert.Equal("TrialAlreadyUsed", second.Code);
    }

    private static TrialService CreateTrialService(AppDbContext db)
    {
        IClock clock = new SystemClock();
        var audit = new AuditLogWriter(db, clock);
        var registry = new DeviceRegistry(db, clock);
        var issuer = new LicenseSessionIssuer(
            db,
            clock,
            new CryptoRandomService(),
            new FakeSessionTokenSigner(),
            Options.Create(new LicenseSecurityOptions()));

        return new TrialService(db, clock, Options.Create(new LicenseSecurityOptions()), registry, issuer, audit);
    }

    internal static AppDbContext CreateDbForSessionIssuer()
    {
        return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options);
    }

    private static AppDbContext CreateDb() => CreateDbForSessionIssuer();

    private static StartTrialRequest CreateTrial(string fingerprint)
    {
        return new StartTrialRequest(
            null,
            null,
            fingerprint,
            """
            -----BEGIN PUBLIC KEY-----
            MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEtesttesttesttesttesttesttest
            -----END PUBLIC KEY-----
            """,
            "Test PC",
            "Windows",
            "1.0.0");
    }

    private static MacroLicense.Application.DTOs.RequestContext Context(string ipHash)
    {
        return new MacroLicense.Application.DTOs.RequestContext("127.0.0.1", ipHash, "unit-test", Guid.NewGuid().ToString("N"), null);
    }
}

public sealed class LicenseSessionIssuerTests
{
    [Fact]
    public void Non_30_day_license_returns_three_client_limit()
    {
        var db = TrialServiceTests.CreateDbForSessionIssuer();
        var issuer = CreateIssuer(db);
        var now = DateTimeOffset.UtcNow;

        var response = issuer.Issue(
            CreateLicense(LicensePlan.Paid7Days, now.AddDays(7), null),
            CreateDevice(),
            Guid.NewGuid(),
            "1.0.0",
            null,
            suspicious: false);

        Assert.False(response.UnlimitedClients);
        Assert.Equal(3, response.MaxClients);
        Assert.Null(response.UnlimitedClientsUntilUtc);
    }

    [Fact]
    public void Active_30_day_entitlement_returns_unlimited_clients()
    {
        var db = TrialServiceTests.CreateDbForSessionIssuer();
        var issuer = CreateIssuer(db);
        var now = DateTimeOffset.UtcNow;
        var unlimitedUntil = now.AddDays(30);

        var response = issuer.Issue(
            CreateLicense(LicensePlan.Paid30Days, now.AddDays(30), unlimitedUntil),
            CreateDevice(),
            Guid.NewGuid(),
            "1.0.0",
            null,
            suspicious: false);

        Assert.True(response.UnlimitedClients);
        Assert.Null(response.MaxClients);
        Assert.Equal(unlimitedUntil, response.UnlimitedClientsUntilUtc);
    }

    private static LicenseSessionIssuer CreateIssuer(AppDbContext db)
    {
        IClock clock = new SystemClock();
        return new LicenseSessionIssuer(
            db,
            clock,
            new CryptoRandomService(),
            new FakeSessionTokenSigner(),
            Options.Create(new LicenseSecurityOptions()));
    }

    private static License CreateLicense(LicensePlan plan, DateTimeOffset expiresAtUtc, DateTimeOffset? unlimitedClientsUntilUtc)
    {
        return new License
        {
            Id = Guid.NewGuid(),
            LicenseType = LicenseType.Paid,
            Plan = plan,
            Status = LicenseStatus.Active,
            StartsAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = expiresAtUtc,
            UnlimitedClientsUntilUtc = unlimitedClientsUntilUtc,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            MaxDevices = 1
        };
    }

    private static Device CreateDevice()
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
            FirstSeenAtUtc = DateTimeOffset.UtcNow,
            LastSeenAtUtc = DateTimeOffset.UtcNow
        };
    }
}

internal sealed class FakeSessionTokenSigner : ISessionTokenSigner
{
    public SignedLicenseSession Sign(LicenseSessionDescriptor descriptor)
    {
        return new SignedLicenseSession("token-" + descriptor.SessionTokenId, descriptor.SessionTokenId, descriptor.ExpiresAtUtc, descriptor.OfflineGraceUntilUtc);
    }
}
