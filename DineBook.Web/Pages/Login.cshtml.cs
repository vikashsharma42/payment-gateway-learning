using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DineBook.Web.Pages
{
    // Kept so old links still work. Administrators sign in at /admin/login; everyone else at their restaurant's address.
    public class LoginModel : PageModel
    {
        public IActionResult OnGet(string returnUrl, bool denied = false) =>
            RedirectToPage("/Admin/Login", new { returnUrl, denied });
    }
}
