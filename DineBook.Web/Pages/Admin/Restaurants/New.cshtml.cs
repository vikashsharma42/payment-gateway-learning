using DineBook.Application.Services.Interface;
using DineBook.Domain.Exceptions;
using DineBook.Web.Dtos;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin.Restaurants
{
    public class NewModel : AppPageModel
    {
        private readonly IRestaurantAdminService _admin;

        public NewModel(IRestaurantAdminService admin)
        {
            _admin = admin;
        }

        [BindProperty]
        public RestaurantCreateDto Input { get; set; } = new();

        public Task OnGetAsync(CancellationToken ct) => Task.CompletedTask;

        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return Page();

            try
            {
                var restaurant = await _admin.CreateRestaurantAsync(new CreateRestaurantRequest(
                    Input.Name, Input.OpensAt, Input.ClosesAt, Input.LocationName, Input.Street, Input.City,
                    Input.State, Input.Country, Input.ZipCode, Phone: Input.Phone, Email: Input.Email, LocationEmail: Input.LocationEmail,
                    LocationPolicy: Input.Settings.ToPolicy(),
                    OwnerName: Input.OwnerName, Description: Input.Description,
                    TaxPercent: Input.TaxPercent, SystemAccessFee: Input.SystemAccessFee,
                    LocationPhone: Input.LocationPhone,
                    Slug: Input.Slug, LocationSlug: Input.LocationSlug,
                    TaxType: Input.TaxType, IsOpen: Input.IsOpen,
                    Tables: DineBook.Web.Helpers.BookingPolicyText.ParseTables(Input.TablesText),
                    Menu: DineBook.Web.Helpers.BookingPolicyText.ParseMenu(Input.MenuText)), ct);

                ToastSuccess("Restaurant created. Now add its tables and menu.");
                return RedirectToPage("/Admin/Restaurants/Manage", new { id = restaurant.Id });
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
                return Page();
            }
        }
    }
}
