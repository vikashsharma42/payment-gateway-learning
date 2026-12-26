using Microsoft.EntityFrameworkCore;
using System.Linq;
using DineBook.Infrastructure.Database;
using DineBook.Application.Paging;
using DineBook.Web.Models;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Exceptions;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Staff
{
    // Food orders for bookings at the staff member's current location
    [Authorize(Roles = "Staff,Manager")]
    public class OrdersModel : AppPageModel
    {
        private readonly IStaffWorkService _work;
        private readonly ApplicationDbContext _applicationDbContext;
        private readonly IFoodOrderService _orders;

        public OrdersModel(ApplicationDbContext applicationDbContext, IStaffWorkService work, IFoodOrderService orders)
        {
            _applicationDbContext = applicationDbContext;
            _work = work;
            _orders = orders;
        }

        public StaffWorkspace Workspace { get; private set; }

        // Page number and size from the query string. Action redirects keep them.
        [BindProperty(SupportsGet = true)]
        public PageQuery Query { get; set; } = new();

        public PagedResult<Orders> IncomingOrders { get; private set; }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            Workspace = await FindWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is not null)
            {
                var tableIds = _applicationDbContext.Tables.IgnoreQueryFilters().Where(t => t.LocationId == Workspace.Current.Id).Select(t => t.Id);
                IncomingOrders = await _applicationDbContext.Orders.AsNoTracking().IgnoreQueryFilters()
                    .Include(o => o.Reservation)
                    .ThenInclude(r => r.Table)
                    .Include(o => o.Items).ThenInclude(i => i.MenuItem).ThenInclude(m => m.MenuCategory)
                    .Where(o => o.RestaurantId == Workspace.Restaurant.Id && tableIds.Contains(o.Reservation.TableId))
                    .OrderByDescending(o => o.CreatedDateTime).ThenByDescending(o => o.Id)
                    .AsSplitQuery()
                    .ToPagedAsync(Query.Page, Query.PageSize, ct);
            }

            return Page();
        }

        public Task<IActionResult> OnPostServeAsync(long orderId, CancellationToken ct) =>
            ActAsync(orderId, restaurantId => _orders.MarkServedAsync(restaurantId, orderId, ct), "Order marked as served.", ct);

        public Task<IActionResult> OnPostCancelAsync(long orderId, CancellationToken ct) =>
            ActAsync(orderId, restaurantId => _orders.CancelOrderAsync(restaurantId, orderId, ct), "Order cancelled.", ct);

        // Checks the order is at this location, runs the action, then shows the result
        private async Task<IActionResult> ActAsync(long orderId, Func<long, Task> action, string success, CancellationToken ct)
        {
            var workspace = await FindWorkspaceAsync(_applicationDbContext, ct)
                ?? throw new DomainException("You are not assigned to a restaurant. Ask an admin to assign you.");

            await _work.EnsureOrderAtLocationAsync(workspace.Restaurant.Id, workspace.Current.Id, orderId, ct);
            await action(workspace.Restaurant.Id);
            ToastSuccess(success);

            return RedirectToPage(new { Query.Page, Query.PageSize });
        }
    }
}
