using DineBook.Application.Services.Interface;
using DineBook.Domain.Exceptions;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Staff.Menu
{
    // Checks that a dish or category belongs to the location before a menu change. Static: each page
    // injects its own services and passes the admin service it already has.
    public static class MenuChecks
    {
        public static async Task EnsureOnMenuAsync(IRestaurantAdminService admin, long restaurantId, long locationId, long menuItemId, CancellationToken ct)
        {
            var items = await admin.GetMenuAsync(restaurantId, locationId, ct);
            if (!items.Any(i => i.Id == menuItemId))
                throw new DomainException("This dish is not on this location's menu.");
        }

        public static async Task EnsureCategoryAsync(IRestaurantAdminService admin, long restaurantId, long locationId, long categoryId, CancellationToken ct)
        {
            var categories = await admin.GetMenuCategoriesAsync(restaurantId, locationId, ct);
            if (!categories.Any(c => c.Id == categoryId))
                throw new DomainException("This category is not on this location's menu.");
        }
    }
}
