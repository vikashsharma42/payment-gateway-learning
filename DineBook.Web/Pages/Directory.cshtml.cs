using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace DineBook.Web.Pages
{
    // "/" is the DineBook platform entry point, not a restaurant. It has no page of its own and is not a directory:
    // it only sends the visitor to where their account belongs (the same rule every sign-in page uses).
    // A signed-in administrator goes to the admin dashboard, staff and managers to the staff dashboard,
    // and a customer to their own restaurant. Everyone else goes to the administrator sign-in.
    // Restaurant addresses (/{slug}) and location addresses (/{slug}/{locationSlug}) are separate pages.
    public class DirectoryModel : AppPageModel
    {
        public IActionResult OnGet()
        {
            if (IsAuthenticated)
            {
                var destination = RedirectAfterSignIn(CurrentUserRole, CurrentUser.RestaurantSlug(User), null);
                if (destination is not null)
                    return destination;
            }

            return RedirectToPage("/Admin/Login");
        }
    }
}
