using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Customer
{
    // /customer: home of the customer area. The customer area is limited to customers, so
    // signed-out visitors are sent to sign in first. Then they land on the dashboard.
    public class IndexModel : AppPageModel
    {
        // Nothing to await: a redirect only. The token is accepted so every handler has the same shape.
        public Task<IActionResult> OnGetAsync(CancellationToken ct) =>
            Task.FromResult<IActionResult>(RedirectToPage("/Customer/Reservations"));
    }
}
