using DineBook.Infrastructure.Database;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Staff.Tables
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
                Label = table.Label,
                Capacity = table.Capacity
            };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync([FromRoute] long tableId, CancellationToken ct)
        {
            var workspace = await AssignedWorkspaceAsync(_applicationDbContext, ct);
            var label = (Input.Label ?? string.Empty).Trim();
            RequireTableAtAssignedLocation(workspace, tableId);
            await _admin.UpdateTableAsync(workspace.Restaurant.Id, tableId, label, Input.Capacity, ct);
            return Ok();
        }
    }
}
