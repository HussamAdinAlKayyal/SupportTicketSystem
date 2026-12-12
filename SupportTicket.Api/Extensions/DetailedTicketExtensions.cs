using SupportTicket.Api.Responses;
using SupportTicket.Application.Dtos;

namespace SupportTicket.Api.Extensions;

public static class DetailedTicketExtensions
{
    public static TicketDetailsForAdminResponse ToResponse(this DetailedTicketForAdminDto ticket)
    {
        return new TicketDetailsForAdminResponse(
                ticket.TicketId,
                ticket.Subject,
                ticket.Description,
                ticket.Status,
                ticket.Priority,
                ticket.CategoryName,
                ticket.AgentUserName,
                ticket.CustomerUsername,
                ticket.CreatedAt,
                ticket.UpdatedAt,
                ticket.Messages.Select(message => new TicketMessageResponse(
                    message.Text,
                    message.SenderUsername,
                    message.CreatedAt,
                    message.UpdatedAt,
                    message.MessageType)));
    }

    public static TicketDetailsForAgentResponse ToResponse(this DetailedTicketForAgentDto ticket)
    {
        return new TicketDetailsForAgentResponse(
            ticket.TicketId,
            ticket.Subject,
            ticket.Description,
            ticket.Status,
            ticket.Priority,
            ticket.CategoryName,
            ticket.CustomerUsername,
            ticket.CreatedAt,
            ticket.UpdatedAt,
            ticket.Messages.Select(message => new TicketMessageResponse(
                message.Text,
                message.SenderUsername,
                message.CreatedAt,
                message.UpdatedAt,
                message.MessageType)));
    }

    public static TicketDetailsForCustomerResponse ToResponse(this DetailedTicketForCustomerDto ticket)
    {
        return new TicketDetailsForCustomerResponse(
            ticket.TicketId,
            ticket.Subject,
            ticket.Description,
            ticket.Status,
            ticket.CategoryName,
            ticket.AgentUsername,
            ticket.CreatedAt,
            ticket.UpdatedAt,
            ticket.Comments.Select(comment => new TicketCommentResponse(
                comment.Text,
                comment.CreatedAt,
                comment.UpdatedAt)));
    }
}
