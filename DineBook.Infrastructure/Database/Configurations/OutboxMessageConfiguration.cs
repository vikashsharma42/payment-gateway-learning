using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
    {
        public void Configure(EntityTypeBuilder<OutboxMessage> builder)
        {
            builder.ToTable(nameof(OutboxMessage));

            builder.Property(x => x.ToAddress).HasMaxLength(320).IsRequired();
            builder.Property(x => x.Subject).HasMaxLength(300).IsRequired();
            builder.Property(x => x.HtmlBody).IsRequired();
            builder.Property(x => x.LastError).HasMaxLength(1000);

            // The sender looks for unsent messages that are due
            builder.HasIndex(x => new { x.SentDateTime, x.NextAttemptDateTime });
        }
    }
}
