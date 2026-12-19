using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class RestaurantMembershipConfiguration : IEntityTypeConfiguration<RestaurantMembership>
    {
        public void Configure(EntityTypeBuilder<RestaurantMembership> builder)
        {
            builder.ToTable(nameof(RestaurantMembership));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(20).IsRequired();

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(x => x.ApplicationUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Restaurant>()
                .WithMany()
                .HasForeignKey(x => x.RestaurantId)
                .OnDelete(DeleteBehavior.Restrict);

            // One membership per user per restaurant
            builder.HasIndex(x => new { x.ApplicationUserId, x.RestaurantId }).IsUnique();
            builder.HasIndex(x => x.RestaurantId);
        }
    }
}
