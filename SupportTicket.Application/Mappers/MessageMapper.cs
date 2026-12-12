using SupportTicket.Application.Dtos;
using SupportTicket.Domain.Entities;

namespace SupportTicket.Application.Mappers;

public static class MessageMapper
{
    public static MessageSummaryForAdminDto ToMessageSummaryForAdminDto(this Message message, string senderUsername)
    {
        return new(
            message.Text,
            senderUsername,
            message.CreatedAt,
            message.UpdatedAt,
            message.Type);
    }

    public static MessageSummaryForAgentDto ToMessageSummaryForAgentDto(this Message message, string senderUsername)
    {
        return new(
            message.Text,
            senderUsername,
            message.CreatedAt,
            message.UpdatedAt,
            message.Type);
    }

    public static MessageSummaryToCustomerDto ToMessageSummaryToCustomerDto(this Message message)
    {
        return new(
            message.Text,
            message.CreatedAt,
            message.UpdatedAt);
    }
}
