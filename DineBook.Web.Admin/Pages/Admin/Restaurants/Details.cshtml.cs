using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Web.Admin.Models;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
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

        // The tab strip reads the restaurant id and the active tab from here.
        public RestaurantTabsModel Tabs => new(Restaurant.Id, "details");

        // The restaurant's default location, or its first location when no default is set
        private Location DefaultLocation => Restaurant.DefaultLocation ?? Restaurant.Locations.FirstOrDefault();

        public string AddressLine => DefaultLocation?.Address is null
            ? "No address yet"
            : $"{DefaultLocation.Address.Street}, {DefaultLocation.Address.City}, {DefaultLocation.Address.State}";

        // Two letters for the logo circle, from the first two words of the name
        public string Initials => string.Concat((Restaurant.Name ?? string.Empty)
            .Split(' ', System.StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(word => char.ToUpperInvariant(word[0])));

        public string CuisineText => Restaurant.Cuisine.Count == 0 ? "None selected" : string.Join(", ", Restaurant.Cuisine);

        public string AmenityText => Restaurant.Amenity.Count == 0 ? "None selected" : string.Join(", ", Restaurant.Amenity);

        // Shows a dash for a value that is not filled in
        public string Text(string value) => string.IsNullOrWhiteSpace(value) ? "—" : value;

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantAsync(id, ct);

            return Restaurant is null ? NotFound() : Page();
        }
    }
}
