using DineBook.Application.Services.Interface;
using DineBook.Infrastructure.Database;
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
        protected async Task LoadWorkspaceAsync(ApplicationDbContext db, CancellationToken ct) =>
            Workspace = await FindWorkspaceAsync(db, ct);

        // The location on the sign-in claim. Every save uses this id as the foreign key, never a value the browser sent.
        protected long SignedInLocationId() =>
            CurrentUser.LocationId(User) ?? throw new DomainException("You are not assigned to a location. Ask an admin to assign you.");

        // Route values kept when an action redirects back to the same page (the page number, for example)
        protected virtual object ReturnRoute => null;

        // A manager or staff member works at one location. A change that names a location must name that one.
        // The signed-in account's workspace, for a save. A business rule is thrown when the account has no
        // assigned location, or when the location on its sign-in claim is not the one it works at.
        protected async Task<StaffWorkspace> AssignedWorkspaceAsync(ApplicationDbContext db, CancellationToken ct)
        {
            await LoadWorkspaceAsync(db, ct);
            if (Workspace is null)
                throw new DomainException("You are not assigned to a location. Ask an admin to assign you.");

            RequireAssignedLocation(Workspace, SignedInLocationId());
            return Workspace;
        }

        // A form that fails validation, in the same shape a business rule uses (icon, title, text)
        protected JsonResult InvalidFormResult()
        {
            var text = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault()
                ?? "Check the form and try again.";
            return new JsonResult(new { icon = "error", title = "Check the form", text }) { StatusCode = 400 };
        }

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
    }
}
