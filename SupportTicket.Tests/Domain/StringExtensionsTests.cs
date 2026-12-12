using SupportTicket.Domain.Exceptions;
using SupportTicket.Domain.Extensions;
using Xunit;

namespace SupportTicket.Tests.Domain;

public class StringExtensionsTests
{
    [Theory]
    [InlineData("hello", "Hello")]
    [InlineData("hELLO", "Hello")]
    [InlineData("  hELLO  ", "Hello")]
    [InlineData("x", "X")]
    public void Capitalize_MixedCaseOrWhitespaceText_TrimsAndNormalizesText(string value, string expected)
    {
        Assert.Equal(expected, value.Capitalize());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void Capitalize_EmptyOrWhitespaceValue_ThrowsArgumentException(string value)
    {
        Assert.Throws<ArgumentException>(() => value.Capitalize());
    }

    [Fact]
    public void Capitalize_NullValue_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => StringExtensions.Capitalize(null!));
    }

    [Fact]
    public void ThrowIfEmptyOrWhiteSpace_NonEmptyValue_DoesNotThrow()
    {
        "value".ThrowIfEmptyOrWhiteSpace("field");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void ThrowIfEmptyOrWhiteSpace_EmptyOrWhitespaceValue_ThrowsDomainException(string value)
    {
        Assert.Throws<EmptyOrWhiteSpaceException>(() => value.ThrowIfEmptyOrWhiteSpace("subject"));
    }

    [Fact]
    public void ThrowIfEmptyOrWhiteSpace_NullValue_ThrowsDomainException()
    {
        Assert.Throws<EmptyOrWhiteSpaceException>(() => StringExtensions.ThrowIfEmptyOrWhiteSpace(null!, "subject"));
    }
}
