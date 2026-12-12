using SupportTicket.Domain.Entities;
using SupportTicket.Domain.Exceptions;

namespace SupportTicket.Tests.Domain;

public class CategoryTests
{
    [Fact]
    public void Constructor_ValidValues_InitializesPropertiesAndTimestamps()
    {
        DateTime beforeCreation = DateTime.Now;

        var category = new Category("Billing", "Questions about billing.");

        DateTime afterCreation = DateTime.Now;
        Assert.Equal("Billing", category.Name);
        Assert.Equal("Questions about billing.", category.Description);
        Assert.InRange(category.CreatedAt, beforeCreation, afterCreation);
        Assert.Equal(category.CreatedAt, category.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void Constructor_EmptyOrWhitespaceName_ThrowsDomainException(string name)
    {
        Assert.Throws<EmptyOrWhiteSpaceException>(() => new Category(name, "Description"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void Constructor_EmptyOrWhitespaceDescription_ThrowsDomainException(string description)
    {
        Assert.Throws<EmptyOrWhiteSpaceException>(() => new Category("Name", description));
    }

    [Fact]
    public void SetName_ValidName_UpdatesNameAndTimestamp()
    {
        var category = new Category("Billing", "Questions about billing.");
        DateTime beforeUpdate = DateTime.Now;

        category.SetName("Technical Support");

        Assert.Equal("Technical Support", category.Name);
        Assert.InRange(category.UpdatedAt, beforeUpdate, DateTime.Now);
    }

    [Fact]
    public void SetDescription_ValidDescription_UpdatesDescriptionAndTimestamp()
    {
        var category = new Category("Billing", "Questions about billing.");
        DateTime beforeUpdate = DateTime.Now;

        category.SetDescription("Updated description.");

        Assert.Equal("Updated description.", category.Description);
        Assert.InRange(category.UpdatedAt, beforeUpdate, DateTime.Now);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void SetName_EmptyOrWhitespaceName_ThrowsAndPreservesExistingValue(string name)
    {
        var category = new Category("Billing", "Questions about billing.");
        string originalName = category.Name;
        DateTime originalUpdatedAt = category.UpdatedAt;

        Assert.Throws<EmptyOrWhiteSpaceException>(() => category.SetName(name));

        Assert.Equal(originalName, category.Name);
        Assert.Equal(originalUpdatedAt, category.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void SetDescription_EmptyOrWhitespaceDescription_ThrowsAndPreservesExistingValue(string description)
    {
        var category = new Category("Billing", "Questions about billing.");
        string originalDescription = category.Description;
        DateTime originalUpdatedAt = category.UpdatedAt;

        Assert.Throws<EmptyOrWhiteSpaceException>(() => category.SetDescription(description));

        Assert.Equal(originalDescription, category.Description);
        Assert.Equal(originalUpdatedAt, category.UpdatedAt);
    }

    [Fact]
    public void SetName_NullName_LeavesCategoryUnchanged()
    {
        var category = new Category("Billing", "Questions about billing.");
        DateTime originalUpdatedAt = category.UpdatedAt;

        category.SetName(null);

        Assert.Equal("Billing", category.Name);
        Assert.Equal(originalUpdatedAt, category.UpdatedAt);
    }

    [Fact]
    public void SetDescription_NullDescription_LeavesCategoryUnchanged()
    {
        var category = new Category("Billing", "Questions about billing.");
        DateTime originalUpdatedAt = category.UpdatedAt;

        category.SetDescription(null);

        Assert.Equal("Questions about billing.", category.Description);
        Assert.Equal(originalUpdatedAt, category.UpdatedAt);
    }
}
