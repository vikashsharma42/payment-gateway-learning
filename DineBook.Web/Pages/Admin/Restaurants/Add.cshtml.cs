using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Domain.ValueObjects;
using DineBook.Web.Infrastructure;
using DineBook.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin.Restaurants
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

        // The wizard's fields. They are the same names the view binds to, so the layout is unchanged.
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Form model nested in its page, as in the other pages.")]
        public class InputModal : RestaurantCreateDto
        {
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return Page();

            // Stored with the dial code, for example +919876543210
            var phone = ResolvePhone(Input.PhoneCountry, Input.Phone, "Input.Phone");
            var locationPhone = ResolvePhone(Input.LocationPhoneCountry, Input.LocationPhone, "Input.LocationPhone");
            if (!ModelState.IsValid)
                return Page();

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
                    Tables: Helpers.BookingPolicyText.ParseTables(Input.TablesText),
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

        // A wrong number is shown under its own field, so the wizard opens that step
        private string ResolvePhone(Country country, string typed, string field)
        {
            try
            {
                return "+" + PhoneNumbers.Resolve(country, typed);
            }
            catch (DomainException ex)
            {
                ModelState.AddModelError(field, ex.Message);
                return null;
            }
        }
    }
}
