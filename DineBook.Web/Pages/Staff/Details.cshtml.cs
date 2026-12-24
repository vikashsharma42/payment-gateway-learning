using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff
{
    // Restaurant and assigned location details, shared by managers and staff. Read only.
    // Only the essentials are shown: no charges, no payment account (keys), no staff or customer data.
    [Authorize(Roles = nameof(UserRole.Manager) + "," + nameof(UserRole.Staff))]
    public class DetailsModel : AppPageModel
    {
        private readonly IStaffLocationService _staffLocations;

        public DetailsModel(IStaffLocationService staffLocations)
        {
            _staffLocations = staffLocations;
        }

        // The restaurant and the assigned location. Null when not assigned.
        public StaffWorkspace Workspace { get; private set; }

        public async Task OnGetAsync(CancellationToken ct)
        {
            Workspace = await _staffLocations.GetWorkspaceAsync(CurrentUserId, null, ct);
        }
    }
}
