using DineBook.Application.Paging;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Dtos;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.RateLimiting;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin.Users
{
    [EnableRateLimiting("emailcheck")]
    public class IndexModel : AppPageModel
    {
        private readonly IRegistrationService _registration;
        private readonly IReservationService _reservations;

        public IndexModel(IRegistrationService registration, IReservationService reservations)
        {
            _registration = registration;
            _reservations = reservations;
        }

        // Search by email, name or phone (?Search=...)
        public UserSearchQuery Query { get; private set; } = new();

        public PagedResult<ApplicationUser> Users { get; private set; }

        // Restaurants to choose from, and their names for the list
        public IReadOnlyList<Restaurant> Restaurants { get; private set; } = new List<Restaurant>();

        public IEnumerable<SelectListItem> RestaurantOptions =>
            Restaurants.Select(r => new SelectListItem(r.Name, r.Id.ToString(CultureInfo.InvariantCulture)));

        public string RestaurantNameFor(ApplicationUser user) =>
            user.RestaurantId is null
                ? string.Empty
                : Restaurants.FirstOrDefault(r => r.Id == user.RestaurantId)?.Name ?? "(removed)";

        [BindProperty]
        public StaffUserCreateDto Input { get; set; } = new();

        // Set when the create popup has to be shown again with its errors
        public bool ShowCreateModal { get; private set; }

        public IEnumerable<SelectListItem> RoleOptions { get; } =
            new[] { UserRole.Staff, UserRole.Manager, UserRole.Admin }
                .Select(r => new SelectListItem(r.ToString(), r.ToString()));

        public async Task OnGetAsync([FromQuery] UserSearchQuery query, CancellationToken ct)
        {
            Query = query;
            await LoadAsync(ct);
        }

        // Live check while typing in the popup (GET, same as the sign-up page)
        public async Task<JsonResult> OnGetIsEmailAvailableAsync(string email, long? restaurantId, CancellationToken ct)
        {
            HttpContext.Response.Headers["Cache-Control"] = "no-store";
            return new JsonResult(new { available = await _registration.IsEmailAvailableAsync(email, restaurantId, ct) });
        }

        // Live suggestions for the search box (GET, JSON). One page at a time, so a large user list is never sent whole.
        // Terms under two characters match almost everyone, so they are not searched.
        public async Task<JsonResult> OnGetSearchAsync(string term, int page, int pageSize, CancellationToken ct)
        {
            HttpContext.Response.Headers["Cache-Control"] = "no-store";

            var search = (term ?? string.Empty).Trim();
            if (search.Length < 2)
            {
                return new JsonResult(new { items = Array.Empty<object>(), page = 1, totalPages = 1, hasNext = false });
            }

            var result = await _registration.GetUsersAsync(search, Math.Max(page, 1), Math.Clamp(pageSize, 1, 20), ct);
            var items = result.Items.Select(u => new
            {
                id = u.Id,
                name = u.FullName,
                email = u.Email,
                role = u.Role.ToString()
            });

            return new JsonResult(new { items, page = result.Page, totalPages = result.TotalPages, hasNext = result.HasNext });
        }

        // Turns an account on or off. An admin cannot switch off the account they are signed in with.
        public async Task<IActionResult> OnPostSetActiveAsync([FromQuery] UserSearchQuery query, long userId, bool active, CancellationToken ct)
        {
            Query = query;

            if (!active && userId == CurrentUserId)
                throw new DomainException("You cannot turn off the account you are signed in with.");

            await _registration.SetUserActiveAsync(userId, active, ct);

            ToastSuccess(active ? "The account is on again." : "The account is off. Its open sessions end at their next request.");
            return RedirectToPage(new { Search = Query.Search, Page = Query.Page, PageSize = Query.PageSize });
        }

        public async Task<IActionResult> OnPostCreateAsync([FromQuery] UserSearchQuery query, CancellationToken ct)
        {
            // Keep the search and page the admin was on, for the redirect and the redisplay
            Query = query;

            if (!ModelState.IsValid)
            {
                await LoadAsync(ct);
                ShowCreateModal = true;
                return Page();
            }

            try
            {
                await _registration.CreateStaffUserAsync(new StaffUserRequest(
                    Input.FirstName, Input.LastName, Input.Email, Input.Password, Input.Role, Input.RestaurantId), ct);

                ToastSuccess($"{Input.FirstName} {Input.LastName} was added as {Input.Role}.");
                return RedirectToPage(new { Search = Query.Search, Page = Query.Page, PageSize = Query.PageSize });
            }
            catch (DomainException ex)
            {
                // Shown inside the popup, which is opened again with the error
                ModelState.AddModelError(string.Empty, ex.Message);
                await LoadAsync(ct);
                ShowCreateModal = true;
                return Page();
            }
        }

        private async Task LoadAsync(CancellationToken ct)
        {
            Users = await _registration.GetUsersAsync(Query.Search, Query.Page, Query.PageSize, ct);
            Restaurants = await _reservations.GetRestaurantsAsync(ct);
        }
    }
}
