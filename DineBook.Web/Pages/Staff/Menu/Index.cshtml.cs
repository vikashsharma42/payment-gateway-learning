using DineBook.Application.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff.Menu
{
    // Overview of the menu: links to each table's own folder
    public class IndexModel : ManagerPageModel
    {
        private readonly IStaffLocationService _staffLocations;

        public IndexModel(IStaffLocationService staffLocations)
        {
            _staffLocations = staffLocations;
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_staffLocations, ct);
            return Page();
        }
    }
}
