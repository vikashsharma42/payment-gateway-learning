using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class ApiCallMetricConfiguration : IEntityTypeConfiguration<ApiCallMetric>
    {
        public void Configure(EntityTypeBuilder<ApiCallMetric> builder)
        {
            builder.ToTable(nameof(ApiCallMetric));
            builder.HasIndex(x => x.OccurredAt);
            builder.HasIndex(x => new { x.Endpoint, x.OccurredAt });
        }
    }
}
