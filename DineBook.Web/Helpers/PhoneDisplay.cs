using DineBook.Domain.Enums;
using DineBook.Domain.ValueObjects;

namespace DineBook.Web.Helpers
{
    // Shows a customer's phone with its dial code, for example "+91 98765 43210".
    // No emoji flag here: emoji flags show as two letters ("IN") on Windows.
    public static class PhoneDisplay
    {
        public static string Show(Country? country, string storedPhone)
        {
            if (string.IsNullOrWhiteSpace(storedPhone))
                return string.Empty;

            var chosen = country ?? CountryRules.Default;
            return $"{chosen.Rules().DisplayDial} {PhoneNumbers.Format(chosen, storedPhone)}";
        }
    }
}
