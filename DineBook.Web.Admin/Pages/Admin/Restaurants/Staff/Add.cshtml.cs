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
    // Add staff popup. The Staff page loads it into the shared popup host; the form posts with AJAX and gets OK back.
    public class AddModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly IRegistrationService _registration;

        public AddModel(ApplicationDbContext db, IRegistrationService registration)
        {
            _db = db;
            _registration = registration;
        }

        public long RestaurantId { get; private set; }

        // Staff and managers only: an admin is not tied to one restaurant, so it is not created from here
        public SelectList RoleOptions { get; } = new SelectList(new List<SelectListItem> { new(nameof(UserRole.Staff), nameof(UserRole.Staff)), new(nameof(UserRole.Manager), nameof(UserRole.Manager)) }, "Value", "Text");

        // The active locations of the restaurant
        public SelectList LocationOptions { get; private set; } = new SelectList(new List<SelectListItem>(), "Value", "Text");

        [BindProperty]
        public InputModal Input { get; set; } = new();

        [SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Form model nested in its page, as in the other pages.")]
        public class InputModal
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

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            RestaurantId = id;
            if (!await LoadLocationsAsync(id, ct))
                return NotFound();

            return Page();
        }

        // A failed validation or a DomainException is answered as JSON by the shared filters, for the form's onFailure callback.
        public async Task<IActionResult> OnPostAsync(long id, CancellationToken ct)
        {
            RestaurantId = id;
            if (!await LoadLocationsAsync(id, ct))
                return NotFound();

            if (!ModelState.IsValid)
                return Page();

            if (Input.Role is not (UserRole.Staff or UserRole.Manager))
            {
                ModelState.AddModelError("Input.Role", "Choose Staff or Manager.");
                return Page();
            }

            var staff = new StaffUserRequest(Input.FirstName, Input.LastName, Input.Email, Input.Password, Input.Role, id, Input.LocationId);
            await _registration.CreateStaffUserAsync(staff, ct);

            return Ok();
        }

        // Loads the active locations for the select. False when the restaurant does not exist.
        private async Task<bool> LoadLocationsAsync(long id, CancellationToken ct)
        {
            var exists = await _db.Restaurants.AsNoTracking().AnyAsync(r => r.Id == id, ct);
            if (!exists)
                return false;

            var locations = await _db.Locations.AsNoTracking()
                .Where(l => l.RestaurantId == id && l.Status == Status.Active)
                .OrderBy(l => l.Id)
                .Select(l => new { l.Id, l.Name })
                .ToListAsync(ct);

            LocationOptions = new SelectList(locations
                .Select(l => new SelectListItem(l.Name, l.Id.ToString(CultureInfo.InvariantCulture)))
                .ToList(), "Value", "Text");

            return true;
        }
    }
}
