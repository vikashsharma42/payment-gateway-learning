using DineBook.Application.Paging;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Infrastructure.Database;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin.Restaurants
{
    // Customers who have booked at one restaurant, newest names first, paged
    public class CustomersModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly ApplicationDbContext _db;

        public CustomersModel(IReservationService reservations, ApplicationDbContext db)
        {
            _reservations = reservations;
            _db = db;
        }

        public Restaurant Restaurant { get; private set; }

        public PagedResult<CustomerRow> Customers { get; private set; }

        [BindProperty(SupportsGet = true, Name = "Page")]
        public int PageNumber { get; set; } = 1;

        public record CustomerRow(long Id, string FirstName, string LastName, string Email, string Phone, int Bookings);

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);
            if (Restaurant is null)
                return NotFound();

            var rows = _db.ApplicationUsers.AsNoTracking()
                .Where(u => _db.Reservations.Any(r => r.RestaurantId == id && r.ApplicationUserId == u.Id))
                .OrderBy(u => u.FirstName).ThenBy(u => u.LastName).ThenBy(u => u.Id)
                .Select(u => new CustomerRow(
                    u.Id, u.FirstName, u.LastName, u.Email, u.Phone,
                    _db.Reservations.Count(r => r.RestaurantId == id && r.ApplicationUserId == u.Id)));

            Customers = await rows.ToPagedAsync(PageNumber, PagingExtensions.DefaultPageSize, ct);
            return Page();
        }
    }
}
