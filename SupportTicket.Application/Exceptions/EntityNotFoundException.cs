using SupportTicket.Domain.Extensions;

namespace SupportTicket.Application.Exceptions;

public class EntityNotFoundException(string entity, string identifier, object key) : 
    Exception($"{entity.Capitalize()} with {identifier} ({key}) does not found.")
{
}
