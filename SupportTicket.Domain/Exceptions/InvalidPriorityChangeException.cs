namespace SupportTicket.Domain.Exceptions;

public class InvalidPriorityChangeException() : Exception("Cannot change the priority because it is not a valid status.")
{
}
