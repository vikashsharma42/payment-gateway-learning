using Microsoft.EntityFrameworkCore;
using DineBook.Infrastructure.Database;
using System.Globalization;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu.Options
{
    // Add option popup: an option inside one choice of the signed-in location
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

        // The choices of the location, for the Choice dropdown
        public IEnumerable<SelectListItem> GroupOptions { get; private set; } = new List<SelectListItem>();

        public class InputModel
        {
            [Required(ErrorMessage = "Choose a choice.")]
            public long GroupId { get; set; }

            [Required(ErrorMessage = "Enter an option name.")]
            [StringLength(60, ErrorMessage = "The option can be at most 60 characters.")]
            public string Name { get; set; }

            public decimal Price { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return NotFound();

            GroupOptions = (await _applicationDbContext.MenuModifierGroups.AsNoTracking().Include(g => g.MenuItem).Where(g => g.MenuItem.Location.RestaurantId == Workspace.Restaurant.Id && g.MenuItem.LocationId == Workspace.Current.Id).OrderBy(g => g.MenuItem.Name).ThenBy(g => g.Name).ToListAsync(ct))
                .Select(g => new SelectListItem(g.Name, g.Id.ToString(CultureInfo.InvariantCulture)))
                .ToList();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return InvalidFormResult();

        var workspace = await AssignedWorkspaceAsync(_applicationDbContext, ct);
            var name = (Input.Name ?? string.Empty).Trim();
            await _admin.AddModifierOptionAsync(workspace.Restaurant.Id, workspace.Current.Id, Input.GroupId, name, Input.Price, ct);
            return Ok();
        }
    }
}
