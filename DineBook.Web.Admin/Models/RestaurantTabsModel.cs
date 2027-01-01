using DineBook.Domain.Entities;
using System.Linq;

namespace DineBook.Web.Admin.Models
{
    // The header and tab strip at the top of a restaurant's admin pages. ActiveTab is one of: details, locations, tables, customers, staff, menu.
    public sealed record RestaurantTabsModel(Restaurant Restaurant, string ActiveTab)
    {
        public long RestaurantId => Restaurant.Id;

        public string TabClass(string key) => ActiveTab == key ? "nav-link active" : "nav-link";

        public string TabCurrent(string key) => ActiveTab == key ? "page" : null;

        // Two letters for the logo circle, from the first two words of the name
        public string Initials => string.Concat((Restaurant.Name ?? string.Empty)
            .Split(' ', System.StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(word => char.ToUpperInvariant(word[0])));

        // The restaurant's default location, or its first location when no default is set
        public string AddressLine
        {
            get
            {
                var location = Restaurant.DefaultLocation ?? Restaurant.Locations.FirstOrDefault();
                return location?.Address is null
                    ? "No address yet"
                    : $"{location.Address.Street}, {location.Address.City}, {location.Address.State}";
            }
        }

        // Shows a dash for a value that is not filled in
        public string Text(string value) => string.IsNullOrWhiteSpace(value) ? "—" : value;
    }
}
