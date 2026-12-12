using SupportTicket.Domain.Enums;

namespace SupportTicket.Domain.Exceptions;

public class InvalidStatusException : Exception
{
    public InvalidStatusException(TicketStatus status) : base($"Cannot operate because the status is: {status}.") { }

    public InvalidStatusException(string message) : base(message) { }
}
