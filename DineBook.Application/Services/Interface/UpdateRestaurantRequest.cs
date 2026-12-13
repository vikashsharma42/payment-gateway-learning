using System;
using System.Collections.Generic;

namespace DineBook.Application.Services.Interface
{
    // The restaurant's own details, as saved from the Edit page. A blank secret in PaymentAccount keeps the stored key.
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
        IEnumerable<string> Cuisines,
        IEnumerable<string> Amenities,
        bool IsOpen,
        PaymentAccountRequest PaymentAccount);
}
