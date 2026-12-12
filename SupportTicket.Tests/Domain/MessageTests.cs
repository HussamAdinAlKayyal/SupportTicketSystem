using SupportTicket.Domain.Entities;
using SupportTicket.Domain.Enums;
using SupportTicket.Domain.Exceptions;

namespace SupportTicket.Tests.Domain;

public class MessageTests
{
    [Fact]
    public void Constructor_ValidValues_InitializesMessagePropertiesAndTimestamps()
    {
        DateTime beforeCreation = DateTime.Now;

        var message = new Message("Please help.", "user-1", "ticket-1", MessageType.Comment);

        DateTime afterCreation = DateTime.Now;
        Assert.False(string.IsNullOrWhiteSpace(message.Id));
        Assert.Equal("Please help.", message.Text);
        Assert.Equal("user-1", message.UserId);
        Assert.Equal("ticket-1", message.TicketId);
        Assert.Equal(MessageType.Comment, message.Type);
        Assert.InRange(message.CreatedAt, beforeCreation, afterCreation);
        Assert.Equal(message.CreatedAt, message.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void Constructor_EmptyOrWhitespaceText_ThrowsDomainException(string text)
    {
        Assert.Throws<EmptyOrWhiteSpaceException>(() => new Message(
            text,
            "user-1",
            "ticket-1",
            MessageType.Comment));
    }

    [Fact]
    public void Constructor_TextAtMaximumLength_AcceptsText()
    {
        string text = new('x', 1024);

        var message = new Message(text, "user-1", "ticket-1", MessageType.Comment);

        Assert.Equal(text, message.Text);
    }

    [Fact]
    public void Constructor_TextOverMaximumLength_ThrowsArgumentException()
    {
        string text = new('x', 1025);

        Assert.Throws<ArgumentException>(() => new Message(
            text,
            "user-1",
            "ticket-1",
            MessageType.Comment));
    }

    [Fact]
    public void SetText_ValidText_UpdatesTextAndTimestamp()
    {
        var message = new Message("Original text", "user-1", "ticket-1", MessageType.Comment);
        DateTime beforeUpdate = DateTime.Now;

        message.SetText("Updated text");

        Assert.Equal("Updated text", message.Text);
        Assert.InRange(message.UpdatedAt, beforeUpdate, DateTime.Now);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void SetText_EmptyOrWhitespaceText_ThrowsAndPreservesMessage(string text)
    {
        var message = new Message("Original text", "user-1", "ticket-1", MessageType.Comment);
        DateTime originalUpdatedAt = message.UpdatedAt;

        Assert.Throws<EmptyOrWhiteSpaceException>(() => message.SetText(text));

        Assert.Equal("Original text", message.Text);
        Assert.Equal(originalUpdatedAt, message.UpdatedAt);
    }

    [Fact]
    public void SetText_TextOverMaximumLength_ThrowsAndPreservesMessage()
    {
        var message = new Message("Original text", "user-1", "ticket-1", MessageType.Comment);
        DateTime originalUpdatedAt = message.UpdatedAt;

        Assert.Throws<ArgumentException>(() => message.SetText(new string('x', 1025)));

        Assert.Equal("Original text", message.Text);
        Assert.Equal(originalUpdatedAt, message.UpdatedAt);
    }
}
