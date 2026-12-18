using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MacroLicense.Application.Abstractions;
using MacroLicense.Application.Common;
using MacroLicense.Application.DTOs;
using MacroLicense.Application.Security;
using MacroLicense.Application.Services;
using MacroLicense.Contracts.RequestResponseContracts;
using MacroLicense.Infrastructure.Crypto;
using MacroLicense.Infrastructure.Identity;
using MacroLicense.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MacroLicense.Infrastructure.Services;

public sealed class UserAccountService : IUserAccountService
{
    private const string RefreshTokenProvider = "MacroLicense";
    private const string RefreshTokenName = "RefreshToken";

    private readonly UserManager<ApplicationUser> _users;
    private readonly AppDbContext _db;
    private readonly IClock _clock;
    private readonly ICryptoRandomService _random;
    private readonly IServerSecretProvider _secrets;
    private readonly JwtOptions _jwtOptions;

    public UserAccountService(
        UserManager<ApplicationUser> users,
        AppDbContext db,
        IClock clock,
        ICryptoRandomService random,
        IServerSecretProvider secrets,
        IOptions<JwtOptions> jwtOptions)
    {
        _users = users;
        _db = db;
        _clock = clock;
        _random = random;
        _secrets = secrets;
        _jwtOptions = jwtOptions.Value;
    }

    public async Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, RequestContext context, CancellationToken cancellationToken)
    {
        var existing = await _users.FindByEmailAsync(request.Email).ConfigureAwait(false);
        if (existing is not null)
        {
            return Result<AuthResponse>.Failure("EmailAlreadyRegistered", "Email is already registered.");
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = true,
            CreatedAtUtc = _clock.UtcNow
        };

        var result = await _users.CreateAsync(user, request.Password).ConfigureAwait(false);
        if (!result.Succeeded)
        {
            return Result<AuthResponse>.Failure("RegistrationFailed", string.Join("; ", result.Errors.Select(x => x.Description)));
        }

        await _users.AddToRoleAsync(user, "Customer").ConfigureAwait(false);
        return Result<AuthResponse>.Success(await CreateAuthResponseAsync(user).ConfigureAwait(false));
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, RequestContext context, CancellationToken cancellationToken)
    {
        var login = NormalizeLoginIdentifier(request.Email);
        var user = await _users.FindByEmailAsync(login).ConfigureAwait(false);
        if (user is null || user.IsBlocked || !await _users.CheckPasswordAsync(user, request.Password).ConfigureAwait(false))
        {
            return Result<AuthResponse>.Failure("InvalidCredentials", "Email or password is invalid.");
        }

        user.LastLoginAtUtc = _clock.UtcNow;
        await _users.UpdateAsync(user).ConfigureAwait(false);
        return Result<AuthResponse>.Success(await CreateAuthResponseAsync(user).ConfigureAwait(false));
    }

    private static string NormalizeLoginIdentifier(string value)
    {
        var login = value.Trim();
        return login.Contains('@', StringComparison.Ordinal)
            ? login
            : $"{login}@babemacro.local";
    }

    public async Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var tokenRecord = await _db.UserTokens.FirstOrDefaultAsync(
            x => x.LoginProvider == RefreshTokenProvider && x.Name == RefreshTokenName && x.Value == request.RefreshToken,
            cancellationToken).ConfigureAwait(false);
        if (tokenRecord is null)
        {
            return Result<AuthResponse>.Failure("RefreshInvalid", "Refresh token is invalid.");
        }

        var user = await _users.FindByIdAsync(tokenRecord.UserId.ToString()).ConfigureAwait(false);
        if (user is null || user.IsBlocked)
        {
            return Result<AuthResponse>.Failure("RefreshInvalid", "Refresh token is invalid.");
        }

        return Result<AuthResponse>.Success(await CreateAuthResponseAsync(user).ConfigureAwait(false));
    }

    private async Task<AuthResponse> CreateAuthResponseAsync(ApplicationUser user)
    {
        var now = _clock.UtcNow;
        var expires = now.AddMinutes(_jwtOptions.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString("D")),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(ClaimTypes.NameIdentifier, user.Id.ToString("D")),
            new(ClaimTypes.Email, user.Email ?? string.Empty)
        };

        var roles = await _users.GetRolesAsync(user).ConfigureAwait(false);
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secrets.GetJwtSigningKey()));
        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        var refreshToken = _random.GetBase64Url(48);
        await _users.SetAuthenticationTokenAsync(user, RefreshTokenProvider, RefreshTokenName, refreshToken).ConfigureAwait(false);

        return new AuthResponse(
            user.Id,
            user.Email ?? string.Empty,
            new JwtSecurityTokenHandler().WriteToken(token),
            expires,
            refreshToken);
    }
}
