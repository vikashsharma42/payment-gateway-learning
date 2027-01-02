using DineBook.Domain.Helpers;
using DineBook.Web.Admin.Validation;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace DineBook.Web.Admin.Models
{
    public class LocationDto
    {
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

        // The booking settings of this location
        public LocationSettingDto Settings { get; set; } = new();

        // The tables of this location (repeater rows: label, seats, private dining)
        public IList<RestaurantTableRow> Tables { get; set; } = [];
    }

    // The booking settings of one location. Admin sets them when the location is created; the amounts are checked by the domain.
    public class LocationSettingDto
    {
        [Range(1, 100, ErrorMessage = "Guests booked straight away must be 1 to 100.")]
        [Display(Name = "Guests booked straight away online")]
        public int MaxGuestsPerBooking { get; set; } = 9;

        [Range(1, 100, ErrorMessage = "Family party from must be 1 to 100 guests.")]
        [Display(Name = "Family party from (guests)")]
        public int FamilyPartyMinGuests { get; set; } = 10;

        [Range(1, 500, ErrorMessage = "Largest party must be 1 to 500 guests.")]
        [Display(Name = "Largest party (guests)")]
        public int MaxPartyGuests { get; set; } = 40;

        [Range(1, 100, ErrorMessage = "Private room fewest seats must be 1 to 100.")]
        [Display(Name = "Private room: fewest seats")]
        public int PrivateDiningMinSeats { get; set; } = 20;

        [Range(1, 100, ErrorMessage = "Private room most seats must be 1 to 100.")]
        [Display(Name = "Private room: most seats")]
        public int PrivateDiningMaxSeats { get; set; } = 40;

        [Range(1, 50, ErrorMessage = "Most combined tables must be 1 to 50.")]
        [Display(Name = "Most tables a large party may combine")]
        public int MaxCombinedTables { get; set; } = 4;

        [Range(0, 10000000, ErrorMessage = "Private room minimum food order cannot be negative.")]
        [Display(Name = "Private dining room minimum food order (₹)")]
        public decimal PrivateDiningMinimumFoodOrder { get; set; } = 1500m;

        [Required(ErrorMessage = "Table sizes are required.")]
        [StringLength(300)]
        [Display(Name = "Standard table sizes: seats and minimum food order (₹), one per line")]
        public string TableSizes { get; set; } = "2: 400\n3: 500\n4: 600\n6: 800\n8: 1000\n10: 1200";

        [Required(ErrorMessage = "Deposit rules are required.")]
        [StringLength(600)]
        [Display(Name = "Deposit rules: kind, fewest guests, most guests, base amount (₹), advance %, cancellation %, one per line")]
        public string DepositRules { get; set; } = "Standard, 1, 9, 1500, 40, 20\nFamilyParty, 10, 40, 8000, 20, 25";

        [Range(1, 720, ErrorMessage = "Changes close must be 1 to 720 hours before booking.")]
        [Display(Name = "Changes close (hours before booking)")]
        public int ChangeCutoffHours { get; set; } = 2;

        [Range(1, 1440, ErrorMessage = "Deposit window must be 1 to 1440 minutes.")]
        [Display(Name = "Deposit window (minutes)")]
        public int DepositWindowMinutes { get; set; } = 15;

        [Range(0, 10, ErrorMessage = "Deposit retries must be 0 to 10.")]
        [Display(Name = "Deposit retries")]
        public int MaxDepositRetries { get; set; } = 2;

        public LocationBookingPolicy ToPolicy() =>
            LocationBookingPolicy.Create(
                MaxGuestsPerBooking,
                FamilyPartyMinGuests,
                MaxPartyGuests,
                PrivateDiningMinSeats,
                PrivateDiningMaxSeats,
                MaxCombinedTables,
                PrivateDiningMinimumFoodOrder,
                Helpers.BookingPolicyText.ParseTableSizes(TableSizes),
                Helpers.BookingPolicyText.ParseDepositRules(DepositRules),
                ChangeCutoffHours,
                DepositWindowMinutes,
                MaxDepositRetries);
    }
}
