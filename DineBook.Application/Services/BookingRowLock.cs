using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    // Row locks used to serialize writes that must not run at the same time.
    // Call these inside the current transaction, before any reads that the decision depends on.
    internal static class BookingRowLock
    {
        // Locks one booking. A food order and a cancellation of the same booking both take it first,
        // so one waits for the other and then reads the booking as it now is.
        public static async Task LockBookingAsync(ApplicationDbContext db, long reservationId, CancellationToken ct)
        {
            if (!db.Database.IsRelational())
                return;

            await db.Reservations.Where(r => r.Id == reservationId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.UpdatedBy, r => r.UpdatedBy), ct);
        }

        // Locks one restaurant. Every booking and party change for the restaurant takes it first, so they run one
        // at a time per restaurant. Their availability reads then see committed data, and two transactions never
        // wait on each other's range locks, which is what caused the deadlock (SQL Server error 1205).
        public static async Task LockRestaurantAsync(ApplicationDbContext db, long restaurantId, CancellationToken ct)
        {
            if (!db.Database.IsRelational())
                return;

            await db.Restaurants.Where(r => r.Id == restaurantId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.UpdatedBy, r => r.UpdatedBy), ct);
        }
    }
}