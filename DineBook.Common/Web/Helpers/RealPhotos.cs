using System;
using System.Collections.Generic;

namespace DineBook.Web.Admin.Helpers
{
    // Real photos (Wikimedia Commons) shown instead of the drawn sample artwork. Stored image paths are not changed,
    // so no database update is needed, and a dish without an entry keeps its own picture. Credits: docs/image-credits.md.
    public static class RealPhotos
    {
        private const string DishFolder = "/img/dishes/";
        private const string Extension = ".webp";

        private static readonly Dictionary<string, string> Dishes = new(StringComparer.Ordinal)
        {
            ["paneer-tikka"] = "https://commons.wikimedia.org/wiki/Special:FilePath/Panir_Tikka_Indian_cheese_grilled.jpg?width=500",
            ["paneer-butter-masala"] = "https://commons.wikimedia.org/wiki/Special:FilePath/Shahi_paneer.jpg?width=500",
            ["palak-paneer"] = "https://commons.wikimedia.org/wiki/Special:FilePath/Palakpaneer_Rayagada_Odisha_0009.jpg?width=500",
            ["jeera-rice"] = "https://commons.wikimedia.org/wiki/Special:FilePath/Jeera-rice.JPG?width=500",
            ["gulab-jamun"] = "https://commons.wikimedia.org/wiki/Special:FilePath/Two_Gulab_Jamun_in_a_plate_01.jpg?width=500",
            ["kulfi"] = "https://commons.wikimedia.org/wiki/Special:FilePath/Pan_Kulfi_with_Gulkand_Rabri.JPG?width=500",
            ["masala-chai"] = "https://commons.wikimedia.org/wiki/Special:FilePath/Masala_Chai.JPG?width=500",
            ["filter-coffee"] = "https://commons.wikimedia.org/wiki/Special:FilePath/Filter_Kaapi_at_Sarvana_Bhavan_Restaurant%2C_Chennai%2C_Tamil_Nadu.jpg?width=500",
            ["samosa"] = "https://commons.wikimedia.org/wiki/Special:FilePath/Samosa_and_Tamoto_Chilli_Ketchup_%E2%80%93_Kolkata.jpg?width=500",
            ["vada-pav"] = "https://commons.wikimedia.org/wiki/Special:FilePath/Crunchy_Crispy_Vada_pav.jpg?width=500",
            ["cheesecake"] = "https://commons.wikimedia.org/wiki/Special:FilePath/Begin_and_end_of_a_cheesecake.jpg?width=500",
        };

        private const string DiningRoom = "https://commons.wikimedia.org/wiki/Special:FilePath/Lalitha_Mahal_Palace_%2C_Mysore_-_The_Ball_Room_converted_to_a_restaurant_in_the_Palace_07.jpg?width=1280";
        private const string Cafe = "https://commons.wikimedia.org/wiki/Special:FilePath/Cafe_Braeunerhof_Wien_2004.jpg?width=1280";

        // The real photo for a sample dish path, or the path itself when there is none
        public static string Dish(string src)
        {
            if (src is null || !src.StartsWith(DishFolder, StringComparison.Ordinal) || !src.EndsWith(Extension, StringComparison.Ordinal))
            {
                return src;
            }

            var name = src.Substring(DishFolder.Length, src.Length - DishFolder.Length - Extension.Length);
            return Dishes.TryGetValue(name, out var photo) ? photo : src;
        }

        // CSS background layers: the real photo on top, the local picture underneath in case it cannot load
        public static string VenueBackground(string slug, string localPath)
        {
            var photo = slug switch
            {
                "spice-route" => DiningRoom,
                "chai-co" => Cafe,
                _ => null,
            };

            return photo is null ? "url('" + localPath + "')" : "url('" + photo + "'), url('" + localPath + "')";
        }
    }
}
