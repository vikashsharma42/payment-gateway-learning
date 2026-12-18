using DineBook.Domain.Enums;
using System;
using System.Collections.Generic;

namespace DineBook.Domain.ValueObjects
{
    // The choices a restaurant can tick. Names match the enums, which the admin service parses back.
    public static class RestaurantFeatures
    {
        // Separates the stored choices, for example "Indian,Chinese"
        public const char Separator = ',';

        public static readonly IReadOnlyList<string> Cuisines = Enum.GetNames<Cuisine>();

        public static readonly IReadOnlyList<string> Amenities = Enum.GetNames<Amenity>();
    }
}
