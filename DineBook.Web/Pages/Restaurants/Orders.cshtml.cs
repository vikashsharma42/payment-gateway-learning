using Microsoft.AspNetCore.Mvc;
using DineBook.Web.Infrastructure;

namespace DineBook.Web.Pages.Restaurants
{
    // /{slug}/Orders: orders now live on "My dining" with their bookings. Old links forward there.
    public class OrdersModel : AppPageModel
    {
        public IActionResult OnGet() => RedirectToPage("/Customer/Reservations");
    }
}
