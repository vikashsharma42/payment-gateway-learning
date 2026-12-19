using System.ComponentModel.DataAnnotations;

namespace DineBook.Domain.Enums
{
    public enum Cuisine
    {
        [Display(Name = "North Indian")]
        NorthIndian,
        [Display(Name = "South Indian")]
        SouthIndian,
        [Display(Name = "Chinese")]
        Chinese,
        [Display(Name = "Italian")]
        Italian,
        [Display(Name = "Continental")]
        Continental,
        [Display(Name = "Mexican")]
        Mexican,
        [Display(Name = "Thai")]
        Thai,
        [Display(Name = "Japanese")]
        Japanese,
        [Display(Name = "Mediterranean")]
        Mediterranean,
        [Display(Name = "Street food")]
        StreetFood,
        [Display(Name = "Desserts and cafe")]
        DessertsAndCafe,
        [Display(Name = "Vegetarian")]
        Vegetarian
    }
}
