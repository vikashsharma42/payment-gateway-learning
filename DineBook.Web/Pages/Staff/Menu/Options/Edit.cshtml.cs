using Microsoft.EntityFrameworkCore;
using DineBook.Infrastructure.Database;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu.Options
{
    // Edit option popup: name and extra price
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
            public long OptionId { get; set; }

            [Required(ErrorMessage = "Enter an option name.")]
            [StringLength(60, ErrorMessage = "The option can be at most 60 characters.")]
            public string Name { get; set; }

            public decimal Price { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return NotFound();

            var option = (await _applicationDbContext.MenuModifierOptions.AsNoTracking().Include(o => o.MenuModifierGroup).ThenInclude(g => g.MenuItem).Where(o => o.MenuModifierGroup.MenuItem.Location.RestaurantId == Workspace.Restaurant.Id && o.MenuModifierGroup.MenuItem.LocationId == Workspace.Current.Id).OrderBy(o => o.MenuModifierGroup.Name).ThenBy(o => o.Name).ToListAsync(ct)).FirstOrDefault(o => o.Id == id);
            if (option is null)
                return NotFound();

            Input = new InputModel { OptionId = option.Id, Name = option.Name, Price = option.Price.Amount };
            return Page();
        }

        public Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return Task.FromResult<IActionResult>(InvalidFormResult());

            var optionId = Input.OptionId;
            var name = (Input.Name ?? string.Empty).Trim();
            var price = Input.Price;
            return RunJsonAsync(_applicationDbContext, ws =>
            {
                var locationId = SignedInLocationId();
                RequireAssignedLocation(ws, locationId);
                return _admin.UpdateModifierOptionAsync(ws.Restaurant.Id, locationId, optionId, name, price, ct);
            }, "Option saved.", ct);
        }
    }
}
