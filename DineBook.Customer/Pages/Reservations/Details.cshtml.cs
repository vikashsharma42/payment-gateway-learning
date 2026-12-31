using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Admin.Models;
using DineBook.Web.Admin.Helpers;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace DineBook.Web.Admin.Pages.Reservations
{
    // One booking, for the account that owns it: details, change, cancel, pre-order and pay.
    // The signed-in account is the proof, so no phone number is asked again.
    [EnableRateLimiting("checkout")]
    public class DetailsModel : AppPageModel
    {
        private readonly IReservationService _reservations;
        private readonly IMenuService _menu;
        private readonly IFoodOrderService _orders;
        private readonly IPaymentService _payments;

        public DetailsModel(
            IReservationService reservations,
            IMenuService menu,
            IFoodOrderService orders,
            IPaymentService payments)
        {
            _reservations = reservations;
            _menu = menu;
            _orders = orders;
            _payments = payments;
        }

        // The restaurant's web address. A booking opens only under its own restaurant.
        [BindProperty(SupportsGet = true)]
        public string Slug { get; set; } = string.Empty;

        [BindProperty(SupportsGet = true)]
        public string Code { get; set; } = string.Empty;

        // The location in the address. The booking's own location is the one that counts (see OnGetAsync).
        [BindProperty(SupportsGet = true)]
        public string LocationSlug { get; set; } = string.Empty;

        // The edit form: party size and special requests
        [BindProperty]
        public BookingChangeDto Change { get; set; } = new();

        public Restaurant Restaurant { get; private set; }

        public Reservation Reservation { get; private set; }

        // Customers can change or cancel until the cutoff before the start time
        public bool CanChange => Reservation is not null && Reservation.CanCustomerChange(_reservations.LocalNow());

        // Guests can pay once the booking is not cancelled or missed
        public bool CanPay => Reservation is not null
            && Reservation.Status != ReservationStatus.Cancelled
            && Reservation.Status != ReservationStatus.NoShow;

        // Unpaid food orders of this booking
        public IReadOnlyList<Orders> PayableOrders { get; private set; } = Array.Empty<Orders>();

        public IReadOnlyList<MenuItem> Menu { get; private set; } = Array.Empty<MenuItem>();

        public bool CanOrderFood { get; private set; }

        // The booking deposit of this booking, fixed when it was made, shown as a deduction from the food bill
        public decimal BookingAdvance { get; private set; }

        // The least food per food order for this booking, fixed from its tables when it was made
        public decimal FoodMinimum { get; private set; }

        // True when the deposit is still to be paid for this booking
        public bool NeedsDeposit { get; private set; }

        // True when this cancelled booking still has a deposit refund to send or confirm
        public bool RefundDue { get; private set; }

        // The consolidated bill, amounts due after the booking advance
        public ReservationBill OrderBill { get; private set; }

        public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        {
            // Cashfree returns here after a deposit paid from the Book page. My dining's return handler confirms
            // the payment with Cashfree, then comes back to this booking without the order_id.
            var orderId = Request.Query["order_id"].ToString();
            if (!string.IsNullOrWhiteSpace(orderId))
                return RedirectToPage("/Customer/Reservations", new { order_id = orderId });

            var denied = await LoadAsync(ct);
            if (denied is not null)
                return denied;

            // The booking's own location decides its address: a wrong location in the URL is corrected
            var bookingLocation = Reservation.Table?.Location?.Slug ?? string.Empty;
            if (!string.IsNullOrEmpty(bookingLocation)
                && !string.Equals(bookingLocation, LocationSlug, StringComparison.OrdinalIgnoreCase))
                return RedirectToPage(new { slug = Slug, locationSlug = bookingLocation, code = Code });

            // Viewing never calls the gateway. If a cancelled booking's refund has not gone through, the page
            // offers a "Retry refund" button (OnPostRetryRefundAsync).
            RefundDue = await _payments.IsDepositRefundDueAsync(Code, ct);

            // The edit form starts with the current values
            Change.Guests = Reservation.Guests;
            Change.SpecialRequests = Reservation.SpecialRequests;

            return Page();
        }

        // Changes the party size or special requests. Shows the form again with the messages when the input is invalid.
        public async Task<IActionResult> OnPostUpdateAsync(CancellationToken ct)
        {
            var denied = await LoadAsync(ct);
            if (denied is not null)
                return denied;

            if (!ModelState.IsValid)
                return Page();

            await _reservations.UpdateOwnBookingAsync(CurrentUserId, Code, Change.Guests, Change.SpecialRequests ?? string.Empty, ct);
            ToastSuccess("Your booking has been updated.");

            return RedirectToPage(new { slug = Slug, locationSlug = LocationSlug, code = Code });
        }

        // Sends or confirms the deposit refund of a cancelled booking. The refund id is reused, so repeating it is safe.
        public async Task<IActionResult> OnPostRetryRefundAsync(CancellationToken ct)
        {
            var denied = await LoadAsync(ct);
            if (denied is not null)
                return denied;

            try
            {
                var refund = await _payments.RefundCancelledBookingAsync(Code, ct);
                if (refund > 0m)
                    ToastSuccess($"{Money.Inr(refund)} will be refunded to your original payment method.");
                else
                    ToastWarning("The refund is still being processed. Check again later.");
            }
            catch (Exception ex) when (ex is DomainException or System.Net.Http.HttpRequestException or InvalidOperationException)
            {
                ToastError("We could not send your refund. Try again shortly.");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                ToastError("We could not send your refund. Try again shortly.");
            }

            return RedirectToPage(new { slug = Slug, locationSlug = LocationSlug, code = Code });
        }

        public async Task<IActionResult> OnPostCancelAsync(CancellationToken ct)
        {
            var denied = await LoadAsync(ct);
            if (denied is not null)
                return denied;

            await _reservations.CancelOwnBookingAsync(CurrentUserId, Code, ct);

            // The deposit, less the cancellation fee, goes back to the customer
            var refund = await _payments.RefundCancelledBookingAsync(Code, ct);
            ToastSuccess(refund > 0
                ? $"Your booking has been cancelled. {Money.Inr(refund)} will be refunded."
                : "Your booking has been cancelled.");

            return RedirectToPage(new { slug = Slug, locationSlug = LocationSlug, code = Code });
        }

        // The quantities of the last order attempt, shown again when the order is rejected
        public Dictionary<long, int> OrderQuantities { get; private set; } = new();

        // The quantity shown for one dish in the order form
        public int QuantityFor(long menuItemId) => OrderQuantities.TryGetValue(menuItemId, out var quantity) ? quantity : 0;

        // Reads one quantity per menu item from the form (named qty_{id}) and places them as one order.
        // A rejected order shows the message above the order button, with the quantities kept.
        public async Task<IActionResult> OnPostOrderAsync(CancellationToken ct)
        {
            var denied = await LoadAsync(ct);
            if (denied is not null)
                return denied;

            if (!CanOrderFood)
            {
                if (WantsJson)
                    return JsonError("You can order food while your booking is active.");

                ToastError("You can order food while your booking is active.");
                return RedirectToPage(new { slug = Slug, locationSlug = LocationSlug, code = Code });
            }

            // A blank or 0 quantity means the dish was not chosen. Anything else must be a whole number from 1 to the max.
            var selections = new List<OrderItemRequest>();
            var invalid = false;
            foreach (var item in Menu)
            {
                var raw = Request.Form["qty_" + item.Id].ToString().Trim();
                if (raw.Length == 0)
                    continue;

                if (!int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var quantity))
                {
                    AddQuantityError(item.Name);
                    invalid = true;
                    continue;
                }

                if (quantity == 0)
                    continue;

                if (quantity < 1 || quantity > OrderItem.MaxQuantityPerItem)
                {
                    AddQuantityError(item.Name);
                    invalid = true;
                    continue;
                }

                OrderQuantities[item.Id] = quantity;
                selections.Add(new OrderItemRequest(item.Id, quantity));
            }

            if (invalid)
                return WantsJson ? JsonError(ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage) : Page();

            try
            {
                var order = await _orders.PlaceOrderAsync(CurrentUserId, Code, selections, ct);
                // _PayDepositScript: start this order's payment and open Cashfree from this page. The checkout page is
                // only the fallback when the payment cannot start.
                if (WantsJson)
                {
                    var route = new { slug = Slug, locationSlug = Reservation.Table?.Location?.Slug ?? string.Empty, id = order.PublicId };
                    return new JsonResult(new { next = Url.Page("/Checkout", "Start", route), fallback = Url.Page("/Checkout", route) });
                }

                // Without the script: the checkout page starts the gateway payment itself (autopay)
                return RedirectToPage("/Checkout", new
                {
                    slug = Slug,
                    locationSlug = Reservation.Table?.Location?.Slug ?? string.Empty,
                    id = order.PublicId,
                    autopay = 1
                });
            }
            catch (DomainException ex)
            {
                // Shown on this page with the quantities kept, so the customer can correct the order
                if (WantsJson)
                    return JsonError(ex.Message);

                ModelState.AddModelError(string.Empty, ex.Message);
                return Page();
            }
        }

        private bool WantsJson => Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);

        private static JsonResult JsonError(string message) =>
            new(new { error = message }) { StatusCode = StatusCodes.Status422UnprocessableEntity };

        private void AddQuantityError(string itemName) =>
            ModelState.AddModelError(string.Empty, $"Quantity for {itemName} must be between 1 and {OrderItem.MaxQuantityPerItem}.");

        // Loads the restaurant and this account's booking. Returns null when the page can be used,
        // otherwise the response to send: sign-in for a visitor, not found for an unknown or someone else's booking.
        private async Task<IActionResult> LoadAsync(CancellationToken ct)
        {
            Restaurant = await _reservations.GetRestaurantBySlugAsync(Slug, ct);
            if (Restaurant is null || !Restaurant.IsActive)
                return NotFoundWithToast(RestaurantNotFoundMessage);

            // Only customers of this restaurant can open a booking
            if (!IsCustomerOf(Restaurant.Id))
                return RedirectToPage("/Restaurants/LocationLogin", new { slug = Slug, locationSlug = LocationSlug, ReturnUrl = Request.Path.ToString() });

            // The account must own the booking. Another account's booking looks the same as a missing one.
            Reservation = await _reservations.FindOwnBookingAsync(CurrentUserId, Code, ct);
            if (Reservation is null || Reservation.RestaurantId != Restaurant.Id)
                return NotFound();

            // The deposit was fixed on this booking when it was made
            BookingAdvance = Reservation.DepositAmount;
            FoodMinimum = Reservation.FoodOrderMinimum;

            NeedsDeposit = CanPay && BookingAdvance > 0m
                && await _payments.DepositHeldAsync(Reservation.Id, ct) == 0m;

            // The menu is the booking's own location's. A booking without a readable table (removed or not yet assigned)
            // has no location here, so food is not offered until the booking stores its location (planned schema change).
            CanOrderFood = Reservation.AcceptsFoodOrders(_reservations.LocalNow()) && Reservation.Table is not null;
            if (CanOrderFood)
                Menu = await _menu.GetAvailableItemsAsync(Reservation.RestaurantId, Reservation.Table.LocationId, ct);

            PayableOrders = await LoadPayableOrdersAsync(ct);
            // Also needed for the cart, which shows how much of the deposit is still unused
            if (PayableOrders.Count > 0 || (CanOrderFood && BookingAdvance > 0m))
                OrderBill = await _payments.GetReservationBillAsync(Reservation.Id, ct);

            return null;
        }

        // Unpaid orders of this booking. An empty booking has nothing to pay, which is not an error here.
        private async Task<IReadOnlyList<Orders>> LoadPayableOrdersAsync(CancellationToken ct)
        {
            if (!CanPay)
                return Array.Empty<Orders>();

            try
            {
                var orders = await _payments.GetPayableOrdersAsync(CurrentUserId, Code, ct);
                return orders.Where(o => !o.IsPaid).ToList();
            }
            catch (DomainException)
            {
                return Array.Empty<Orders>();
            }
        }

        // The edit form on the booking page: party size and special requests. The signed-in account owns the booking.
        public class BookingChangeDto
        {
            // The upper limit is the location's online party size, checked by the booking service
            [Range(1, int.MaxValue, ErrorMessage = "Please choose at least 1 guest.")]
            public int Guests { get; set; } = 2;

            [StringLength(200, ErrorMessage = "Special requests can be at most 200 characters.")]
            public string SpecialRequests { get; set; }
        }
    }
}