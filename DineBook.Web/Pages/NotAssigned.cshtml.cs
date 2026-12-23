using DineBook.Domain.Enums;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;

namespace DineBook.Web.Pages
{
    // Shown to a staff member or manager whose dashboard address cannot be built (no restaurant, or no web address)
    [Authorize(Roles = nameof(UserRole.Staff) + "," + nameof(UserRole.Manager))]
    public class NotAssignedModel : AppPageModel
    {
        public void OnGet()
        {
        }
    }
}
