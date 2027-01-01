using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Web.Admin.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants
{
    // Staff and managers who work at one restaurant, with the location each one works at. Admins can edit name, role and location.
    public class StaffModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly IRestaurantAdminService _admin;
        private readonly IRegistrationService _registration;

        public StaffModel(ApplicationDbContext db, IRestaurantAdminService admin, IRegistrationService registration)
        {
            _db = db;
            _admin = admin;
            _registration = registration;
        }

        [BindProperty]
        public NewStaffInput Input { get; set; }

        // Set when the add popup has to be shown again with its errors
        public bool ShowCreateModal { get; private set; }

        // Staff and managers only: an admin is not tied to one restaurant, so it is not created from here    
        public SelectList RoleOptions { get; } = new SelectList(new List<SelectListItem> { new(nameof(UserRole.Staff), nameof(UserRole.Staff)), new(nameof(UserRole.Manager), nameof(UserRole.Manager)) }, "Value", "Text");

        public SelectList LocationOptions => new SelectList(Locations.Where(l => l.IsActive).Select(l => new SelectListItem(l.Name, l.Id.ToString(CultureInfo.InvariantCulture))), "Value", "Text");

        // Every location for the edit form. A closed location is listed and marked closed.
        public SelectList EditLocationOptions => new SelectList(Locations.Select(l => new SelectListItem(l.Name + (l.IsActive ? "" : " (closed)"), l.Id.ToString(CultureInfo.InvariantCulture))), "Value", "Text");

        public class NewStaffInput
        {
            [Required(ErrorMessage = "First name is required.")]
            [StringLength(100)]
            [Display(Name = "First name")]
            public string FirstName { get; set; }

            [Required(ErrorMessage = "Last name is required.")]
            [StringLength(100)]
            [Display(Name = "Last name")]
            public string LastName { get; set; }

            [Required(ErrorMessage = "Email is required.")]
            [EmailAddress(ErrorMessage = "Enter a valid email.")]
            [StringLength(254)]
            [Display(Name = "Email")]
            public string Email { get; set; }

            [Required(ErrorMessage = "Password is required.")]
            [StringLength(128, MinimumLength = 12, ErrorMessage = "Password must be at least 12 characters.")]
            [DataType(DataType.Password)]
            [Display(Name = "Temporary password")]
            public string Password { get; set; }

            [Required(ErrorMessage = "Choose a role.")]
            [Display(Name = "Role")]
            public UserRole Role { get; set; } = UserRole.Staff;

            [Required(ErrorMessage = "Choose the location.")]
            [Display(Name = "Location")]
            public long? LocationId { get; set; }
        }

        public RestaurantHeader Restaurant { get; private set; }

        // The tab strip reads the restaurant id and the active tab from here.
        public RestaurantTabsModel Tabs => new(Restaurant.Id, "staff");

        public IReadOnlyList<StaffRow> Staff { get; private set; } = new List<StaffRow>();

        // Every location of the restaurant, for the edit form. A closed location is listed, marked closed.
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

        // Adds a staff member or manager to this restaurant, at one of its locations
        public async Task<IActionResult> OnPostCreateAsync(long id, CancellationToken ct)
        {
            if (!await LoadAsync(id, ct))
                return NotFound();

            if (!ModelState.IsValid)
            {
                ShowCreateModal = true;
                return Page();
            }

            if (Input.Role is not (UserRole.Staff or UserRole.Manager))
            {
                ModelState.AddModelError("Input.Role", "Choose Staff or Manager.");
                ShowCreateModal = true;
                return Page();
            }

            try
            {
                var staff = new StaffUserRequest(Input.FirstName, Input.LastName, Input.Email, Input.Password, Input.Role, id, Input.LocationId);
                await _registration.CreateStaffUserAsync(staff, ct);

                ToastSuccess($"{Input.FirstName} {Input.LastName} was added as {Input.Role}.");
                return RedirectToPage("/Admin/Restaurants/Staff", new { id });
            }
            catch (DomainException ex)
            {
                // Shown inside the popup, which is opened again with the error
                ModelState.AddModelError(string.Empty, ex.Message);
                ShowCreateModal = true;
                return Page();
            }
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
                isActive = member.IsActive
            }).ToArray();

            return new JsonResult(new { data = rows });
        }

        // Saves name and location of one staff member (the role select is not saved; see the changelog). Returns JSON for a toastr message.
        public async Task<IActionResult> OnPostEditAsync(long id, long userId, string firstName, string lastName, long locationId, CancellationToken ct)
        {
            try
            {
                await _admin.UpdateStaffAsync(id, userId, firstName, lastName, locationId, ct);
                return new JsonResult(new { ok = true, type = "success", message = "Staff member saved." });
            }
            catch (DomainException ex)
            {
                return new JsonResult(new { ok = false, type = "error", message = ex.Message }) { StatusCode = 400 };
            }
        }
    }
}
