using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants
{
    // Read-only view of one restaurant. Changes are made on the Manage page.
    public class DetailsModel : AppPageModel
    {
        private readonly IReservationService _reservations;

        public DetailsModel(IReservationService reservations)
        {
            _reservations = reservations;
        }

        public Restaurant Restaurant { get; private set; }

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);

            return Restaurant is null ? NotFound() : Page();
        }
    }
}
