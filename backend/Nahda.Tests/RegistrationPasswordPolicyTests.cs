using Nahda.Application.Authentication;
using Xunit;

namespace Nahda.Tests;

public sealed class RegistrationPasswordPolicyTests
{
    [Theory]
    [InlineData("StrongPassword1!")]
    [InlineData("LibyaPass2026$")]
    public void Accepts_passwords_with_length_and_all_required_character_classes(string password)
    {
        Assert.True(RegistrationPasswordPolicy.IsValid(password));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Short1!")]
    [InlineData("lowercaseonly1!")]
    [InlineData("UPPERCASEONLY1!")]
    [InlineData("NoDigitsHere!!")]
    [InlineData("MissingSymbol123")]
    public void Rejects_passwords_that_fail_a_required_rule(string? password)
    {
        Assert.False(RegistrationPasswordPolicy.IsValid(password));
    }
}
