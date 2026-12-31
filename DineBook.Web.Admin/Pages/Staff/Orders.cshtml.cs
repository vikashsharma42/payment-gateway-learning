using DineBook.Application.Services.Interface;
using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Extensions;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Staff
{
    // Food orders for bookings at the staff member's current location. Rows load from IndexData into DataTables.
    // Serve and Cancel are called by the page script and answer with Ok().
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

        // Order counts for the summary cards, for this location
        public IReadOnlyDictionary<OrderStatus, int> Counts { get; private set; } = new Dictionary<OrderStatus, int>();

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            Workspace = await FindWorkspaceAsync(_applicationDbContext, ct);
            if (Workspace is not null)
            {
                var grouped = await OrdersAtLocation(Workspace)
                    .GroupBy(o => o.Status)
                    .Select(g => new { Status = g.Key, Count = g.Count() })
                    .ToListAsync(ct);
                Counts = grouped.ToDictionary(g => g.Status, g => g.Count);
            }

            return Page();
        }

        // Server-side DataTables: the query is built here from the DbContext.
        public async Task<IActionResult> OnPostIndexDataAsync(IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
                throw new DomainException("The list request is missing.");

            var workspace = await FindWorkspaceAsync(_applicationDbContext, ct);
            if (workspace is null)
                return new DataTablesJsonResult(new DataTablesResponse(request.Draw, 0, 0, Array.Empty<object>()), true);

            IQueryable<dynamic> query = OrdersAtLocation(workspace)
                .Select(o => new
                {
                    id = o.Id,
                    orderNo = o.OrderNo,
                    table = o.Reservation.Table.Label,
                    guest = o.Reservation.Customer.FirstName + " " + o.Reservation.Customer.LastName,
                    items = o.Items.Select(i => new { quantity = i.Quantity, name = i.MenuItem.Name }),
                    status = o.Status,
                    paid = o.IsPaid
                });

            var totalRecords = await query.CountAsync(ct);
            query = query.ApplySorting(request).ApplySearch(request, "orderNo,table,guest");
            var totalRecordsFiltered = await query.CountAsync(ct);
            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, pageRecords), true);
        }

        public Task<IActionResult> OnPostServeAsync(long orderId, CancellationToken ct) =>
            ActAsync(orderId, restaurantId => _orders.MarkServedAsync(restaurantId, orderId, ct), ct);

        public Task<IActionResult> OnPostCancelAsync(long orderId, CancellationToken ct) =>
            ActAsync(orderId, restaurantId => _orders.CancelOrderAsync(restaurantId, orderId, ct), ct);

        // Orders whose table is at this location
        private IQueryable<Orders> OrdersAtLocation(StaffWorkspace workspace)
        {
            var tableIds = _applicationDbContext.Tables.IgnoreQueryFilters()
                .Where(t => t.LocationId == workspace.Current.Id).Select(t => t.Id);
            return _applicationDbContext.Orders.AsNoTracking().IgnoreQueryFilters()
                .Where(o => o.RestaurantId == workspace.Restaurant.Id && tableIds.Contains(o.Reservation.TableId));
        }

        // Checks the order is at this location, runs the action, then answers Ok() for the page script
        private async Task<IActionResult> ActAsync(long orderId, Func<long, Task> action, CancellationToken ct)
        {
            var workspace = await FindWorkspaceAsync(_applicationDbContext, ct)
                ?? throw new DomainException("You are not assigned to a restaurant. Ask an admin to assign you.");

            await _work.EnsureOrderAtLocationAsync(workspace.Restaurant.Id, workspace.Current.Id, orderId, ct);
            await action(workspace.Restaurant.Id);
            return Ok();
        }
    }
}
