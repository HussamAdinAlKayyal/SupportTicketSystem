namespace SupportTicket.Domain.Exceptions;

public class ClosedTicketException(string message) : Exception(message)
{
}
