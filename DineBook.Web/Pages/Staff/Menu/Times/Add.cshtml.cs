using Microsoft.EntityFrameworkCore;
using DineBook.Infrastructure.Database;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Globalization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu.Times
{
    // Add ordering time popup: a day and hours when one dish of the signed-in location is served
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

        public IEnumerable<SelectListItem> DishOptions { get; private set; } = new List<SelectListItem>();

        // Monday to Sunday, for the Day dropdown
        public IEnumerable<SelectListItem> DayOptions { get; } = DayChoices.Create();

        public class InputModel
        {
            [Required(ErrorMessage = "Choose a dish.")]
            public long MenuItemId { get; set; }

            public DayOfWeek Day { get; set; }

            public TimeOnly StartTime { get; set; } = new TimeOnly(11, 0);

            public TimeOnly EndTime { get; set; } = new TimeOnly(22, 0);
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return NotFound();

            DishOptions = (await _applicationDbContext.MenuItems.AsNoTracking().Where(m => m.Location.RestaurantId == Workspace.Restaurant.Id && m.LocationId == Workspace.Current.Id).OrderBy(m => m.MenuCategoryId == null).ThenBy(m => m.MenuCategory.Name).ThenBy(m => m.Name).ToListAsync(ct))
                .Select(d => new SelectListItem(d.Name, d.Id.ToString(CultureInfo.InvariantCulture)))
                .ToList();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return InvalidFormResult();

        var workspace = await AssignedWorkspaceAsync(_applicationDbContext, ct);
            await MenuChecks.EnsureOnMenuAsync(_admin, workspace.Restaurant.Id, workspace.Current.Id, Input.MenuItemId, ct);
            await _admin.AddAvailabilityWindowAsync(workspace.Restaurant.Id, workspace.Current.Id, Input.MenuItemId, Input.Day, Input.StartTime, Input.EndTime, ct);
            return Ok();
        }
    }
}
