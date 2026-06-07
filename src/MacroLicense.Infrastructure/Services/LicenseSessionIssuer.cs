using MacroLicense.Application.Abstractions;
using MacroLicense.Application.Security;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Domain.Entities;
using MacroLicense.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

namespace MacroLicense.Infrastructure.Services;

public sealed class LicenseSessionIssuer
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    private readonly ICryptoRandomService _random;
    private readonly ISessionTokenSigner _signer;
    private readonly LicenseSecurityOptions _options;

    public LicenseSessionIssuer(
        AppDbContext db,
        IClock clock,
        ICryptoRandomService random,
        ISessionTokenSigner signer,
        IOptions<LicenseSecurityOptions> options)
    {
        _db = db;
        _clock = clock;
        _random = random;
        _signer = signer;
        _options = options.Value;
    }

    public LicenseSessionResponse Issue(License license, Device device, Guid? userId, string appVersion, string? integrityHash, bool suspicious)
    {
        var now = _clock.UtcNow;
        var sessionExpires = now.AddMinutes(_options.SessionTokenMinutes);
        var graceUntil = now.AddMinutes(_options.OfflineGraceMinutes);
        var tokenId = _random.GetBase64Url(32);
        var features = LicenseFeatureSet.DefaultMacroFeatures.Features;
        var unlimitedClients = license.UnlimitedClientsUntilUtc is { } until && until > now;
        int? maxClients = unlimitedClients ? null : 3;

        var session = new LicenseSession
        {
            Id = Guid.NewGuid(),
            LicenseId = license.Id,
            DeviceId = device.Id,
            UserId = userId,
            SessionTokenId = tokenId,
            IssuedAtUtc = now,
            ExpiresAtUtc = sessionExpires,
            OfflineGraceUntilUtc = graceUntil,
            LastHeartbeatAtUtc = now,
            ClientAppVersion = appVersion,
            ClientIntegrityHash = integrityHash,
            IsSuspicious = suspicious
        };

        _db.LicenseSessions.Add(session);

        var signed = _signer.Sign(new LicenseSessionDescriptor(
            tokenId,
            userId,
            license.Id,
            device.Id,
            license.Plan,
            maxClients,
            unlimitedClients,
            license.UnlimitedClientsUntilUtc,
            features,
            now,
            sessionExpires,
            graceUntil));

        return new LicenseSessionResponse(
            true,
            LicenseMappings.ToContract(license.Plan),
            license.Id,
            device.Id,
            license.ExpiresAtUtc,
            now,
            signed.Token,
            signed.ExpiresAtUtc,
            signed.OfflineGraceUntilUtc,
            maxClients,
            unlimitedClients,
            license.UnlimitedClientsUntilUtc,
            features);
    }
}
