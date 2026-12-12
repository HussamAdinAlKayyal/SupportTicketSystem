namespace SupportTicket.Domain.Exceptions;

public class UpdatingUnopenTicketException() : Exception("Cannot update ticket if it is not in open status.")
{
}
