using DineBook.Application.Paging;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin.Restaurants
{
    // Customer accounts registered with one restaurant, by name, paged
    public class CustomersModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly IRegistrationService _registration;

        public CustomersModel(ApplicationDbContext db, IRegistrationService registration)
        {
            _db = db;
            _registration = registration;
        }

        public RestaurantHeader Restaurant { get; private set; }

        public PagedResult<CustomerRow> Customers { get; private set; }

        [BindProperty(SupportsGet = true, Name = "Page")]
        public int PageNumber { get; set; } = 1;

        public record RestaurantHeader(long Id, string Name);

        public record CustomerRow(long Id, string FirstName, string LastName, string Email, string Phone, bool IsActive);

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            Restaurant = await _db.Restaurants.AsNoTracking()
                .Where(r => r.Id == id)
                .Select(r => new RestaurantHeader(r.Id, r.Name))
                .FirstOrDefaultAsync(ct);

            if (Restaurant is null)
                return NotFound();

            var rows = _db.ApplicationUsers.AsNoTracking()
                .Where(u => u.RestaurantId == id && u.Roles.Any(r => r.Role == UserRole.Customer))
                .OrderBy(u => u.FirstName).ThenBy(u => u.LastName).ThenBy(u => u.Id)
                .Select(u => new CustomerRow(u.Id, u.FirstName, u.LastName, u.Email, u.Phone, u.Status == Status.Active));

            Customers = await rows.ToPagedAsync(PageNumber, PagingExtensions.DefaultPageSize, ct);
            return Page();
        }

        // Turns a customer on or off. The account must belong to this restaurant, so an admin cannot reach another restaurant's customers through this page.
        public async Task<IActionResult> OnPostSetActiveAsync(long id, long userId, bool active, CancellationToken ct)
        {
            var belongs = await _db.ApplicationUsers.AnyAsync(u =>
                u.Id == userId && u.RestaurantId == id && u.Roles.Any(r => r.Role == UserRole.Customer), ct);

            if (!belongs)
                return NotFound();

            await _registration.SetUserActiveAsync(userId, active, ct);

            ToastSuccess(active ? "The customer account is on again." : "The customer account is off. Its open sessions end at their next request.");

            // "Page" is a reserved route value in Razor Pages (it names the page), so the page number goes in the query string
            var pageUrl = Url.Page("/Admin/Restaurants/Customers", new { id });
            return LocalRedirect($"{pageUrl}?Page={PageNumber}");
        }
    }
}
