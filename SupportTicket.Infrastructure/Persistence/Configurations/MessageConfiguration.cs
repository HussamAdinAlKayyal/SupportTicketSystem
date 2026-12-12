using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportTicket.Domain.Entities;
using SupportTicket.Domain.Enums;
using SupportTicket.Infrastructure.Persistence.Identity;

namespace SupportTicket.Infrastructure.Persistence.Configurations;

internal class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever();

        builder.Property(e => e.Text)
            .HasMaxLength(2048)
            .IsRequired();

        builder.Property(e => e.CreatedAt)
            .IsRequired();

        builder.Property(e => e.UpdatedAt)
            .IsRequired();

        builder.Property(e => e.Type)
            .HasConversion(x => x.ToString(), x => Enum.Parse<MessageType>(x))
            .HasMaxLength(32)
            .IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasPrincipalKey(u => u.Id)
            .HasForeignKey(t => t.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Ticket>()
            .WithMany()
            .HasPrincipalKey(t => t.Id)
            .HasForeignKey(t => t.TicketId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
