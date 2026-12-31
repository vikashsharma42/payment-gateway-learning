using DineBook.Infrastructure.Database;
using DineBook.Application.Services.Interface;
using System.Linq;
using System.Text.Json;
using DineBook.Domain.Exceptions;
using DineBook.Domain.Helpers;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Staff.Settings
{
    // Booking settings page for one location. A successful save redirects to Booking settings.
    public class BookingSettingsEditModel : ManagerPageModel
    {
        private readonly IRestaurantAdminService _admin;
        private readonly ApplicationDbContext _applicationDbContext;

        public BookingSettingsEditModel(ApplicationDbContext applicationDbContext, IRestaurantAdminService admin)
        {
            _applicationDbContext = applicationDbContext;
            _admin = admin;
        }

        // The booking settings of the current location. Null until the manager saves them.
        public LocationBookingPolicy CurrentPolicy { get; private set; }

        // The deposit rules and table sizes as JSON. The page script builds the editable rows from them.
        public string DepositRulesJson => CurrentPolicy is null ? "[]" : JsonSerializer.Serialize(CurrentPolicy.DepositRules.Select(r => new
        {
            kind = r.Kind.ToString(),
            from = r.MinGuests,
            to = r.MaxGuests,
            @base = r.BaseAmount,
            advance = r.AdvancePercent,
            cancel = r.CancellationPercent
        }));

        public string TableSizesJson => CurrentPolicy is null ? "[]" : JsonSerializer.Serialize(CurrentPolicy.TableSizes.Select(s => new
        {
            seats = s.Seats,
            minimum = s.MinimumFoodOrder
        }));

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            await LoadWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is not null)
                CurrentPolicy = Workspace.Current.TryGetBookingPolicy();

            return Page();
        }

        // The location's own limits and table sizes. Nothing here is shared with other locations.
        // A rule that fails is shown by DomainErrorPageFilter as a toast, and the form reloads.
        public async Task<IActionResult> OnPostSettingsAsync(
            string slug,
            string locationSlug,
            int maxGuestsPerBooking,
            int familyPartyMinGuests,
            int maxPartyGuests,
            int privateDiningMinSeats,
            int privateDiningMaxSeats,
            int maxCombinedTables,
            decimal privateDiningMinimumFoodOrder,
            string sizes,
            string depositRules,
            int changeCutoffHours,
            int depositWindowMinutes,
            int maxDepositRetries,
            CancellationToken ct)
        {
            var locationId = SignedInLocationId();
            var workspace = await FindWorkspaceAsync(_applicationDbContext, ct)
                ?? throw new DomainException("You are not assigned to a location. Ask an admin to assign you.");
            RequireAssignedLocation(workspace, locationId);

            try
            {
                await _admin.SetLocationBookingPolicyAsync(
                    workspace.Restaurant.Id,
                    locationId,
                    LocationBookingPolicy.Create(
                        maxGuestsPerBooking,
                        familyPartyMinGuests,
                        maxPartyGuests,
                        privateDiningMinSeats,
                        privateDiningMaxSeats,
                        maxCombinedTables,
                        privateDiningMinimumFoodOrder,
                        DineBook.Web.Admin.Helpers.BookingPolicyText.ParseTableSizes(sizes),
                        DineBook.Web.Admin.Helpers.BookingPolicyText.ParseDepositRules(depositRules),
                        changeCutoffHours,
                        depositWindowMinutes,
                        maxDepositRetries),
                    ct);
            }
            catch (DomainException ex)
            {
                // Show the rule on the form. The saved values are reloaded from the database.
                ModelState.AddModelError(string.Empty, ex.Message);
                await LoadWorkspaceAsync(_applicationDbContext, ct);
                if (Workspace is not null)
                    CurrentPolicy = Workspace.Current.TryGetBookingPolicy();
                return Page();
            }

            // Shown as a toast on the Settings page after the redirect
            TempData["SettingsSaved"] = "Booking settings Successfully Saved!";

            return RedirectToPage("/Staff/Settings/Index", new { slug, locationSlug });
        }
    }
}
