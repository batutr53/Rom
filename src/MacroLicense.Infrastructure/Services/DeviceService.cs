using MacroLicense.Application.Common;
using MacroLicense.Application.DTOs;
using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Infrastructure.Persistence;

namespace MacroLicense.Infrastructure.Services;

public sealed class DeviceService : IDeviceService
{
    private readonly AppDbContext _db;
    private readonly DeviceRegistry _devices;

    public DeviceService(AppDbContext db, DeviceRegistry devices)
    {
        _db = db;
        _devices = devices;
    }

    public async Task<Result<DeviceResponse>> RegisterAsync(RegisterDeviceRequest request, RequestContext context, Guid? userId, CancellationToken cancellationToken)
    {
        var (device, isNew) = await _devices.GetOrCreateAsync(
            request.DeviceFingerprintHash,
            request.DevicePublicKeyPem,
            request.DeviceName,
            request.OsVersion,
            request.AppVersion,
            context.IpHash,
            userId,
            cancellationToken).ConfigureAwait(false);

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result<DeviceResponse>.Success(new DeviceResponse(device.Id, isNew, device.IsBlocked, device.BlockReason));
    }
}
