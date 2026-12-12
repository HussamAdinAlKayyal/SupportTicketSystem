using SupportTicket.Application.Enums;

namespace SupportTicket.Application.Commands;

public record AddCommentCommand(
    string TicketId, 
    string UserId, 
    string Text, 
    OwnerType OwnerType);
