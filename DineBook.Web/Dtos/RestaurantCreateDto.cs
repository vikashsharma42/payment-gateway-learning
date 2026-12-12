using System;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;

namespace DineBook.Web.Dtos
{
    // Form fields for a new restaurant and its first location (Admin/Restaurants/New). Every field of Restaurant,
    // of the first Location and of its LocationSetting is here, except the ones the platform sets (tax type, status, slug).
    public class RestaurantCreateDto
    {
        // ----- Restaurant -----
        [Required(ErrorMessage = "Name is required.")]
        [StringLength(100)]
        [Display(Name = "Restaurant name")]
        public string Name { get; set; }

        [StringLength(60, ErrorMessage = "The web address can be up to 60 characters.")]
        [RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$", ErrorMessage = "Use lower-case letters, numbers and single hyphens, for example spice-route.")]
        [Display(Name = "Restaurant web address (optional)")]
        public string Slug { get; set; }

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
        [StringLength(15)]
        [Display(Name = "Phone")]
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

        [Display(Name = "Payment methods")]
        public Collection<string> PaymentMethods { get; set; } = [];

        // ----- The restaurant's own Cashfree keys. Secrets are encrypted before they are saved. -----
        // Both environments need an app id and secret key when a restaurant is created (checked by the service).
        [Required(ErrorMessage = "Choose sandbox or production.")]
        [RegularExpression("^(sandbox|production)$", ErrorMessage = "Choose sandbox or production.")]
        [Display(Name = "Take payments with")]
        public string CashfreeEnvironment { get; set; } = "sandbox";

        [StringLength(100)]
        [Display(Name = "Sandbox app id")]
        public string CashfreeSandboxAppId { get; set; }

        [StringLength(200, ErrorMessage = "The secret key is too long.")]
        [Display(Name = "Sandbox secret key")]
        public string CashfreeSandboxSecretKey { get; set; }

        [StringLength(100)]
        [Display(Name = "Production app id")]
        public string CashfreeProductionAppId { get; set; }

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
        [StringLength(15)]
        [Display(Name = "Location phone")]
        public string LocationPhone { get; set; }

        [StringLength(60, ErrorMessage = "The web address can be up to 60 characters.")]
        [RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$", ErrorMessage = "Use lower-case letters, numbers and single hyphens, for example main.")]
        [Display(Name = "Location web address (optional)")]
        public string LocationSlug { get; set; }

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

        // ----- First location's tables and menu (text, one line per table or dish) -----
        [Required(ErrorMessage = "Add at least one table.")]
        [StringLength(2000, ErrorMessage = "The tables list is too long.")]
        [Display(Name = "Tables")]
        public string TablesText { get; set; } = "T1, 2\nT2, 2\nT3, 4";

        [StringLength(4000, ErrorMessage = "The menu is too long.")]
        [Display(Name = "Menu")]
        public string MenuText { get; set; }

        // ----- First location's booking settings (LocationSetting) -----
        public LocationSettingsDto Settings { get; set; } = new();
    }
}
