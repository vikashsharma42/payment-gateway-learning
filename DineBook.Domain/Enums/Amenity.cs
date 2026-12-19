using System.ComponentModel.DataAnnotations;

namespace DineBook.Domain.Enums
{
    public enum Amenity
    {
        [Display(Name = "Parking")]
        Parking,
        [Display(Name = "Wheelchair access")]
        WheelchairAccess,
        [Display(Name = "Wi-Fi")]
        WiFi,
        [Display(Name = "Outdoor seating")]
        OutdoorSeating,
        [Display(Name = "Live music")]
        LiveMusic,
        [Display(Name = "Pet friendly")]
        PetFriendly,
        [Display(Name = "Kids area")]
        KidsArea,
        [Display(Name = "Bar")]
        Bar,
        [Display(Name = "Air conditioning")]
        AirConditioning
    }
}
