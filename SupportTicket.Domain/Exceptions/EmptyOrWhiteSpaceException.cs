using SupportTicket.Domain.Extensions;

namespace SupportTicket.Domain.Exceptions;

public class EmptyOrWhiteSpaceException(string field) : Exception($"{field.Capitalize()} cannot be empty or white space.")
{
}
