using MacroLicense.Application.Abstractions;
using MacroLicense.Application.Common;
using MacroLicense.Application.DTOs;
using MacroLicense.Application.Security;
using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Domain.Entities;
using MacroLicense.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

namespace MacroLicense.Infrastructure.Services;

public sealed class DeviceChallengeService : IDeviceChallengeService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    private readonly ICryptoRandomService _random;
    private readonly INonceStore _nonceStore;
    private readonly LicenseSecurityOptions _options;

    public DeviceChallengeService(
        AppDbContext db,
        IClock clock,
        ICryptoRandomService random,
        INonceStore nonceStore,
        IOptions<LicenseSecurityOptions> options)
    {
        _db = db;
        _clock = clock;
        _random = random;
        _nonceStore = nonceStore;
        _options = options.Value;
    }

    public async Task<Result<ValidationChallengeResponse>> CreateAsync(ValidationChallengeRequest request, RequestContext context, CancellationToken cancellationToken)
    {
        var purpose = LicenseMappings.ToDomain(request.Purpose);
        var nonce = _random.GetBase64Url(24);
        var expiresAt = _clock.UtcNow.AddMinutes(5);
        var reserved = await _nonceStore.TryReserveAsync(purpose.ToString(), nonce, TimeSpan.FromMinutes(5), cancellationToken).ConfigureAwait(false);
        if (!reserved)
        {
            return Result<ValidationChallengeResponse>.Failure("NonceCollision", "Could not reserve nonce.");
        }

        _db.DeviceChallenges.Add(new DeviceChallenge
        {
            Id = Guid.NewGuid(),
            DeviceId = request.DeviceId == Guid.Empty ? null : request.DeviceId,
            Nonce = nonce,
            Purpose = purpose,
            CreatedAtUtc = _clock.UtcNow,
            ExpiresAtUtc = expiresAt,
            IpHash = context.IpHash
        });

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result<ValidationChallengeResponse>.Success(new ValidationChallengeResponse(nonce, expiresAt));
    }
}
