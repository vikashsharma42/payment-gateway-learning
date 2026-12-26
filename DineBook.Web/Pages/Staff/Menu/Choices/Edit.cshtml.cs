using Microsoft.EntityFrameworkCore;
using DineBook.Infrastructure.Database;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu.Choices
{
    // Edit choice popup: name and how many can be picked
    public class EditModel : ManagerPageModel
    {
        private readonly IRestaurantAdminService _admin;
        private readonly ApplicationDbContext _applicationDbContext;

        public EditModel(ApplicationDbContext applicationDbContext, IRestaurantAdminService admin)
        {
            _applicationDbContext = applicationDbContext;
            _admin = admin;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            public long GroupId { get; set; }

            [Required(ErrorMessage = "Enter a choice name.")]
            [StringLength(60, ErrorMessage = "The choice can be at most 60 characters.")]
            public string Name { get; set; }

            [Range(0, 40, ErrorMessage = "Min to pick must be 0 to 40.")]
            public int MinSelect { get; set; }

            [Range(1, 40, ErrorMessage = "Max to pick must be 1 to 40.")]
            public int MaxSelect { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return NotFound();

            var group = (await _applicationDbContext.MenuModifierGroups.AsNoTracking().Include(g => g.MenuItem).Where(g => g.MenuItem.Location.RestaurantId == Workspace.Restaurant.Id && g.MenuItem.LocationId == Workspace.Current.Id).OrderBy(g => g.MenuItem.Name).ThenBy(g => g.Name).ToListAsync(ct)).FirstOrDefault(g => g.Id == id);
            if (group is null)
                return NotFound();

            Input = new InputModel { GroupId = group.Id, Name = group.Name, MinSelect = group.MinSelect, MaxSelect = group.MaxSelect };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return InvalidFormResult();

        var workspace = await AssignedWorkspaceAsync(_applicationDbContext, ct);
            var name = (Input.Name ?? string.Empty).Trim();
            await _admin.UpdateModifierGroupAsync(workspace.Restaurant.Id, workspace.Current.Id, Input.GroupId, name, Input.MinSelect, Input.MaxSelect, ct);
            return Ok();
        }
    }
}
