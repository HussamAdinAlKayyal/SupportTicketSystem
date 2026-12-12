namespace SupportTicket.Application.Exceptions;

public class InactiveUserException() : Exception($"You cannot use the service because you are inactive, please contact with the admin to reactivate you.")
{
}
