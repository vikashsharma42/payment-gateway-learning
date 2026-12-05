using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class PageViewMetricConfiguration : IEntityTypeConfiguration<PageViewMetric>
    {
        public void Configure(EntityTypeBuilder<PageViewMetric> builder)
        {
            builder.ToTable(nameof(PageViewMetric));
            builder.HasIndex(x => x.OccurredAt);
            builder.HasIndex(x => new { x.Route, x.OccurredAt });
        }
    }
}
