using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Web.Admin.Models;
using DineBook.Web.Admin.Validation;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants
{
    public class AddModel : AppPageModel
    {
        private readonly IRestaurantAdminService _admin;

        public AddModel(IRestaurantAdminService admin)
        {
            _admin = admin;
        }

        [BindProperty]
        public InputModal Input { get; set; } = new();

        public class InputModal
        {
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
            [StringLength(20)]
            [Display(Name = "Phone")]
            [PhoneNumber]
            public string Phone { get; set; }

            [Required(ErrorMessage = "Restaurant email is required."), Display(Name = "Email")]
            [EmailAddress(ErrorMessage = "Enter a valid email.")]
            [StringLength(254)]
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

            public IList<Cuisine> Cuisines { get; set; } = [];

            public IList<Amenity> Amenities { get; set; } = [];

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

            // One entry per location (repeater rows). Each holds its address, booking settings and tables.
            public IList<LocationDto> Locations { get; set; } = [];
        }

        public void OnGet()
        {
            // First visit: one blank location with three tables. A posted page keeps what was entered.
            if (Input.Locations.Count > 0)
            {
                return;
            }

            Input.Locations.Add(new LocationDto
            {
                Tables =
                [
                    new RestaurantTableRow { Label = "T1", Seats = 2 },
                    new RestaurantTableRow { Label = "T2", Seats = 4 },
                    new RestaurantTableRow { Label = "T3", Seats = 6 },
                ],
            });
        }

        // Remote check for the Name field (PageRemote). Returns true when the name is free.
        [SkipValidation]
        public async Task<JsonResult> OnPostIsRestaurantNameAvailableAsync(CancellationToken ct)
        {
            var available = await _admin.IsRestaurantNameAvailableAsync(Input.Name, null, ct);
            return new JsonResult(available);
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (Input.Locations.Count == 0)
                ModelState.AddModelError("Input.Locations", "Add at least one location.");
            if (!ModelState.IsValid)
                return Page();

            var locations = Input.Locations.Select(location => new NewLocationRequest(
                location.LocationName, location.LocationPhone, location.LocationEmail,
                location.Street, location.City, location.State, location.Country, location.ZipCode,
                location.Settings.ToPolicy(),
                (location.Tables ?? new List<RestaurantTableRow>())
                    .Select(table => new NewTableRequest(table.Label, table.Seats, table.IsPrivate))
                    .ToArray()))
                .ToArray();

            await _admin.CreateRestaurantAsync(new CreateRestaurantRequest(
                Input.Name, Input.OpensAt, Input.ClosesAt, Input.OwnerName, Input.TaxType,
                Input.Phone, Input.Email, locations,
                TaxPercent: Input.TaxPercent,
                SystemAccessFee: Input.SystemAccessFee,
                Description: Input.Description,
                IsOpen: Input.IsOpen,
                Cuisines: Input.Cuisines,
                Amenities: Input.Amenities,
                PaymentAccount: new PaymentAccountRequest(Environment: null,
                    Input.CashfreeSandboxAppId, Input.CashfreeSandboxSecretKey,
                    Input.CashfreeProductionAppId, Input.CashfreeProductionSecretKey)), ct);

            ToastSuccess($"Restaurant created with {locations.Length} location(s).");
            return RedirectToPage("/Admin/Restaurants/Index");
        }
    }
}
