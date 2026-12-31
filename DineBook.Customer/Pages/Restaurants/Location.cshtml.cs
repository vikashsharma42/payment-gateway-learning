using DineBook.Application.Configuration;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DineBook.Domain.Helpers;

namespace DineBook.Web.Admin.Pages.Restaurants
{
    // /{slug}/{locationSlug}: the restaurant's main page for one open location
    public class LocationModel : AppPageModel
    {
        // How many dishes the main page features
        private const int FeaturedDishCount = 6;

        private readonly IReservationService _reservations;
        private readonly IMenuService _menu;
        private readonly DiningOptions _dining;

        public LocationModel(
            IReservationService reservations,
            IMenuService menu,
            IOptions<DiningOptions> dining)
        {
            _reservations = reservations;
            _menu = menu;
            _dining = dining.Value;
        }

        // Restaurant local day, and the last day a table can be booked (for the quick-book form)
        public DateOnly Today { get; private set; }

        public DateOnly LastBookableDay => Today.AddDays(_dining.MaxAdvanceDays);

        // Booking limits of this location, saved by its manager
        public LocationBookingPolicy Policy { get; private set; }

        // The booking deposit and cancellation charge of a party of one (the smallest party), shown before a party size is chosen
        public DepositQuote Deposit => Policy?.DepositFor(1) ?? DepositQuote.None;

        public decimal BookingAdvance => Deposit.Advance;

        public decimal CancellationFee => Deposit.CancellationCharge;

        // Whether the restaurant is open right now, and a short line such as "Open now · until 11:00 PM"
        public bool IsOpenNow { get; private set; }

        public string OpeningStatus { get; private set; }

        [BindProperty(SupportsGet = true)]
        public string Slug { get; set; }

        [BindProperty(SupportsGet = true)]
        public string LocationSlug { get; set; }

        public Restaurant Restaurant { get; private set; }

        public Location SelectedLocation { get; private set; }

        // Dishes with a photo, from this location's live menu. Empty when none has one.
        public IReadOnlyList<MenuItem> FeaturedItems { get; private set; } = Array.Empty<MenuItem>();

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            if (Restaurant is null || !Restaurant.IsActive)
                return NotFoundWithToast(RestaurantNotFoundMessage);

            SelectedLocation = Restaurant.Locations.Where(l => l.Status == DineBook.Domain.Enums.Status.Active)
                .FirstOrDefault(l => string.Equals(l.Slug, LocationSlug, StringComparison.OrdinalIgnoreCase));
            if (SelectedLocation is null)
                return NotFoundWithToast(LocationNotFoundMessage);

            Policy = SelectedLocation.TryGetBookingPolicy();

            var now = _reservations.LocalNow();
            Today = DateOnly.FromDateTime(now);
            SetOpeningStatus(TimeOnly.FromDateTime(now));

            var dishes = await _menu.GetAvailableItemsAsync(Restaurant.Id, SelectedLocation.Id, ct);
            FeaturedItems = dishes
                .Where(d => !string.IsNullOrWhiteSpace(d.ImageUrl))
                .Take(FeaturedDishCount)
                .ToList();

            return Page();
        }

        // Compares times of day in restaurant local time, the same rule the booking checks use
        private void SetOpeningStatus(TimeOnly time)
        {
            var opens = Restaurant.OpensAt;
            var closes = Restaurant.ClosesAt;

            if (time >= opens && time < closes)
            {
                IsOpenNow = true;
                OpeningStatus = "Open now · until " + closes.ToString("h:mm tt", CultureInfo.InvariantCulture);
            }
            else if (time < opens)
            {
                OpeningStatus = "Opens at " + opens.ToString("h:mm tt", CultureInfo.InvariantCulture);
            }
            else
            {
                OpeningStatus = "Closed for today";
            }
        }
    }
}