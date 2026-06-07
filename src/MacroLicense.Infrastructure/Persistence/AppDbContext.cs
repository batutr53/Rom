using MacroLicense.Domain.Entities;
using MacroLicense.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MacroLicense.Infrastructure.Persistence;

public sealed class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<MacroLicense.Domain.Entities.User> DomainUsers => Set<MacroLicense.Domain.Entities.User>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<TrialClaim> TrialClaims => Set<TrialClaim>();
    public DbSet<License> Licenses => Set<License>();
    public DbSet<LicenseKey> LicenseKeys => Set<LicenseKey>();
    public DbSet<LicenseActivation> LicenseActivations => Set<LicenseActivation>();
    public DbSet<LicenseSession> LicenseSessions => Set<LicenseSession>();
    public DbSet<DeviceChallenge> DeviceChallenges => Set<DeviceChallenge>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<IpBlockList> IpBlockList => Set<IpBlockList>();
    public DbSet<AdminGeneratedKeyBatch> AdminGeneratedKeyBatches => Set<AdminGeneratedKeyBatch>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<MacroLicense.Domain.Entities.User>(entity =>
        {
            entity.ToTable("DomainUsers");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).HasMaxLength(256).IsRequired();
            entity.HasIndex(x => x.Email).IsUnique();
        });

        builder.Entity<Device>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DeviceFingerprintHash).HasMaxLength(128).IsRequired();
            entity.Property(x => x.DevicePublicKeyPem).HasMaxLength(4096).IsRequired();
            entity.Property(x => x.DeviceName).HasMaxLength(256).IsRequired();
            entity.Property(x => x.OsVersion).HasMaxLength(128).IsRequired();
            entity.Property(x => x.AppVersion).HasMaxLength(64).IsRequired();
            entity.Property(x => x.FirstSeenIpHash).HasMaxLength(128).IsRequired();
            entity.Property(x => x.LastSeenIpHash).HasMaxLength(128).IsRequired();
            entity.Property(x => x.BlockReason).HasMaxLength(512);
            entity.HasIndex(x => x.DeviceFingerprintHash).IsUnique();
        });

        builder.Entity<TrialClaim>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DeviceFingerprintHash).HasMaxLength(128).IsRequired();
            entity.Property(x => x.IpHash).HasMaxLength(128).IsRequired();
            entity.Property(x => x.AppVersion).HasMaxLength(64).IsRequired();
            entity.Property(x => x.UserAgent).HasMaxLength(512);
            entity.HasIndex(x => x.DeviceFingerprintHash).IsUnique();
            entity.HasIndex(x => x.IpHash).IsUnique();
            entity.HasOne(x => x.License).WithMany().HasForeignKey(x => x.LicenseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Device).WithMany().HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<License>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.LicenseType).HasConversion<int>();
            entity.Property(x => x.Plan).HasConversion<int>();
            entity.Property(x => x.Status).HasConversion<int>();
            entity.Property(x => x.RevokeReason).HasMaxLength(512);
            entity.HasIndex(x => new { x.UserId, x.Status });
            entity.HasIndex(x => x.ExpiresAtUtc);
        });

        builder.Entity<LicenseKey>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.KeyId).HasMaxLength(64).IsRequired();
            entity.Property(x => x.SecretHash).HasMaxLength(128).IsRequired();
            entity.Property(x => x.Plan).HasConversion<int>();
            entity.Property(x => x.Status).HasConversion<int>();
            entity.Property(x => x.Notes).HasMaxLength(512);
            entity.HasIndex(x => x.KeyId).IsUnique();
            entity.HasIndex(x => x.BatchId);
        });

        builder.Entity<LicenseActivation>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.IpHash).HasMaxLength(128).IsRequired();
            entity.Property(x => x.DeactivationReason).HasMaxLength(512);
            entity.HasIndex(x => new { x.LicenseId, x.DeviceId }).IsUnique();
            entity.HasIndex(x => new { x.DeviceId, x.IsActive });
            entity.HasOne(x => x.License).WithMany(x => x.Activations).HasForeignKey(x => x.LicenseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Device).WithMany(x => x.Activations).HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<LicenseSession>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SessionTokenId).HasMaxLength(128).IsRequired();
            entity.Property(x => x.ClientAppVersion).HasMaxLength(64).IsRequired();
            entity.Property(x => x.ClientIntegrityHash).HasMaxLength(128);
            entity.HasIndex(x => x.SessionTokenId).IsUnique();
            entity.HasIndex(x => new { x.LicenseId, x.DeviceId, x.ExpiresAtUtc });
            entity.HasOne(x => x.License).WithMany(x => x.Sessions).HasForeignKey(x => x.LicenseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Device).WithMany(x => x.Sessions).HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<DeviceChallenge>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Nonce).HasMaxLength(128).IsRequired();
            entity.Property(x => x.Purpose).HasConversion<int>();
            entity.Property(x => x.IpHash).HasMaxLength(128).IsRequired();
            entity.HasIndex(x => x.Nonce).IsUnique();
        });

        builder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.EventType).HasMaxLength(128).IsRequired();
            entity.Property(x => x.Severity).HasConversion<int>();
            entity.Property(x => x.IpHash).HasMaxLength(128);
            entity.Property(x => x.Message).HasMaxLength(2048).IsRequired();
            entity.Property(x => x.MetadataJson).HasColumnType("text").IsRequired();
            entity.HasIndex(x => x.CreatedAtUtc);
            entity.HasIndex(x => new { x.EventType, x.Severity });
        });

        builder.Entity<IpBlockList>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.IpHash).HasMaxLength(128).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(512).IsRequired();
            entity.HasIndex(x => x.IpHash).IsUnique();
        });

        builder.Entity<AdminGeneratedKeyBatch>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Plan).HasConversion<int>();
            entity.Property(x => x.Notes).HasMaxLength(512);
        });
    }
}
