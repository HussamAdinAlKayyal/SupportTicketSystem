using SupportTicket.Domain.Extensions;

namespace SupportTicket.Domain.Entities;

public class Category
{
    public int Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Category() { }

    public Category(string name, string description)
    {
        name.ThrowIfEmptyOrWhiteSpace("name");
        description.ThrowIfEmptyOrWhiteSpace("description");
        Name = name;
        Description = description;
        CreatedAt = UpdatedAt = DateTime.Now;
    }

    public void SetName(string? name)
    {
        if (name is null) return;
        name.ThrowIfEmptyOrWhiteSpace("name");
        Name = name;
        UpdatedAt = DateTime.Now;
    }

    public void SetDescription(string? description)
    {
        if (description is null) return;
        description.ThrowIfEmptyOrWhiteSpace("description");
        Description = description;
        UpdatedAt = DateTime.Now;
    }
}
