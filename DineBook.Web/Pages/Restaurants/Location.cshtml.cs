using DineBook.Application.Configuration;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Restaurants
{
    // /{slug}/{locationSlug}: the restaurant's main page for one open location
    public class LocationModel : AppPageModel
    {
        // How many dishes the main page features
        private const int FeaturedDishCount = 6;

        private readonly IReservationService _reservations;
        private readonly IMenuService _menu;
        private readonly IPaymentService _payments;
        private readonly DiningOptions _dining;

        public LocationModel(
            IReservationService reservations,
            IMenuService menu,
            IPaymentService payments,
            IOptions<DiningOptions> dining)
        {
            _reservations = reservations;
            _menu = menu;
            _payments = payments;
            _dining = dining.Value;
        }

        // Restaurant local day, and the last day a table can be booked (for the quick-book form)
        public DateOnly Today { get; private set; }

        public DateOnly LastBookableDay => Today.AddDays(_dining.MaxAdvanceDays);

        public int MaxGuests => _dining.MaxGuestsPerBooking;

        public decimal BookingAdvance => _payments.BookingAdvance;

        public decimal CancellationFee => _payments.CancellationFee;

        // Whether the restaurant is open right now, and a short line such as "Open now · until 11:00 PM"
        public bool IsOpenNow { get; private set; }

        public string OpeningStatus { get; private set; }

        [BindProperty(SupportsGet = true)]
        public string Slug { get; set; }

        [BindProperty(SupportsGet = true)]
        public string LocationSlug { get; set; }

        public Restaurant Restaurant { get; private set; }

        public Location SelectedLocation { get; private set; }

        public string LocationAddress { get; set; }

        // Dishes with a photo, from the restaurant's live menu. Empty when none has one.
        public IReadOnlyList<MenuItem> FeaturedItems { get; private set; } = Array.Empty<MenuItem>();

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            if (Restaurant is null || !Restaurant.IsActive)
                return NotFound();

            SelectedLocation = Restaurant.ActiveLocations
                .FirstOrDefault(l => string.Equals(l.Slug, LocationSlug, StringComparison.OrdinalIgnoreCase));
            if (SelectedLocation is null)
                return NotFound();

            LocationAddress = string.Join(", ",
                new[]
                {
                    SelectedLocation.Address.Street,
                    SelectedLocation.Address.City,
                    SelectedLocation.Address.State,
                    SelectedLocation.Address.Country,
                    SelectedLocation.Address.ZipCode
                }.Where(x => !string.IsNullOrWhiteSpace(x)));

            var now = _reservations.LocalNow();
            Today = DateOnly.FromDateTime(now);
            SetOpeningStatus(TimeOnly.FromDateTime(now));

            var dishes = await _menu.GetAvailableItemsAsync(Restaurant.Id, ct);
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

            IsOpenNow = closes > opens ? time >= opens && time < closes : time >= opens || time < closes;

            if (IsOpenNow)
            {
                OpeningStatus = "Open now · until " + closes.ToString("h:mm tt", CultureInfo.InvariantCulture);
            }
            else if (closes > opens && time < opens)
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