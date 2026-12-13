using DineBook.Domain.Abstractions;
using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Infrastructure.Database
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ICurrentUserProvider currentUser = null) : DbContext(options)
    {
        private const string SystemUser = "system";

        // Identity and sessions
        public DbSet<ApplicationUser> Users { get; set; }

        // Restaurants, tables and reservations
        public DbSet<Restaurant> Restaurants { get; set; }

        public DbSet<Location> RestaurantLocations { get; set; }

        public DbSet<Table> Tables { get; set; }

        public DbSet<Reservation> Reservations { get; set; }

        // The tables a booking holds (more than one for a combined party)
        public DbSet<ReservationTable> ReservationTables { get; set; }

        // Menu
        public DbSet<MenuCategory> MenuCategories { get; set; }

        public DbSet<MenuItem> MenuItems { get; set; }

        // Food ordering
        public DbSet<Orders> Orders { get; set; }

        public DbSet<OrderItem> OrderItems { get; set; }

        public DbSet<Payment> Payments { get; set; }

        // Security events (failed sign-ins, blocked attacks, probes) for the security log and risk scores
        public DbSet<SecurityEvent> SecurityEvents { get; set; }

        // Real user monitoring: browser performance samples (see docs/database.md, Performance monitoring)
        public DbSet<PageViewMetric> PageViewMetrics { get; set; }

        public DbSet<ApiCallMetric> ApiCallMetrics { get; set; }

        public DbSet<ClientScriptError> ClientScriptErrors { get; set; }

        public DbSet<OutboxMessage> OutboxMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            StampTimestamps();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            StampTimestamps();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        // Fills the audit fields of every IAuditableEntity, so the domain code does not need a clock or a user
        private void StampTimestamps()
        {
            var now = DateTimeOffset.UtcNow;
            var user = currentUser?.UserName ?? SystemUser;

            foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.CreatedDateTime = now;
                    entry.Entity.CreatedBy = user;
                    entry.Entity.UpdatedDateTime = now;
                    entry.Entity.UpdatedBy = user;
                }
                else if (entry.State == EntityState.Modified)
                {
                    entry.Entity.UpdatedDateTime = now;
                    entry.Entity.UpdatedBy = user;
                }
            }
        }
    }
}
