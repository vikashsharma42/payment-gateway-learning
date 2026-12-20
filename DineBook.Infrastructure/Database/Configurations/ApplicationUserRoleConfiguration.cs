using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DineBook.Infrastructure.Database.Configurations
{
    public class ApplicationUserRoleConfiguration : IEntityTypeConfiguration<ApplicationUserRole>
    {
        public void Configure(EntityTypeBuilder<ApplicationUserRole> builder)
        {
            builder.ToTable(nameof(ApplicationUserRole));
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(20).IsRequired();

            // Staff and managers only. The foreign key to ApplicationUser is set in ApplicationUserConfiguration.
            builder.HasOne(x => x.Location)
                .WithMany()
                .HasForeignKey(x => x.LocationId)
                .OnDelete(DeleteBehavior.Restrict);

            // One role per login
            builder.HasIndex(x => x.ApplicationUserId).IsUnique();
            builder.HasIndex(x => x.LocationId);
        }
    }
}
