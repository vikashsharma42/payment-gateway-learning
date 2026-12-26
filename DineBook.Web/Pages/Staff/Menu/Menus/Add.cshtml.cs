using DineBook.Infrastructure.Database;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu.Menus
{
    // Add menu popup. Saves into the signed-in location.
    public class AddModel : ManagerPageModel
    {
        private readonly IRestaurantAdminService _admin;
        private readonly ApplicationDbContext _applicationDbContext;

        public AddModel(ApplicationDbContext applicationDbContext, IRestaurantAdminService admin)
        {
            _applicationDbContext = applicationDbContext;
            _admin = admin;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required(ErrorMessage = "Enter a menu name.")]
            [StringLength(60, ErrorMessage = "The name can be at most 60 characters.")]
            public string Name { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return NotFound();

            return Page();
        }

        public Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return Task.FromResult<IActionResult>(InvalidFormResult());

            var name = (Input.Name ?? string.Empty).Trim();
            return RunJsonAsync(_applicationDbContext, ws =>
            {
                var locationId = SignedInLocationId();
                RequireAssignedLocation(ws, locationId);
                return _admin.AddMenuAsync(ws.Restaurant.Id, locationId, name, ct);
            }, "Menu added.", ct);
        }
    }
}
