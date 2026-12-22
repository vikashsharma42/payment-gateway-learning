using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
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
    // Staff and managers who work at one restaurant, with the location each one works at. Admins can edit name, role and location.
    public class StaffModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly IRestaurantAdminService _admin;

        public StaffModel(ApplicationDbContext db, IRestaurantAdminService admin)
        {
            _db = db;
            _admin = admin;
        }

        public RestaurantHeader Restaurant { get; private set; }

        public IReadOnlyList<StaffRow> Staff { get; private set; } = new List<StaffRow>();

        // Every location of the restaurant, for the edit form. A closed location is listed, marked closed.
        public IReadOnlyList<LocationOption> Locations { get; private set; } = new List<LocationOption>();

        public record RestaurantHeader(long Id, string Name);

        public record LocationOption(long Id, string Name, bool IsActive);

        public record StaffRow(long Id, string FirstName, string LastName, string Email, string Phone, UserRole Role, long? LocationId, string LocationName, bool IsActive);

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            Restaurant = await _db.Restaurants.AsNoTracking()
                .Where(r => r.Id == id)
                .Select(r => new RestaurantHeader(r.Id, r.Name))
                .FirstOrDefaultAsync(ct);

            if (Restaurant is null)
                return NotFound();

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

            return Page();
        }

        // Saves name, role and location of one staff member. Failed checks (for example a closed location) are shown as a message.
        public async Task<IActionResult> OnPostEditAsync(long id, long userId, string firstName, string lastName, UserRole role, long locationId, CancellationToken ct)
        {
            try
            {
                await _admin.UpdateStaffAsync(id, userId, firstName, lastName, role, locationId, ct);
                ToastSuccess("Staff member saved.");
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
            }

            return RedirectToPage("/Admin/Restaurants/Staff", new { id });
        }
    }
}
