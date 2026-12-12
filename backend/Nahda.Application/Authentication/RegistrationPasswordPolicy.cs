namespace Nahda.Application.Authentication;

public static class RegistrationPasswordPolicy
{
    public const int MinimumLength = 12;

    public static bool IsValid(string? password) =>
        !string.IsNullOrEmpty(password) &&
        password.Length >= MinimumLength &&
        password.Any(char.IsUpper) &&
        password.Any(char.IsLower) &&
        password.Any(char.IsDigit) &&
        password.Any(character => !char.IsLetterOrDigit(character));
}
