using DineBook.Domain.Enums;
using DineBook.Application.Services.Interface;
using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    public sealed class StaffLocationService : IStaffLocationService
    {
        private readonly ApplicationDbContext _db;

        public StaffLocationService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<StaffWorkspace> GetWorkspaceAsync(long userId, long? locationId, CancellationToken ct = default)
        {
            var assignment = await _db.ApplicationUsers.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.RestaurantId, LocationId = u.Roles.Select(r => r.LocationId).FirstOrDefault() })
                .FirstOrDefaultAsync(ct);

            if (assignment?.RestaurantId is null)
                return null;

            var restaurant = await _db.Restaurants.AsNoTracking()
                .Include(r => r.Locations).ThenInclude(l => l.LocationSettings).ThenInclude(s => s.TableSizes).Include(r => r.Locations).ThenInclude(l => l.LocationSettings).ThenInclude(s => s.DepositRules)
                .Include(r => r.Tables)
                .AsSplitQuery()
                .FirstOrDefaultAsync(r => r.Id == assignment.RestaurantId.Value, ct);

            if (restaurant is null)
                return null;

            // A staff member or manager works at one location only. The location chosen on the page is not used.
            // Without an assigned location (LocationId null) nothing matches and the workspace is empty.
            var activeLocations = restaurant.Locations
                .Where(location => location.Status == Status.Active && location.Id == assignment.LocationId)
                .ToList();

            if (activeLocations.Count == 0)
                return null;

            var currentLocation = activeLocations.FirstOrDefault(location => locationId.HasValue && location.Id == locationId.Value) ?? activeLocations[0];

            return new StaffWorkspace(restaurant, activeLocations, currentLocation);
        }
    }
}
