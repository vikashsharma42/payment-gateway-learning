using DineBook.Infrastructure.Database;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Tables
{
    // Edit table popup. Saves the label and seats in one service call. Private dining is set on the Tables page.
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
            public long TableId { get; set; }

            public long LocationId { get; set; }

            [Required(ErrorMessage = "Enter a table label.")]
            [StringLength(20, ErrorMessage = "The label can be at most 20 characters.")]
            public string Label { get; set; }

            [Range(1, 40, ErrorMessage = "Seats must be 1 to 40.")]
            public int Capacity { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long tableId, CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return NotFound();

            var table = Workspace.Restaurant.Tables.FirstOrDefault(t => t.Id == tableId && t.LocationId == Workspace.Current.Id);
            if (table is null)
                return NotFound();

            Input = new InputModel
            {
                TableId = table.Id,
                LocationId = Workspace.Current.Id,
                Label = table.Label,
                Capacity = table.Capacity
            };
            return Page();
        }

        public Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            Input.LocationId = SignedInLocationId();
            if (!ModelState.IsValid)
                return Task.FromResult<IActionResult>(InvalidFormResult());

            var label = (Input.Label ?? string.Empty).Trim();
            return RunJsonAsync(_applicationDbContext,
                async ws =>
                {
                    RequireAssignedLocation(ws, Input.LocationId);
                    RequireTableAtAssignedLocation(ws, Input.TableId);
                    await _admin.UpdateTableAsync(ws.Restaurant.Id, Input.TableId, label, Input.Capacity, ct);
                },
                "Table saved.",
                ct);
        }
    }
}
