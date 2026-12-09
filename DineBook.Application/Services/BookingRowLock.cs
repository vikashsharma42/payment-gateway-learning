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
        public static async Task LockBookingAsync(ApplicationDbContext db, long reservationId, CancellationToken ct)
        {
            if (!db.Database.IsRelational())
                return;

            await db.Reservations.Where(r => r.Id == reservationId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.UpdatedBy, r => r.UpdatedBy), ct);
        }
    }
}
