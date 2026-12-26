using Microsoft.EntityFrameworkCore;
using DineBook.Infrastructure.Database;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu.Times
{
    // Edit ordering time popup: day and hours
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

        // Monday to Sunday, for the Day dropdown
        public IEnumerable<SelectListItem> DayOptions { get; } = DayChoices.Create();

        public class InputModel
        {
            public long WindowId { get; set; }

            public DayOfWeek Day { get; set; }

            public TimeOnly StartTime { get; set; }

            public TimeOnly EndTime { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return NotFound();

            var window = (await _applicationDbContext.MenuItemAvailabilities.AsNoTracking().Include(a => a.MenuItem).Where(a => a.MenuItem.Location.RestaurantId == Workspace.Restaurant.Id && a.MenuItem.LocationId == Workspace.Current.Id).OrderBy(a => a.MenuItem.Name).ThenBy(a => a.Day).ThenBy(a => a.StartTime).ToListAsync(ct)).FirstOrDefault(w => w.Id == id);
            if (window is null)
                return NotFound();

            Input = new InputModel { WindowId = window.Id, Day = window.Day, StartTime = window.StartTime, EndTime = window.EndTime };
            return Page();
        }

        public Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return Task.FromResult<IActionResult>(InvalidFormResult());

            var windowId = Input.WindowId;
            var day = Input.Day;
            var start = Input.StartTime;
            var end = Input.EndTime;
            return RunJsonAsync(_applicationDbContext, ws =>
            {
                var locationId = SignedInLocationId();
                RequireAssignedLocation(ws, locationId);
                return _admin.UpdateAvailabilityWindowAsync(ws.Restaurant.Id, locationId, windowId, day, start, end, ct);
            }, "Time window saved.", ct);
        }
    }
}
