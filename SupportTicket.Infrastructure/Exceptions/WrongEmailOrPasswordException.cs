namespace SupportTicket.Infrastructure.Exceptions;

public class WrongEmailOrPasswordException() : Exception($"Wrong email or password, check your credentials again.")
{
}
