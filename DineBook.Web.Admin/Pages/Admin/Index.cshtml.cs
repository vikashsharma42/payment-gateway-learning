using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace DineBook.Web.Admin.Pages.Admin
{
    // /Admin opens the restaurant list. The list itself lives on the Restaurants page (Metronic admin layout, DataTables).
    public class IndexModel : AppPageModel
    {
        public IActionResult OnGet() => RedirectToPage("/Admin/Restaurants/Index");
    }
}
