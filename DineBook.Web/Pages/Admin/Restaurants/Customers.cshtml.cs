using DineBook.Application.Paging;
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

        public CustomersModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public RestaurantHeader Restaurant { get; private set; }

        public PagedResult<CustomerRow> Customers { get; private set; }

        [BindProperty(SupportsGet = true, Name = "Page")]
        public int PageNumber { get; set; } = 1;

        public record RestaurantHeader(long Id, string Name);

        public record CustomerRow(long Id, string FirstName, string LastName, string Email, string Phone);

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
                .Select(u => new CustomerRow(u.Id, u.FirstName, u.LastName, u.Email, u.Phone));

            Customers = await rows.ToPagedAsync(PageNumber, PagingExtensions.DefaultPageSize, ct);
            return Page();
        }
    }
}
