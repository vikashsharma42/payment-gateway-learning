using DineBook.Web.Admin.Validation;
using Microsoft.AspNetCore.Mvc;
using DineBook.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;

namespace DineBook.Web.Admin.Models
{
    // Form fields for a new restaurant and its first location (Admin/Restaurants/Add). Every field of Restaurant,
    // of the first Location and of its LocationSetting is here, except the web addresses, which the backend makes from the names.
    public class RestaurantCreateDto
    {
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

        // NOT NULL in ddd-domain-migration.sql, so required here
        [Required(ErrorMessage = "Restaurant phone is required.")]
        [StringLength(20)]
        [Display(Name = "Phone")]
        [PhoneNumber]
        public string Phone { get; set; }


        [Required(ErrorMessage = "Restaurant email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email.")]
        [StringLength(254)]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required(ErrorMessage = "A short description of the restaurant is required.")]
        [StringLength(500)]
        [Display(Name = "About the restaurant")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Opening time is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "Opens at")]
        public TimeOnly OpensAt { get; set; } = new TimeOnly(12, 0);

        [Required(ErrorMessage = "Closing time is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "Closes at")]
        public TimeOnly ClosesAt { get; set; } = new TimeOnly(23, 0);

        [Range(0, 28, ErrorMessage = "Tax must be between 0% and 28%.")]
        [Display(Name = "Tax percent")]
        public decimal TaxPercent { get; set; } = 18m;

        [Range(0, 500, ErrorMessage = "System access fee must be between 0 and 500.")]
        [Display(Name = "System access fee (₹)")]
        public decimal SystemAccessFee { get; set; } = 10m;

        [Display(Name = "Cuisines")]
        public Collection<string> Cuisines { get; set; } = [];

        [Display(Name = "Amenities")]
        public Collection<string> Amenities { get; set; } = [];

        // ----- The restaurant's own Cashfree keys. Secrets are encrypted before they are saved. -----
        // The domain stores both environments. Each needs an app id and a secret key when the restaurant is created.
        // There is no "take payments with" choice: payments use production once its keys are saved.
        [Required(ErrorMessage = "Sandbox app id is required.")]
        [StringLength(100)]
        [Display(Name = "Sandbox app id")]
        public string CashfreeSandboxAppId { get; set; }

        [Required(ErrorMessage = "Sandbox secret key is required.")]
        [StringLength(200, ErrorMessage = "The secret key is too long.")]
        [Display(Name = "Sandbox secret key")]
        public string CashfreeSandboxSecretKey { get; set; }

        [Required(ErrorMessage = "Production app id is required.")]
        [StringLength(100)]
        [Display(Name = "Production app id")]
        public string CashfreeProductionAppId { get; set; }

        [Required(ErrorMessage = "Production secret key is required.")]
        [StringLength(200, ErrorMessage = "The secret key is too long.")]
        [Display(Name = "Production secret key")]
        public string CashfreeProductionSecretKey { get; set; }

        // ----- First location -----
        [Required(ErrorMessage = "Location name is required.")]
        [StringLength(100)]
        [Display(Name = "Location name")]
        public string LocationName { get; set; }

        // NOT NULL in ddd-domain-migration.sql, so required here
        [Required(ErrorMessage = "Location phone is required.")]
        [StringLength(20)]
        [Display(Name = "Location phone")]
        [PhoneNumber]
        public string LocationPhone { get; set; }


        [Required(ErrorMessage = "Location email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid location email.")]
        [StringLength(254)]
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
        public string Country { get; set; } = "India";

        [Required(ErrorMessage = "Zip code is required.")]
        [StringLength(20)]
        [Display(Name = "Zip / postal code")]
        public string ZipCode { get; set; }

        // ----- First location's tables (repeater rows: label, seats, private dining) -----
        [Display(Name = "Tables")]
        public Collection<RestaurantTableRow> Tables { get; set; } = new()
        {
            new RestaurantTableRow { Label = "T1", Seats = 2 },
            new RestaurantTableRow { Label = "T2", Seats = 2 },
            new RestaurantTableRow { Label = "T3", Seats = 4 },
        };

        // ----- First location's booking settings (LocationSetting) -----
        public LocationSettingsDto Settings { get; set; } = new();
    }

    // One table row from the Tables repeater on the Add restaurant form.
    public class RestaurantTableRow
    {
        [StringLength(20, ErrorMessage = "A table label is at most 20 characters.")]
        [Display(Name = "Table label")]
        public string Label { get; set; } = string.Empty;

        [Range(1, 50, ErrorMessage = "Seats must be between 1 and 50.")]
        [Display(Name = "Seats")]
        public int Seats { get; set; } = 2;

        [Display(Name = "Private dining")]
        public bool IsPrivate { get; set; }
    }
}
