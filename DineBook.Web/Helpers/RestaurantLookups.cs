using DineBook.Domain.Entities;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Web.Helpers
{
    // Reads what the page has loaded. Callers must include Table.Location (and Restaurant.Tables) in their query.
    public static class RestaurantLookups
    {
        public static IReadOnlyCollection<Table> TablesAt(this Restaurant restaurant, Location location) =>
            restaurant.Tables.Where(t => t.LocationId == location.Id).ToList();

        public static string LocationSlugFor(this Restaurant restaurant, Reservation booking) =>
            booking.Table?.Location?.Slug ?? string.Empty;
    }
}
