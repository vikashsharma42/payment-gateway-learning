using DineBook.Application.Services.Interface;
using DineBook.Domain.Exceptions;
using DineBook.Domain.ValueObjects;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Web.Admin.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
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

        // The address lists are filled by the page script. The server keeps a value it already has after a failed post.
        public SelectList StateOptions => PostedOption(Input.State, "Select a state");

        public SelectList CityOptions => PostedOption(Input.City, "Select a state first");

        private static SelectList PostedOption(string value, string placeholder)
        {
            List<SelectListItem> items = new() { new SelectListItem(placeholder, string.Empty) };
            if (!string.IsNullOrEmpty(value))
                items.Add(new SelectListItem(value, value));
            return new SelectList(items, "Value", "Text", string.IsNullOrEmpty(value) ? null : value);
        }

        // The wizard's fields. They are the same names the view binds to, so the layout is unchanged.
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Form model nested in its page, as in the other pages.")]
        // The step (1 to 4) that holds the first field with an error. The wizard reopens on it after a failed post.
        private static readonly (string Prefix, int Step)[] StepOfField =
        {
            ("Input.LocationName", 2), ("Input.LocationPhone", 2), ("Input.LocationEmail", 2), ("Input.Street", 2),
            ("Input.State", 2), ("Input.City", 2), ("Input.Country", 2), ("Input.ZipCode", 2),
            ("Input.Settings", 3),
            ("Input.Tables", 4),
        };

        public int ErrorStep
        {
            get
            {
                var step = int.MaxValue;
                foreach (var entry in ModelState)
                {
                    if (entry.Value.Errors.Count == 0) continue;
                    var owner = 1;
                    foreach (var field in StepOfField)
                    {
                        if (entry.Key.StartsWith(field.Prefix, StringComparison.Ordinal)) { owner = field.Step; break; }
                    }
                    step = Math.Min(step, owner);
                }
                return step == int.MaxValue ? 1 : step;
            }
        }

        public class InputModal : RestaurantCreateDto
        {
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
            if (!ModelState.IsValid)
                return Page();

            // Stored with the dial code, for example +919876543210
            var phone = Input.Phone;
            var locationPhone = Input.LocationPhone;
            if (!ModelState.IsValid)
                return Page();

            // Rows with no label are blank rows left in the repeater; they are skipped.
            var tables = Input.Tables
                .Where(row => !string.IsNullOrWhiteSpace(row.Label))
                .Select(row => new NewTableRequest(row.Label.Trim(), row.Seats, row.IsPrivate))
                .ToList();
            if (tables.Count == 0)
            {
                ModelState.AddModelError("Input.Tables", "Add at least one table.");
                return Page();
            }

            try
            {
                var restaurant = await _admin.CreateRestaurantAsync(new CreateRestaurantRequest(
                    Input.Name, Input.OpensAt, Input.ClosesAt, Input.LocationName, Input.Street, Input.City,
                    Input.State, Input.Country, Input.ZipCode, phone, Input.Email, Input.LocationEmail,
                    Input.OwnerName, Input.TaxType,
                    TaxPercent: Input.TaxPercent,
                    SystemAccessFee: Input.SystemAccessFee,
                    LocationPolicy: Input.Settings.ToPolicy(),
                    Description: Input.Description,
                    LocationPhone: locationPhone,
                    IsOpen: Input.IsOpen,
                    Tables: tables,
                    Cuisines: Input.Cuisines,
                    Amenities: Input.Amenities,
                    PaymentAccount: new PaymentAccountRequest(Environment: null,
                        Input.CashfreeSandboxAppId, Input.CashfreeSandboxSecretKey,
                        Input.CashfreeProductionAppId, Input.CashfreeProductionSecretKey)), ct);

                ToastSuccess("Restaurant created. Next, add its tables.");
                return RedirectToPage("/Admin/Restaurants/Index");
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
                return Page();
            }
        }

    }
}
