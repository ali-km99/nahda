using Nahda.Domain.ValueObjects;
using Xunit;

namespace Nahda.Tests;

public sealed class LibyanMobileNumberTests
{
    [Theory]
    [InlineData("+218 91 123 4567", "+218911234567")]
    [InlineData("00218 (91) 123-4567", "+218911234567")]
    [InlineData("0911234567", "+218911234567")]
    [InlineData("09 11 234 567", "+218911234567")]
    [InlineData("218911234567", "+218911234567")]
    [InlineData("+٢١٨ ٩١ ١٢٣ ٤٥٦٧", "+218911234567")]
    [InlineData("+۲۱۸ ۹۱ ۱۲۳ ۴۵۶۷", "+218911234567")]
    public void Parse_normalizes_supported_libyan_mobile_formats(string input, string expected)
    {
        var result = LibyanMobileNumber.Parse(input);

        Assert.Equal(expected, result.E164);
        Assert.Equal(expected, result.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("+21891123456")]
    [InlineData("+218211234567")]
    [InlineData("+12025550123")]
    [InlineData("+218 91 123 456A")]
    [InlineData("+218+911234567")]
    public void TryParse_rejects_invalid_numbers(string? input)
    {
        Assert.False(LibyanMobileNumber.TryParse(input, out _));
    }

    [Fact]
    public void Parse_throws_for_invalid_numbers()
    {
        Assert.Throws<FormatException>(() => LibyanMobileNumber.Parse("not-a-phone"));
    }
}
