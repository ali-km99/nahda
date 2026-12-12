using System.ComponentModel.DataAnnotations;
using Nahda.Domain.Enums;

namespace Nahda.Api.Models;

public sealed class RegisterRequest
{
    [Required, StringLength(40)]
    public string PhoneNumber { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;

    [Required, StringLength(200, MinimumLength = 2)]
    public string FullName { get; init; } = string.Empty;

    [EnumDataType(typeof(AccountType))]
    public AccountType AccountType { get; init; }
}

public sealed class LoginRequest
{
    [Required, StringLength(40)]
    public string PhoneNumber { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 1)]
    public string Password { get; init; } = string.Empty;
}

public sealed record AuthSessionResponse(
    Guid UserId,
    string PhoneNumber,
    string FullName,
    AccountType AccountType,
    AccountStatus AccountStatus,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt);
