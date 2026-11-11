using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GloboTicket.Infrastructure.Persistence.Config;

public sealed class EmailOutboxMessageConfiguration : IEntityTypeConfiguration<EmailOutboxMessage>
{
    public void Configure(EntityTypeBuilder<EmailOutboxMessage> builder)
    {
        builder.HasKey(message => message.Id);
        builder.Property(message => message.ProtectedPayload).IsRequired().HasColumnType("text");
        builder.Property(message => message.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(message => message.LastFailureType).HasMaxLength(256);
        builder.Property(message => message.LastFailureMessage).HasMaxLength(1024);
        builder.Property(message => message.HangfireJobId).HasMaxLength(128);
        builder.HasIndex(message => new { message.Status, message.NextAttemptAt });
        builder.HasIndex(message => message.LeaseExpiresAt);
    }
}
