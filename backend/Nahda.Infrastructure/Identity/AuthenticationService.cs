using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Nahda.Application.Authentication;
using Nahda.Domain.Entities;
using Nahda.Domain.Enums;
using Nahda.Domain.ValueObjects;
using Nahda.Infrastructure.Persistence;

namespace Nahda.Infrastructure.Identity;

public sealed class AuthenticationService(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signInManager,
    RoleManager<IdentityRole<Guid>> roles,
    NahdaDbContext db,
    IOptions<AuthTokenOptions> tokenOptions) : IAuthenticationService
{
    private const int MaximumUserAgentLength = 500;
    private readonly AuthTokenOptions _tokenOptions = tokenOptions.Value;

    public async Task<bool> RegisterAsync(RegisterAccountCommand command)
    {
        if (!LibyanMobileNumber.TryParse(command.PhoneNumber, out var phone) ||
            string.IsNullOrWhiteSpace(command.FullName) ||
            command.FullName.Trim().Length is < 2 or > 200 ||
            !RegistrationPasswordPolicy.IsValid(command.Password) ||
            !Enum.IsDefined(command.AccountType) ||
            command.AccountType is not (AccountType.YoungMan or AccountType.Guardian))
        {
            return false;
        }

        // The same 202 response is returned for a new and an existing phone number (OQ-02).
        if (await users.FindByNameAsync(phone.E164) is not null)
            return true;

        var roleName = command.AccountType.ToString();
        await EnsureRoleExistsAsync(roleName);
        var now = DateTime.UtcNow;
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = phone.E164,
            PhoneNumber = phone.E164,
            NormalizedPhoneNumber = phone.E164,
            PhoneNumberConfirmed = false,
            AccountType = command.AccountType,
            AccountStatus = AccountStatus.Active,
            FullName = command.FullName.Trim(),
            LockoutEnabled = true,
            CreatedAt = now,
            LastLoginIp = NormalizeMetadata(command.ClientInfo.IpAddress, 45),
            LastUserAgent = NormalizeMetadata(command.ClientInfo.UserAgent, MaximumUserAgentLength)
        };

        IdentityResult createResult;
        try
        {
            createResult = await users.CreateAsync(user, command.Password);
        }
        catch (DbUpdateException)
        {
            // The unique phone index remains the source of truth if two registrations race.
            if (await users.FindByNameAsync(phone.E164) is not null)
                return true;
            throw;
        }

        if (!createResult.Succeeded)
        {
            return createResult.Errors.Any(error =>
                error.Code is "DuplicateUserName" or "DuplicateEmail");
        }

        var roleResult = await users.AddToRoleAsync(user, roleName);
        if (!roleResult.Succeeded)
        {
            await users.DeleteAsync(user);
            throw new InvalidOperationException("Could not assign the account type role.");
        }

        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = user.Id,
            Action = "Auth.Registered",
            EntityType = "User",
            EntityId = user.Id.ToString(),
            IpAddress = NormalizeMetadata(command.ClientInfo.IpAddress, 45),
            UserAgent = NormalizeMetadata(command.ClientInfo.UserAgent, MaximumUserAgentLength),
            CreatedAt = now
        });
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<AuthenticationResult> LoginAsync(LoginCommand command)
    {
        if (!LibyanMobileNumber.TryParse(command.PhoneNumber, out var phone))
            return new AuthenticationResult(AuthenticationOutcome.InvalidCredentials);

        var user = await users.FindByNameAsync(phone.E164);
        if (user is null)
            return new AuthenticationResult(AuthenticationOutcome.InvalidCredentials);

        var signIn = await signInManager.CheckPasswordSignInAsync(user, command.Password, lockoutOnFailure: true);
        if (signIn.IsLockedOut)
            return new AuthenticationResult(AuthenticationOutcome.LockedOut);
        if (!signIn.Succeeded)
            return new AuthenticationResult(AuthenticationOutcome.InvalidCredentials);
        if (user.AccountStatus != AccountStatus.Active)
            return new AuthenticationResult(AuthenticationOutcome.AccountUnavailable);

        var now = DateTime.UtcNow;
        user.LastLoginAt = now;
        user.LastLoginIp = NormalizeMetadata(command.ClientInfo.IpAddress, 45);
        user.LastUserAgent = NormalizeMetadata(command.ClientInfo.UserAgent, MaximumUserAgentLength);
        user.UpdatedAt = now;

        var updateResult = await users.UpdateAsync(user);
        if (!updateResult.Succeeded)
            throw new InvalidOperationException("Could not update the user's login metadata.");

        return new AuthenticationResult(
            AuthenticationOutcome.Success,
            await CreateSessionAsync(user, command.ClientInfo, now));
    }

    public async Task<AuthenticationResult> RefreshAsync(string? refreshToken, AuthClientInfo clientInfo)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return new AuthenticationResult(AuthenticationOutcome.InvalidRefreshToken);

        var now = DateTime.UtcNow;
        var tokenHash = HashToken(refreshToken);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(token => token.TokenHash == tokenHash);
        if (stored is null || stored.RevokedAt is not null || stored.ExpiresAt <= now)
            return new AuthenticationResult(AuthenticationOutcome.InvalidRefreshToken);

        var user = await users.FindByIdAsync(stored.UserId.ToString());
        if (user is null || user.AccountStatus != AccountStatus.Active)
        {
            await db.RefreshTokens
                .Where(token => token.Id == stored.Id && token.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedAt, now));
            await transaction.CommitAsync();
            return new AuthenticationResult(AuthenticationOutcome.AccountUnavailable);
        }

        var roleNames = await users.GetRolesAsync(user);
        var rawReplacement = CreateRefreshToken();
        var replacementId = Guid.NewGuid();
        var expiresAt = now.AddDays(_tokenOptions.RefreshTokenDays);
        var replacement = new RefreshToken
        {
            Id = replacementId,
            UserId = user.Id,
            TokenHash = HashToken(rawReplacement),
            ExpiresAt = expiresAt,
            IpAddress = NormalizeMetadata(clientInfo.IpAddress, 45),
            UserAgent = NormalizeMetadata(clientInfo.UserAgent, MaximumUserAgentLength),
            CreatedAt = now
        };
        var newSession = CreateSessionResponse(user, roleNames, rawReplacement, now, expiresAt);

        // Insert the replacement first so the self-referencing FK is valid when the old row is updated.
        // Both operations are in the same transaction; a failed conditional update rolls this insert back.
        db.RefreshTokens.Add(replacement);
        await db.SaveChangesAsync();

        // Conditional update guarantees only one concurrent refresh can consume the old token.
        var revoked = await db.RefreshTokens
            .Where(token => token.Id == stored.Id && token.RevokedAt == null && token.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(token => token.RevokedAt, now)
                .SetProperty(token => token.ReplacedByTokenId, replacementId));
        if (revoked != 1)
        {
            await transaction.RollbackAsync();
            return new AuthenticationResult(AuthenticationOutcome.InvalidRefreshToken);
        }

        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = user.Id,
            Action = "Auth.RefreshTokenRotated",
            EntityType = "RefreshToken",
            EntityId = replacementId.ToString(),
            IpAddress = NormalizeMetadata(clientInfo.IpAddress, 45),
            UserAgent = NormalizeMetadata(clientInfo.UserAgent, MaximumUserAgentLength),
            CreatedAt = now
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new AuthenticationResult(AuthenticationOutcome.Success, newSession);
    }

    public async Task RevokeRefreshTokenAsync(Guid userId, string? refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return;

        var tokenHash = HashToken(refreshToken);
        var now = DateTime.UtcNow;
        var token = await db.RefreshTokens
            .Where(item => item.UserId == userId && item.TokenHash == tokenHash && item.RevokedAt == null)
            .Select(item => new { item.Id })
            .SingleOrDefaultAsync();
        if (token is null)
            return;

        await db.RefreshTokens
            .Where(item => item.Id == token.Id && item.UserId == userId && item.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.RevokedAt, now));
    }

    public async Task<AuthenticatedUser?> GetUserAsync(Guid userId)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user is null ? null : ToAuthenticatedUser(user);
    }

    private async Task<AuthSession> CreateSessionAsync(ApplicationUser user, AuthClientInfo clientInfo, DateTime now)
    {
        var rawRefreshToken = CreateRefreshToken();
        var refreshExpiresAt = now.AddDays(_tokenOptions.RefreshTokenDays);
        var refreshRecord = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = HashToken(rawRefreshToken),
            ExpiresAt = refreshExpiresAt,
            IpAddress = NormalizeMetadata(clientInfo.IpAddress, 45),
            UserAgent = NormalizeMetadata(clientInfo.UserAgent, MaximumUserAgentLength),
            CreatedAt = now
        };
        var roleNames = await users.GetRolesAsync(user);
        db.RefreshTokens.Add(refreshRecord);
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = user.Id,
            Action = "Auth.LoginSucceeded",
            EntityType = "User",
            EntityId = user.Id.ToString(),
            IpAddress = NormalizeMetadata(clientInfo.IpAddress, 45),
            UserAgent = NormalizeMetadata(clientInfo.UserAgent, MaximumUserAgentLength),
            CreatedAt = now
        });
        await db.SaveChangesAsync();

        return CreateSessionResponse(user, roleNames, rawRefreshToken, now, refreshExpiresAt);
    }

    private AuthSession CreateSessionResponse(
        ApplicationUser user,
        IEnumerable<string> roleNames,
        string rawRefreshToken,
        DateTime now,
        DateTime refreshExpiresAt)
    {
        var expiresAt = now.AddMinutes(_tokenOptions.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new("phone", user.PhoneNumber ?? string.Empty),
            new("accountType", user.AccountType.ToString())
        };
        claims.AddRange(roleNames.Select(role => new Claim("role", role)));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_tokenOptions.SigningKey));
        var signingCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _tokenOptions.Issuer,
            audience: _tokenOptions.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: signingCredentials);
        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

        return new AuthSession(
            ToAuthenticatedUser(user),
            accessToken,
            new DateTimeOffset(expiresAt, TimeSpan.Zero),
            rawRefreshToken,
            new DateTimeOffset(refreshExpiresAt, TimeSpan.Zero));
    }

    private async Task EnsureRoleExistsAsync(string roleName)
    {
        if (await roles.RoleExistsAsync(roleName))
            return;

        var result = await roles.CreateAsync(new IdentityRole<Guid>(roleName));
        if (!result.Succeeded && !await roles.RoleExistsAsync(roleName))
            throw new InvalidOperationException("Could not provision the account type role.");
    }

    private static AuthenticatedUser ToAuthenticatedUser(ApplicationUser user) => new(
        user.Id,
        user.PhoneNumber ?? string.Empty,
        user.FullName,
        user.AccountType,
        user.AccountStatus);

    private static string CreateRefreshToken()
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        return token.TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string? NormalizeMetadata(string? value, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var normalized = value.Trim();
        return normalized.Length <= maximumLength ? normalized : normalized[..maximumLength];
    }
}
