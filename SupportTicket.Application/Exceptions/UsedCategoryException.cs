namespace SupportTicket.Application.Exceptions;

public class UsedCategoryException() : Exception("Cannot delete or update any category while it is used in a ticket.")
{
}
