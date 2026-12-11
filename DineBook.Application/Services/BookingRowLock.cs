using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    // Takes the row lock of one booking inside the current transaction. A food order and a cancellation of the same
    // booking both take it first, so one waits for the other and then reads the booking as it now is.
    internal static class BookingRowLock
    {
        // Takes the row lock of one restaurant inside the current transaction. Every booking and online change for
        // the restaurant takes it first, so they run one at a time. Their reads then see the committed state, and
        // no two transactions wait on each other's range locks, which is what caused the deadlock.
        public static async Task LockRestaurantAsync(ApplicationDbContext db, long restaurantId, CancellationToken ct)
        {
            if (!db.Database.IsRelational())
                return;

            await db.Restaurants.Where(r => r.Id == restaurantId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.UpdatedBy, r => r.UpdatedBy), ct);
        }

        public static async Task LockBookingAsync(ApplicationDbContext db, long reservationId, CancellationToken ct)
        {
            if (!db.Database.IsRelational())
                return;

            await db.Reservations.Where(r => r.Id == reservationId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.UpdatedBy, r => r.UpdatedBy), ct);
        }
    }
}
