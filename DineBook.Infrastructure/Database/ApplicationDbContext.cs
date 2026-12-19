using DineBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DineBook.Infrastructure.Database
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        // Identity and sessions
        public DbSet<ApplicationUser> ApplicationUsers { get; set; }

        // A user's role at each restaurant they belong to
        public DbSet<RestaurantMembership> RestaurantMemberships { get; set; }

        // Restaurants, tables and reservations
        public DbSet<Restaurant> Restaurants { get; set; }

        public DbSet<Location> Locations { get; set; }

        public DbSet<Table> Tables { get; set; }

        public DbSet<Reservation> Reservations { get; set; }

        // The tables a booking holds (more than one for a combined party)
        public DbSet<ReservationTable> ReservationTables { get; set; }

        // Menu
        public DbSet<MenuCategory> MenuCategories { get; set; }

        public DbSet<MenuItem> MenuItems { get; set; }

        public DbSet<Menu> Menus { get; set; }

        public DbSet<MenuItemVariant> MenuItemVariants { get; set; }

        public DbSet<MenuModifierGroup> MenuModifierGroups { get; set; }

        public DbSet<MenuModifierOption> MenuModifierOptions { get; set; }

        public DbSet<MenuItemAvailability> MenuItemAvailabilities { get; set; }

        public DbSet<OrderStatusHistory> OrderStatusHistories { get; set; }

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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var assembly = typeof(ApplicationDbContext).Assembly;
            modelBuilder.ApplyConfigurationsFromAssembly(assembly);
        }
    }
}
