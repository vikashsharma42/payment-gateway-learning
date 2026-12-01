using DineBook.Domain.Enums;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace DineBook.Web.Pages
{
    // "/" is not a directory any more. A signed-in customer goes straight to their own restaurant.
    // Everyone else gets the "couldn't find a restaurant" page, which explains how to open a restaurant link.
    public class DirectoryModel : AppPageModel
    {
        public IActionResult OnGetAsync()
        {
            var role = CurrentUser.RoleName(User);
            var slug = CurrentUser.RestaurantSlug(User);

            if (role == UserRole.Customer && !string.IsNullOrWhiteSpace(slug))
            {
                return RedirectToPage("/Restaurants/Index", new { slug });
            }

            Response.StatusCode = StatusCodes.Status404NotFound;
            return Page();
        }
    }
}
