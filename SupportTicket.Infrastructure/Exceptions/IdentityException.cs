using Microsoft.AspNetCore.Identity;

namespace SupportTicket.Infrastructure.Exceptions;

public class IdentityException(IEnumerable<IdentityError> errors) : Exception($"The following error(s) occurred while operating the action: [{string.Join(", ", errors.Select(e => e.Description))}].")
{
}
