using DineBook.Application.Services.Interface;
using DineBook.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace DineBook.Web.ViewComponents
{
    // The location pill (header) and its picker (outside the header). Shown on every restaurant page;
    // pages that must not show it (deposit and payment pages) set ViewData["HideLocationPill"] = true.
    public sealed class LocationPillViewComponent : ViewComponent
    {
        private readonly IReservationService _reservations;

        public LocationPillViewComponent(IReservationService reservations)
        {
            _reservations = reservations;
        }

        public async Task<IViewComponentResult> InvokeAsync(string slug, string locationSlug, bool picker = false)
        {
            if (string.IsNullOrWhiteSpace(slug))
                return Content(string.Empty);

            var restaurant = await _reservations.GetRestaurantBySlugAsync(slug);
            if (restaurant is null || !restaurant.IsActive)
                return Content(string.Empty);

            // The location in the address, or the restaurant's default location when there is none
            var location = string.IsNullOrWhiteSpace(locationSlug)
                ? (restaurant.DefaultLocation is { Status: DineBook.Domain.Enums.Status.Active } d ? d : restaurant.Locations.Where(l => l.Status == DineBook.Domain.Enums.Status.Active).FirstOrDefault())
                : restaurant.Locations.Where(l => l.Status == DineBook.Domain.Enums.Status.Active).FirstOrDefault(l => string.Equals(l.Slug, locationSlug, StringComparison.OrdinalIgnoreCase));
            if (location is null)
                return Content(string.Empty);

            // The switcher keeps the tab that is open (menu, book or overview)
            var path = ViewContext.HttpContext.Request.Path.Value ?? string.Empty;
            var tab = path.EndsWith("/menu", StringComparison.OrdinalIgnoreCase) ? "menu"
                : path.EndsWith("/book", StringComparison.OrdinalIgnoreCase) ? "book"
                : "overview";

            var model = new RestaurantHeader(restaurant, location, tab);
            return View(picker ? "Picker" : "Pill", model);
        }
    }
}
