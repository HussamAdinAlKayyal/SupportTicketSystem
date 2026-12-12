using SupportTicket.Domain.Enums;
using SupportTicket.Domain.Extensions;

namespace SupportTicket.Domain.Entities;

public class Message
{
    public string Id { get; private set; } = null!;
    public string Text { get; private set; } = null!;
    public string UserId { get; private set; } = null!;
    public string TicketId { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public MessageType Type { get; private set; }

    private Message() { }

    public Message(string text, string userId, string ticketId, MessageType messageType)
    {
        SetText(text, false);
        Id = Guid.NewGuid().ToString();
        UserId = userId;
        TicketId = ticketId;
        Type = messageType;
        CreatedAt = UpdatedAt = DateTime.Now;
    }

    public void SetText(string text)
    {
        SetText(text, true);
    }

    private void SetText(string text, bool isUpdate)
    {
        text.ThrowIfEmptyOrWhiteSpace("text");
        if (text.Length > 1024)
        {
            throw new ArgumentException("Message text cannot exceed 1024 characters.", nameof(text));
        }
        Text = text;
        if (isUpdate)
        {
            UpdatedAt = DateTime.Now;
        }
    }
}
