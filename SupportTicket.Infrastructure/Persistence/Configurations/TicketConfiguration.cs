using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportTicket.Domain.Entities;
using SupportTicket.Domain.Enums;
using SupportTicket.Infrastructure.Persistence.Identity;

namespace SupportTicket.Infrastructure.Persistence.Configurations;

internal class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.HasKey(ticket => ticket.Id);

        builder.Property(ticket => ticket.Id)
            .ValueGeneratedNever();

        builder.Property(ticket => ticket.Subject)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(ticket => ticket.Description)
            .HasMaxLength(1024)
            .IsRequired();

        builder.Property(ticket => ticket.Status)
            .HasConversion(s => s.ToString(), s => Enum.Parse<TicketStatus>(s))
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(ticket => ticket.Priority)
            .HasConversion(s => s.ToString(), s => s == null ? null : Enum.Parse<TicketPriority>(s))
            .HasMaxLength(32);

        builder.Property(ticket => ticket.OwnerId)
            .IsRequired();

        builder.Property(ticket => ticket.CreatedAt)
            .IsRequired();

        builder.Property(ticket => ticket.UpdatedAt)
            .IsRequired();

        builder.HasIndex(ticket => ticket.Subject);

        builder.HasOne<Category>()
            .WithMany()
            .HasPrincipalKey(category => category.Id)
            .HasForeignKey(ticket => ticket.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(ticket => ticket.Messages)
            .WithOne()
            .HasPrincipalKey(ticket => ticket.Id)
            .HasForeignKey(message => message.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasPrincipalKey(ticket => ticket.Id)
            .HasForeignKey(ticket => ticket.OwnerId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasPrincipalKey(ticket => ticket.Id)
            .HasForeignKey(ticket => ticket.AgentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(ticket => ticket.Messages)
            .HasField("messages")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
