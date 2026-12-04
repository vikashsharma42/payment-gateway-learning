using Microsoft.AspNetCore.Mvc;
using DineBook.Web.Infrastructure;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Restaurants
{
    // /{slug}/Orders: orders now live on "My dining" with their bookings. Old links forward there.
    public class OrdersModel : AppPageModel
    {
        public Task<IActionResult> OnGetAsync(CancellationToken ct) =>
            Task.FromResult<IActionResult>(RedirectToPage("/Customer/Reservations"));
    }
}
