using Nahda.Domain.Enums;

namespace Nahda.Application.Authentication;

public sealed record AuthClientInfo(string? IpAddress, string? UserAgent);

public sealed record RegisterAccountCommand(
    string PhoneNumber,
    string Password,
    string FullName,
    AccountType AccountType,
    AuthClientInfo ClientInfo);

public sealed record LoginCommand(
    string PhoneNumber,
    string Password,
    AuthClientInfo ClientInfo);

public enum AuthenticationOutcome
{
    Success,
    InvalidCredentials,
    LockedOut,
    AccountUnavailable,
    InvalidRefreshToken
}

public sealed record AuthenticatedUser(
    Guid UserId,
    string PhoneNumber,
    string FullName,
    AccountType AccountType,
    AccountStatus AccountStatus);

public sealed record AuthSession(
    AuthenticatedUser User,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);

public sealed record AuthenticationResult(
    AuthenticationOutcome Outcome,
    AuthSession? Session = null);

public interface IAuthenticationService
{
    /// <summary>Returns false for invalid input. Duplicate numbers intentionally return true too.</summary>
    Task<bool> RegisterAsync(RegisterAccountCommand command);
    Task<AuthenticationResult> LoginAsync(LoginCommand command);
    Task<AuthenticationResult> RefreshAsync(string? refreshToken, AuthClientInfo clientInfo);
    Task RevokeRefreshTokenAsync(Guid userId, string? refreshToken);
    Task<AuthenticatedUser?> GetUserAsync(Guid userId);
}
