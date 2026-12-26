using DineBook.Infrastructure.Database;
using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Tables
{
    // Add table popup. The Tables page loads it into its modal, and the form posts with fetch and gets JSON back.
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
            public long LocationId { get; set; }

            [Required(ErrorMessage = "Enter a table label.")]
            [StringLength(20, ErrorMessage = "The label can be at most 20 characters.")]
            public string Label { get; set; }

            [Range(1, 40, ErrorMessage = "Seats must be 1 to 40.")]
            public int Capacity { get; set; } = 2;

            public bool PrivateDining { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is null)
                return NotFound();

            Input.LocationId = Workspace.Current.Id;
            return Page();
        }

        public Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            Input.LocationId = SignedInLocationId();
            if (!ModelState.IsValid)
                return Task.FromResult<IActionResult>(InvalidFormResult());

            var label = (Input.Label ?? string.Empty).Trim();
            return RunJsonAsync(_applicationDbContext,
                ws =>
                {
                    RequireAssignedLocation(ws, Input.LocationId);
                    return Input.PrivateDining
                        ? _admin.AddPrivateDiningRoomAsync(ws.Restaurant.Id, Input.LocationId, label, Input.Capacity, ct)
                        : _admin.AddTableAsync(ws.Restaurant.Id, Input.LocationId, label, Input.Capacity, ct);
                },
                Input.PrivateDining ? "Private dining room added." : "Table added.",
                ct);
        }
    }
}
