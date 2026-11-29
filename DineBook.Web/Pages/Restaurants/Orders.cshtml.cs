using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Helpers;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Restaurants
{
    // One row of the orders table. The amounts come from the domain (Orders.BillFor, AmountSettled, BalanceDueFor).
    public sealed record OrderRow(
        Orders Order,
        decimal Total,
        decimal Settled,
        decimal Balance,
        string PaymentStatus,
        int ItemCount);

    // /{slug}/Orders: the signed-in customer's food orders at this restaurant, as a table
    public class OrdersModel : AppPageModel
    {
        private readonly ICustomerService _customers;
        private readonly IReservationService _reservations;

        public OrdersModel(ICustomerService customers, IReservationService reservations)
        {
            _customers = customers;
            _reservations = reservations;
        }

        // Restaurant web address from the URL
        [FromRoute]
        public string Slug { get; set; } = string.Empty;

        public Restaurant Restaurant { get; private set; }

        // Location used by the "Book a table" and "View menu" buttons when there are no orders yet
        public Location DefaultLocation { get; private set; }

        public IReadOnlyList<OrderRow> Rows { get; private set; } = Array.Empty<OrderRow>();

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            if (Restaurant is null || !Restaurant.IsActive)
                return NotFound();

            // Only customers of this restaurant have its orders. Everyone else signs in here first.
            if (!IsCustomerOf(Restaurant.Id))
                return RedirectToPage("/Restaurants/Login", new { slug = Slug, ReturnUrl = Request.Path.ToString() });

            DefaultLocation = Restaurant.ActiveLocations.FirstOrDefault(l => l.IsDefault)
                ?? Restaurant.ActiveLocations.FirstOrDefault();

            var orders = await _customers.GetRestaurantOrdersAsync(UserId, Restaurant.Id, ct);
            Rows = orders.Select(o => new OrderRow(
                    o,
                    o.BillFor(Restaurant).Total.Amount,
                    o.AmountSettled,
                    o.BalanceDueFor(Restaurant),
                    OrderPaymentStatus.Label(o),
                    o.Items.Sum(i => i.Quantity)))
                .ToList();

            return Page();
        }
    }
}
