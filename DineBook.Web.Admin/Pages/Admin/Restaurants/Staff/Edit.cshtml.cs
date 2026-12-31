using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Admin.Pages.Admin.Restaurants.Staff
{
    // Edit staff popup: name, role (not saved; see the changelog) and location of one staff member.
    // The form posts with AJAX and gets JSON back for the toastr message.
    public class EditModel(ApplicationDbContext db, IRestaurantAdminService admin) : AppPageModel
    {
        private readonly ApplicationDbContext _db = db;
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long UserId { get; private set; }

        public string FirstName { get; private set; } = string.Empty;

        public string LastName { get; private set; } = string.Empty;

        public IReadOnlyList<SelectListItem> RoleOptions { get; private set; } = [];

        // Every location of the restaurant. A closed location is listed, marked closed.
        public IReadOnlyList<SelectListItem> LocationOptions { get; private set; } = [];

        public async Task<IActionResult> OnGetAsync(long id, long userId, CancellationToken ct)
        {
            RestaurantId = id;
            UserId = userId;

            var member = await _db.ApplicationUsers.AsNoTracking()
                .Where(u => u.Id == userId && u.RestaurantId == id && u.Roles.Any(r => r.Role == UserRole.Staff || r.Role == UserRole.Manager))
                .Select(u => new
                {
                    u.FirstName,
                    u.LastName,
                    Role = u.Roles.Where(r => r.Role == UserRole.Staff || r.Role == UserRole.Manager).Select(r => r.Role).First(),
                    LocationId = u.Roles.Where(r => r.Role == UserRole.Staff || r.Role == UserRole.Manager).Select(r => r.LocationId).First()
                })
                .FirstOrDefaultAsync(ct);

            if (member is null)
                return NotFound();

            FirstName = member.FirstName;
            LastName = member.LastName;

            var locations = await _db.Locations.AsNoTracking()
                .Where(l => l.RestaurantId == id)
                .OrderBy(l => l.Id)
                .Select(l => new { l.Id, l.Name, IsActive = l.Status == Status.Active })
                .ToListAsync(ct);

            LocationOptions = locations
                .Select(l => new SelectListItem(
                    l.Name + (l.IsActive ? string.Empty : " (closed)"),
                    l.Id.ToString(CultureInfo.InvariantCulture),
                    l.Id == member.LocationId))
                .ToList();

            RoleOptions =
            [
                new SelectListItem(nameof(UserRole.Staff), nameof(UserRole.Staff), member.Role == UserRole.Staff),
                new SelectListItem(nameof(UserRole.Manager), nameof(UserRole.Manager), member.Role == UserRole.Manager)
            ];

            return Page();
        }

        // Saves name and location. A rule that fails throws DomainException, which the filter sends back.
        public async Task<IActionResult> OnPostAsync(long id, long userId, string firstName, string lastName, long locationId, CancellationToken ct)
        {
            await _admin.UpdateStaffAsync(id, userId, firstName, lastName, locationId, ct);
            return Ok();
        }
    }
}
