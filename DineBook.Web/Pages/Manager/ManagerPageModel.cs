using DineBook.Application.Services.Interface;
using DineBook.Domain.Exceptions;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Manager
{
    // Shared by the manager pages. The restaurant always comes from the signed-in account,
    // so a manager can only change the restaurant they are assigned to.
    [Authorize(Roles = "Manager")]
    public abstract class ManagerPageModel : AppPageModel
    {
        protected ManagerPageModel(IStaffLocationService staffLocations, IRestaurantAdminService admin)
        {
            StaffLocations = staffLocations;
            Admin = admin;
        }

        protected IStaffLocationService StaffLocations { get; }

        protected IRestaurantAdminService Admin { get; }

        // The manager's restaurant with its locations. Null when the account has no restaurant.
        public StaffWorkspace Workspace { get; protected set; }

        protected long? CookieLocationId() =>
            long.TryParse(Request.Cookies[DineBook.Web.Pages.Staff.DashboardModel.LocationCookie], out var id) ? id : null;

        protected async Task LoadWorkspaceAsync(long? locationId, CancellationToken ct) =>
            Workspace = await StaffLocations.GetWorkspaceAsync(CurrentUserId, locationId ?? CookieLocationId(), ct);

        // Route values kept when an action redirects back to the same page (the page number, for example)
        protected virtual object ReturnRoute => null;

        // A manager or staff member works at one location. A change that names a location must name that one.
        protected static void RequireAssignedLocation(StaffWorkspace ws, long locationId)
        {
            if (ws.Current.Id != locationId)
                throw new DomainException("You can only change the location you are assigned to.");
        }

        // A table can be changed only when it is at the location the manager is assigned to.
        protected static void RequireTableAtAssignedLocation(StaffWorkspace ws, long tableId)
        {
            if (!ws.Restaurant.Tables.Any(t => t.Id == tableId && t.LocationId == ws.Current.Id))
                throw new DomainException("You can only change tables at the location you are assigned to.");
        }

        // Runs one change for the manager's restaurant. A rule that fails becomes a toast, then the page reloads.
        protected async Task<IActionResult> RunAsync(Func<StaffWorkspace, Task> action, string success, CancellationToken ct)
        {
            try
            {
                var workspace = await StaffLocations.GetWorkspaceAsync(CurrentUserId, CookieLocationId(), ct)
                    ?? throw new DomainException("You are not assigned to a location. Ask an admin to assign you.");

                await action(workspace);
                ToastSuccess(success);
            }
            catch (DomainException ex)
            {
                ToastError(ex.Message);
            }

            return RedirectToPage(ReturnRoute);
        }
    }
}
