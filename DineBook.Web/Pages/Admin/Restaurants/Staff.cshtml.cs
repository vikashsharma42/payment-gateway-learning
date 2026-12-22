using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin.Restaurants
{
    // Staff and managers who work at one restaurant, with the location each one works at. Read only.
    public class StaffModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;

        public StaffModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public RestaurantHeader Restaurant { get; private set; }

        public IReadOnlyList<StaffRow> Staff { get; private set; } = new List<StaffRow>();

        public record RestaurantHeader(long Id, string Name);

        public record StaffRow(long Id, string FirstName, string LastName, string Email, string Phone, UserRole Role, string LocationName, bool IsActive);

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            Restaurant = await _db.Restaurants.AsNoTracking()
                .Where(r => r.Id == id)
                .Select(r => new RestaurantHeader(r.Id, r.Name))
                .FirstOrDefaultAsync(ct);

            if (Restaurant is null)
                return NotFound();

            var locationNames = await _db.Locations.AsNoTracking()
                .Where(l => l.RestaurantId == id)
                .ToDictionaryAsync(l => l.Id, l => l.Name, ct);

            // Staff and managers only: customers have their own tab, and admins belong to no restaurant
            var rows = await _db.ApplicationUsers.AsNoTracking()
                .Where(u => u.RestaurantId == id && u.Roles.Any(r => r.Role == UserRole.Staff || r.Role == UserRole.Manager))
                .OrderBy(u => u.FirstName).ThenBy(u => u.LastName).ThenBy(u => u.Id)
                .Select(u => new
                {
                    u.Id,
                    u.FirstName,
                    u.LastName,
                    u.Email,
                    u.Phone,
                    Role = u.Roles.Where(r => r.Role == UserRole.Staff || r.Role == UserRole.Manager).Select(r => r.Role).First(),
                    LocationId = u.Roles.Where(r => r.Role == UserRole.Staff || r.Role == UserRole.Manager).Select(r => r.LocationId).First(),
                    IsActive = u.Status == Status.Active
                })
                .ToListAsync(ct);

            Staff = rows.Select(u => new StaffRow(
                    u.Id, u.FirstName, u.LastName, u.Email, u.Phone, u.Role,
                    u.LocationId is { } locationId && locationNames.TryGetValue(locationId, out var name) ? name : null,
                    u.IsActive))
                .ToList();

            return Page();
        }
    }
}
