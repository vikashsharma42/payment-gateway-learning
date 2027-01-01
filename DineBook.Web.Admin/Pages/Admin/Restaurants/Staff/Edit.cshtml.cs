using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.Staff
{
    // Edit staff popup: name, role (not saved; see the changelog) and location of one staff member.
    // The form posts with AJAX and gets JSON back for the toastr message.
    public class EditModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly IRestaurantAdminService _admin;

        public EditModel(ApplicationDbContext db, IRestaurantAdminService admin)
        {
            _db = db;
            _admin = admin;
        }

        public long RestaurantId { get; private set; }

        public long UserId { get; private set; }

        public SelectList RoleOptions { get; private set; } = new SelectList(new List<SelectListItem>(), "Value", "Text");

        // Every location of the restaurant. A closed location is listed, marked closed.
        public SelectList LocationOptions { get; private set; } = new SelectList(new List<SelectListItem>(), "Value", "Text");

        [BindProperty]
        public InputModal Input { get; set; } = new();

        [SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Form model nested in its page, as in the other pages.")]
        public class InputModal
        {
            [Required(ErrorMessage = "First name is required.")]
            [StringLength(100)]
            [Display(Name = "First name")]
            public string FirstName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Last name is required.")]
            [StringLength(100)]
            [Display(Name = "Last name")]
            public string LastName { get; set; } = string.Empty;

            [Display(Name = "Role")]
            public UserRole Role { get; set; } = UserRole.Staff;

            [Required(ErrorMessage = "Choose the location.")]
            [Display(Name = "Location")]
            public long LocationId { get; set; }
        }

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

            Input = new InputModal
            {
                FirstName = member.FirstName,
                LastName = member.LastName,
                Role = member.Role,
                LocationId = member.LocationId.Value
            };

            var locations = await _db.Locations.AsNoTracking()
                .Where(l => l.RestaurantId == id)
                .OrderBy(l => l.Id)
                .Select(l => new { l.Id, l.Name, IsActive = l.Status == Status.Active })
                .ToListAsync(ct);

            LocationOptions = new SelectList(locations
                .Select(l => new SelectListItem(
                    l.Name + (l.IsActive ? string.Empty : " (closed)"),
                    l.Id.ToString(CultureInfo.InvariantCulture)))
                .ToList(), "Value", "Text");

            RoleOptions = new SelectList(new List<SelectListItem> { new SelectListItem(nameof(UserRole.Staff), nameof(UserRole.Staff)),
                new SelectListItem(nameof(UserRole.Manager), nameof(UserRole.Manager)) }, "Value", "Text");

            return Page();
        }

        // Saves name and location. A rule that fails throws DomainException, which the filter sends back.
        public async Task<IActionResult> OnPostAsync(long id, long userId, CancellationToken ct)
        {
            await _admin.UpdateStaffAsync(id, userId, Input.FirstName, Input.LastName, Input.LocationId, ct);
            return Ok();
        }
    }
}
