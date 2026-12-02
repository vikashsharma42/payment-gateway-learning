using DineBook.Domain.Enums;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages
{
    // "/" is not a directory any more. A signed-in customer goes straight to their own restaurant.
    // Everyone else gets the "couldn't find a restaurant" page, which explains how to open a restaurant link.
    public class DirectoryModel : AppPageModel
    {
        public Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
        {
            var slug = CurrentUser.RestaurantSlug(User);

            if (CurrentUserRole == UserRole.Customer && !string.IsNullOrWhiteSpace(slug))
            {
                return Task.FromResult<IActionResult>(RedirectToPage("/Restaurants/Index", new { slug }));
            }

            Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.FromResult<IActionResult>(Page());
        }
    }
}
