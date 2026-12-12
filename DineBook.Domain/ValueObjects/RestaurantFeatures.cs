using DineBook.Domain.Validation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.ValueObjects
{
    // The choices an owner ticks when creating a restaurant. The lists live here, and the wizard reads them.
    // Each restaurant stores its choices as one comma-separated text column (Cuisines, Amenities, PaymentMethods).
    // The database only limits the length; the list and the rules are checked here.
    public static class RestaurantFeatures
    {
        public const string Separator = ", ";

        public const int CuisinesMaxLength = 300;
        public const int AmenitiesMaxLength = 500;
        public const int PaymentMethodsMaxLength = 200;

        public static readonly IReadOnlyList<string> Cuisines = new[]
        {
            "North Indian", "South Indian", "Chinese", "Italian", "Continental", "Mexican",
            "Thai", "Japanese", "Mediterranean", "Street food", "Desserts and cafe", "Vegetarian",
        };

        public static readonly IReadOnlyList<string> Amenities = new[]
        {
            "Parking", "Wheelchair access", "Wi-Fi", "Outdoor seating", "Live music",
            "Pet friendly", "Kids area", "Bar", "Air conditioning",
        };

        public static readonly IReadOnlyList<string> PaymentMethods = new[]
        {
            "Cash", "Credit or debit card", "UPI", "Net banking", "Wallet",
        };

        // Checks each chosen value against its list, removes duplicates, and returns the stored text (in list spelling)
        public static string Join(IEnumerable<string> chosen, IReadOnlyList<string> allowed, string listName, int maxLength)
        {
            var values = (chosen ?? Array.Empty<string>())
                .Select(v => (v ?? string.Empty).Trim())
                .Where(v => v.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var spelled = new List<string>();
            foreach (var value in values)
            {
                var match = allowed.FirstOrDefault(a => string.Equals(a, value, StringComparison.OrdinalIgnoreCase));
                DomainValidation<bool>.Ensure(match is not null).IsTrue($"Choose {listName} from the list.");
                spelled.Add(match);
            }

            var text = string.Join(Separator, spelled);
            DomainValidation<bool>.Ensure(text.Length <= maxLength).IsTrue($"Too many {listName} chosen.");
            return text;
        }
    }
}
