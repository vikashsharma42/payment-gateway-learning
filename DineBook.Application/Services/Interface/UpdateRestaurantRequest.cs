using DineBook.Domain.Enums;
using System;
using System.Collections.Generic;

namespace DineBook.Application.Services.Interface
{
    // The restaurant's own details, as saved from the Edit page. The payment keys are not part of this request.
    public sealed record UpdateRestaurantRequest(
        string Name,
        TimeOnly OpensAt,
        TimeOnly ClosesAt,
        string OwnerName,
        string Phone,
        string Email,
        string Description,
        string TaxType,
        decimal TaxPercent,
        decimal SystemAccessFee,
        IList<Cuisine> Cuisines,
        IList<Amenity> Amenities,
        bool IsOpen);
}
