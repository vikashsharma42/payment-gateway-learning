using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Web.Admin.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.Staff
{
    // Staff and managers who work at one restaurant, with the location each one works at. Admins can edit name, role and location.
    public class IndexModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;

        public IndexModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public Restaurant Restaurant { get; private set; }

        // The tab strip reads the restaurant id and the active tab from here.
        public RestaurantTabsModel Tabs => new(Restaurant, "staff");

        public IReadOnlyList<StaffRow> Staff { get; private set; } = new List<StaffRow>();

        // Every location of the restaurant, for the edit form. A closed location is listed, marked closed.
        public IReadOnlyList<LocationOption> Locations { get; private set; } = new List<LocationOption>();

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
                isActive = member.IsActive
            }).ToArray();

            return new JsonResult(new { data = rows });
        }

    }
}