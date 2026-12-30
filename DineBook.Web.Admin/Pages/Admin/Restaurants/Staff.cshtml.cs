using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants
{
    // Staff and managers who work at one restaurant, with the location each one works at.
    // Add and edit are popup pages under Staff/ (Staff/Add and Staff/Edit), loaded into the shared popup host.
    public class StaffModel(ApplicationDbContext db) : AppPageModel
    {
        private readonly ApplicationDbContext _db = db;

        public RestaurantHeader Restaurant { get; private set; }

        public IReadOnlyList<StaffRow> Staff { get; private set; } = new List<StaffRow>();

        // Every location of the restaurant. A closed location is listed, marked closed.
        public IReadOnlyList<LocationOption> Locations { get; private set; } = new List<LocationOption>();

        public record RestaurantHeader(long Id, string Name);

        public record LocationOption(long Id, string Name, bool IsActive);

        public record StaffRow(long Id, string FirstName, string LastName, string Email, string Phone, UserRole Role, long? LocationId, string LocationName, bool IsActive);

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            if (!await LoadAsync(id, ct))
                return NotFound();

            return Page();
        }

        // Loads the restaurant header, its locations and its staff. False when the restaurant does not exist.
        private async Task<bool> LoadAsync(long id, CancellationToken ct)
        {
            Restaurant = await _db.Restaurants.AsNoTracking()
                .Where(r => r.Id == id)
                .Select(r => new RestaurantHeader(r.Id, r.Name))
                .FirstOrDefaultAsync(ct);

            if (Restaurant is null)
                return false;

            Locations = await _db.Locations.AsNoTracking()
                .Where(l => l.RestaurantId == id)
                .OrderBy(l => l.Id)
                .Select(l => new LocationOption(l.Id, l.Name, l.Status == Status.Active))
                .ToListAsync(ct);

            var locationNames = Locations.ToDictionary(l => l.Id, l => l.Name);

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
                    u.Id, u.FirstName, u.LastName, u.Email, u.Phone, u.Role, u.LocationId,
                    u.LocationId is { } locationId && locationNames.TryGetValue(locationId, out var name) ? name : null,
                    u.IsActive))
                .ToList();

            return true;
        }

        // Staff rows for the table (AJAX). Small list, so it loads in one go.
        public async Task<IActionResult> OnPostStaffDataAsync(long id, CancellationToken ct)
        {
            if (!await LoadAsync(id, ct))
                return NotFound();

            var rows = Staff.Select(member => new
            {
                id = member.Id,
                firstName = member.FirstName,
                lastName = member.LastName,
                name = $"{member.FirstName} {member.LastName}".Trim(),
                email = member.Email,
                phone = string.IsNullOrWhiteSpace(member.Phone) ? "—" : member.Phone,
                role = member.Role.ToString(),
                location = string.IsNullOrWhiteSpace(member.LocationName) ? "—" : member.LocationName,
                locationId = member.LocationId,
                isActive = member.IsActive,
                editUrl = Url.Page("/Admin/Restaurants/Staff/Edit", new { id, userId = member.Id })
            }).ToArray();

            return new JsonResult(new { data = rows });
        }
    }
}
