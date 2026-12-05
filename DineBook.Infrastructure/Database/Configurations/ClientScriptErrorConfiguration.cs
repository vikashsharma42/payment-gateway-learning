using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class ClientScriptErrorConfiguration : IEntityTypeConfiguration<ClientScriptError>
    {
        public void Configure(EntityTypeBuilder<ClientScriptError> builder)
        {
            builder.ToTable(nameof(ClientScriptError));
            builder.HasIndex(x => x.OccurredAt);
            builder.HasIndex(x => new { x.Route, x.OccurredAt });
        }
    }
}
