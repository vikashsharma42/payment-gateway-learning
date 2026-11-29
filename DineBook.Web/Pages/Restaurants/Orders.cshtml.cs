using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DineBook.Web.Pages.Restaurants
{
    // /{slug}/Orders: orders now live on "My dining" with their bookings. Old links forward there.
    public class OrdersModel : PageModel
    {
        public IActionResult OnGet() => RedirectToPage("/Customer/Reservations");
    }
}
