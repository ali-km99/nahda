using Microsoft.AspNetCore.Identity;
using Nahda.Domain.Enums;

namespace Nahda.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string NormalizedPhoneNumber { get; set; } = string.Empty;
    public AccountType AccountType { get; set; }
    public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;
    public string FullName { get; set; } = string.Empty;
    public DateTime? LastLoginAt { get; set; }
    public string? LastLoginIp { get; set; }
    public string? LastUserAgent { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
