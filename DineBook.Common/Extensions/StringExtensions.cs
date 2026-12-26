using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace DineBook.Common.Extensions
{
    public static class StringExtensions
    {
        public static string GetInitials(this string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("Name cannot be null or empty.");
            }

            var words = name.Split(' ');
            if (words.Length == 0)
            {
                throw new ArgumentException("Name must contain at least one word.");
            }

            var initials = new StringBuilder();
            initials.Append(char.ToUpper(words[0][0], CultureInfo.InvariantCulture)); // Add first initial
            if (words.Length > 1)
            {
                initials.Append(char.ToUpper(words[^1][0], CultureInfo.InvariantCulture)); // Add last initial
            }
            return initials.ToString();
        }

        public static string ValueOrHyphen(this string s)
        {
            if (string.IsNullOrWhiteSpace(s))
            {
                return "-";
            }

            return s;
        }

        public static string RemoveAccent(this string txt)
        {
            var bytes = Encoding.GetEncoding("Cyrillic").GetBytes(txt);
            return Encoding.ASCII.GetString(bytes);
        }

        public static string FormatCurrency(this string amount, string currencyCode)
        {
            // Parse the amount string to a numeric type (double in this case)
            if (double.TryParse(amount, out var numericAmount))
            {
                var culture = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
                    .FirstOrDefault(c =>
                    {
                        try
                        {
                            var region = new RegionInfo(c.Name);
                            return region != null && region.ISOCurrencySymbol == currencyCode;
                        }
                        catch (ArgumentException)
                        {
                            return false; // Handle invalid culture name
                        }
                    });

                if (culture != null)
                {
                    // Get the currency symbol corresponding to the currency code
                    var currencySymbol = culture.NumberFormat.CurrencySymbol;

                    // Format the numeric amount using the currency symbol
                    return $"{currencySymbol}{numericAmount:N0}";
                }
            }
            return amount; // Return the amount unchanged if parsing fails or currency code not found
        }

        public static string ToCamelCase(this string input)
        {
            if (string.IsNullOrEmpty(input) || input.Length < 2)
            {
                return input;
            }

            return string.Concat(input[0].ToString().ToLowerInvariant(), input.AsSpan(1));
        }
    }
}