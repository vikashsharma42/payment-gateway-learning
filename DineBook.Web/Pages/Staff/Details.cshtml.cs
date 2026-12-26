using DineBook.Infrastructure.Database;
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
        private readonly ApplicationDbContext _applicationDbContext;


        public DetailsModel(ApplicationDbContext applicationDbContext)
        {
            _applicationDbContext = applicationDbContext;
        }

        // The restaurant and the assigned location. Null when not assigned.
        public StaffWorkspace Workspace { get; private set; }

        public async Task OnGetAsync(CancellationToken ct)
        {
            Workspace = await FindWorkspaceAsync(_applicationDbContext, ct);
        }
    }
}
