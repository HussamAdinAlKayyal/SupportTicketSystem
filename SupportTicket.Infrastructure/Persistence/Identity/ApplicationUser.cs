using Microsoft.AspNetCore.Identity;
using SupportTicket.Domain.Extensions;
using System.Diagnostics.CodeAnalysis;

namespace SupportTicket.Infrastructure.Persistence.Identity;

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; private set; }

    public string LastName { get; private set; }

    public DateTime RegisteredAt { get; private set; }

    public bool IsActive { get; set; }

    [NotNull]
    public override string? Email { get => base.Email!; set => base.Email = value; }

    [NotNull]
    public override string? UserName { get => base.UserName!; set => base.UserName = value; }

    public ApplicationUser(string firstName, string lastName, string userName, string email)
    {
        firstName.ThrowIfEmptyOrWhiteSpace("first name");
        lastName.ThrowIfEmptyOrWhiteSpace("last name");

        FirstName = firstName;
        LastName = lastName;
        UserName = userName;
        Email = email;
        RegisteredAt = DateTime.Now;
        IsActive = true;
        Id = Guid.NewGuid().ToString();
    }
}
