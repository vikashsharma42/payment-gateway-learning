using DineBook.Application.Services.Interface;
using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Extensions;
using Microsoft.EntityFrameworkCore;
using DineBook.Domain.Exceptions;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff
{
    // Shared by the manager pages. The restaurant always comes from the signed-in account,
    // so a manager can only change the restaurant they are assigned to.
    [Authorize(Roles = "Manager")]
    public abstract class ManagerPageModel : AppPageModel
    {
        // The manager's restaurant with its locations. Null when the account has no restaurant.
        public StaffWorkspace Workspace { get; protected set; }

        // The account's own location. Staff and managers work at one location, so no location is passed.
        protected async Task LoadWorkspaceAsync(IStaffLocationService staffLocations, CancellationToken ct) =>
            Workspace = await staffLocations.GetWorkspaceAsync(CurrentUserId, null, ct);

        // The location on the sign-in claim. Every save uses this id as the foreign key, never a value the browser sent.
        protected long SignedInLocationId() =>
            CurrentUser.LocationId(User) ?? throw new DomainException("You are not assigned to a location. Ask an admin to assign you.");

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
        protected async Task<IActionResult> RunAsync(IStaffLocationService staffLocations, Func<StaffWorkspace, Task> action, string success, CancellationToken ct)
        {
            try
            {
                var workspace = await staffLocations.GetWorkspaceAsync(CurrentUserId, null, ct)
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

        // Runs one change that a page script calls with fetch. It answers with JSON, not a redirect,
        // so a rule that fails (DomainException) is shown in the popup or on the page. Used by the Tables pages.
        protected async Task<IActionResult> RunJsonAsync(IStaffLocationService staffLocations, Func<StaffWorkspace, Task> action, string success, CancellationToken ct)
        {
            try
            {
                var workspace = await staffLocations.GetWorkspaceAsync(CurrentUserId, null, ct)
                    ?? throw new DomainException("You are not assigned to a location. Ask an admin to assign you.");

                await action(workspace);
                return new JsonResult(new { ok = true, message = success });
            }
            catch (DomainException ex)
            {
                return new JsonResult(new { ok = false, message = ex.Message }) { StatusCode = 400 };
            }
        }

        // Phoenix's server-side steps for one DataTables request: sort, search, count, page.
        // The page builds the query from its own DbContext; this only applies the DataTables request to it.
        protected static async Task<DataTablesResponse> DataTablesPageAsync(IQueryable<dynamic> rows, IDataTablesRequest request, string searchableProperties, CancellationToken ct)
        {
            var totalRecords = await rows.CountAsync(ct);

            var query = rows.ApplySorting(request).ApplySearch(request, searchableProperties);
            var totalRecordsFiltered = await query.CountAsync(ct);

            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);
            return new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, pageRecords);
        }

        // The first field error of a popup form, as JSON, for the same script.
        protected JsonResult InvalidFormResult()
        {
            var message = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault()
                ?? "Check the form and try again.";
            return new JsonResult(new { ok = false, message }) { StatusCode = 400 };
        }
    }
}
