using DineBook.Web.Admin.Validation;
using Microsoft.AspNetCore.Mvc;
using System;
using DineBook.Domain.Enums;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;

namespace DineBook.Web.Admin.Models
{
    // Form fields for editing a restaurant and its first location (Admin/Restaurants/Edit).
    // The payment keys and the tables are not here: they are changed elsewhere.
    public class RestaurantEditDto
    {
        public long LocationId { get; set; }

        // ----- Restaurant -----
        [Required(ErrorMessage = "Name is required.")]
        [StringLength(100)]
        [Display(Name = "Restaurant name")]
        [PageRemote(PageHandler = "IsRestaurantNameAvailable", HttpMethod = "POST", ErrorMessage = "A restaurant with this name already exists.")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Tax type is required.")]
        [StringLength(20)]
        [Display(Name = "Tax type")]
        public string TaxType { get; set; } = "GST";

        [Display(Name = "Open for bookings")]
        public bool IsOpen { get; set; } = true;

        [Required(ErrorMessage = "Owner name is required.")]
        [StringLength(150)]
        [Display(Name = "Owner name")]
        public string OwnerName { get; set; }

        [Display(Name = "Phone")]
        [PhoneNumber]
        public string Phone { get; set; }


        [Required(ErrorMessage = "Email is required.")]
        [StringLength(254)]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [StringLength(500)]
        [Display(Name = "Description")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Opening time is required.")]
        [Display(Name = "Opens at")]
        public TimeOnly OpensAt { get; set; } = new TimeOnly(12, 0);

        [Required(ErrorMessage = "Closing time is required.")]
        [Display(Name = "Closes at")]
        public TimeOnly ClosesAt { get; set; } = new TimeOnly(23, 0);

        [Range(0, 28, ErrorMessage = "Tax must be 0 to 28%.")]
        [Display(Name = "Tax percent")]
        public decimal TaxPercent { get; set; } = 18m;

        [Range(0, 500, ErrorMessage = "System access fee must be 0 to 500.")]
        [Display(Name = "System access fee")]
        public decimal SystemAccessFee { get; set; } = 10m;

        public Collection<string> Cuisines { get; set; } = [];

        public Collection<string> Amenities { get; set; } = [];

        // ----- First location -----
        [Required(ErrorMessage = "Location name is required.")]
        [StringLength(100)]
        [Display(Name = "Location name")]
        public string LocationName { get; set; }

        [PhoneNumber]
        public string LocationPhone { get; set; }


        [Required(ErrorMessage = "Location email is required.")]
        [StringLength(254)]
        [EmailAddress]
        [Display(Name = "Location email")]
        public string LocationEmail { get; set; }

        [Required(ErrorMessage = "Street is required.")]
        [StringLength(200)]
        [Display(Name = "Street")]
        public string Street { get; set; }

        [Required(ErrorMessage = "City is required.")]
        [StringLength(100)]
        [Display(Name = "City")]
        public string City { get; set; }

        [Required(ErrorMessage = "State is required.")]
        [StringLength(100)]
        [Display(Name = "State")]
        public string State { get; set; }

        [Required(ErrorMessage = "Country is required.")]
        [StringLength(100)]
        [Display(Name = "Country")]
        public string Country { get; set; }

        [Required(ErrorMessage = "Zip code is required.")]
        [StringLength(20)]
        [Display(Name = "Zip / postal code")]
        public string ZipCode { get; set; }

        // ----- First location's booking settings -----
        public LocationSettingsDto Settings { get; set; } = new();
    }
}
