using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    // One table booking, identified by a short code. It holds a table for its duration and collects the food ordered for it.
    // The guest's name, phone and email are read from the customer account, not copied here.
    public class Reservation : Entity, IAuditableEntity
    {
        // Required by EF Core
        private Reservation()
        {
        }

        // The customer must be a saved Customer account. Restaurant.AddReservation checks it is registered with that restaurant.
        public Reservation(
            string code,
            ApplicationUser customer,
            int guests,
            DateTime startsAt,
            int durationMinutes,
            string specialRequests,
            ReservationKind kind = ReservationKind.Standard,
            decimal depositAmount = 0m,
            decimal cancellationCharge = 0m,
            int changeCutoffHours = 2,
            int depositWindowMinutes = 30,
            int maxDepositRetries = 2)
        {
            DomainValidation<ApplicationUser>.Ensure(customer, nameof(customer)).IsNotNull();
            DomainValidation<bool>.Ensure(customer.Role == UserRole.Customer).IsTrue("Only customers can book a table.");
            DomainValidation<bool>.Ensure(customer.IsActive).IsTrue("This account is inactive.");
            DomainValidation<long>.Ensure(customer.Id, nameof(customer)).IsGreaterThan(0, "Save the customer details before booking.");

            DomainValidation<string>.Ensure(code).HasLength(8, "Booking code must be 8 characters.");
            DomainValidation<int>.Ensure(guests).IsGreaterThanOrEqualTo(1, "At least one guest is required.");
            DomainValidation<int>.Ensure(durationMinutes).IsGreaterThanOrEqualTo(30, "A booking must last at least 30 minutes.");
            DomainValidation<string>.Ensure(specialRequests ?? string.Empty, nameof(specialRequests)).HasMaxLength(200, "Special requests can be at most 200 characters.");
            DomainValidation<bool>.Ensure(Enum.IsDefined(kind)).IsTrue("Unrecognised booking type.");

            // The money terms are fixed when the booking is made (a later change to the location's settings never changes them)
            DomainValidation<decimal>.Ensure(depositAmount).IsGreaterThanOrEqualTo(0m, "The booking deposit cannot be negative.");
            DomainValidation<decimal>.Ensure(cancellationCharge).IsGreaterThanOrEqualTo(0m, "The cancellation charge cannot be negative.");
            DomainValidation<decimal>.Ensure(cancellationCharge).IsLessThanOrEqualTo(depositAmount, "The cancellation charge cannot be more than the booking deposit.");
            DomainValidation<int>.Ensure(changeCutoffHours).IsGreaterThan(0, "The change cutoff must be at least 1 hour.");
            DomainValidation<int>.Ensure(depositWindowMinutes).IsGreaterThan(0, "The deposit window must be at least 1 minute.");
            DomainValidation<int>.Ensure(maxDepositRetries).IsGreaterThanOrEqualTo(0, "Deposit retries cannot be negative.");

            Code = code;
            Customer = customer;
            ApplicationUserId = customer.Id;
            Guests = guests;
            StartsAt = startsAt;
            DurationMinutes = durationMinutes;
            SpecialRequests = (specialRequests ?? string.Empty).Trim();
            Kind = kind;
            DepositAmount = depositAmount;
            CancellationCharge = cancellationCharge;
            ChangeCutoffHours = changeCutoffHours;
            DepositWindowMinutes = depositWindowMinutes;
            MaxDepositRetries = maxDepositRetries;
            Status = ReservationStatus.Confirmed;
        }

        // The deposit this booking pays, fixed at booking time. Zero when the booking takes no deposit.
        public decimal DepositAmount { get; private set; }

        // Kept from the deposit when the booking is cancelled, fixed at booking time
        public decimal CancellationCharge { get; private set; }

        // The timing limits of the location when the booking was made. Later changes to the location never change them.
        public int ChangeCutoffHours { get; private set; }

        public int DepositWindowMinutes { get; private set; }

        public int MaxDepositRetries { get; private set; }

        public bool HasDeposit => DepositAmount > 0m;

        // Least food per food order at this booking's tables. Set when the tables are held (from the location's settings then).
        public decimal MinimumFoodOrder { get; private set; }

        // A food order must total at least the booking's minimum. The domain is the only place that decides it.
        public void EnsureFoodOrderMeetsMinimum(decimal foodAmount) =>
            DomainValidation<decimal>.Ensure(foodAmount, nameof(foodAmount)).IsGreaterThanOrEqualTo(
                FoodOrderMinimum,
                $"Food orders at this table must total at least ₹{FoodOrderMinimum:0.##}. This order is ₹{foodAmount:0.##}, so add ₹{RemainingFoodAmount(foodAmount):0.##} more.");

        // A food order must cover both the table minimum and the deposit, so a deposit is never left partly unused
        public decimal FoodOrderMinimum => System.Math.Max(MinimumFoodOrder, DepositAmount);

        // What a food order still needs to reach the minimum (zero once it does)
        public decimal RemainingFoodAmount(decimal foodAmount) => System.Math.Max(0m, FoodOrderMinimum - foodAmount);

        // Booking code the customer uses to view or cancel the booking
        public string Code { get; private set; }

        // Set once per booking attempt by the client. A repeat of the same attempt returns the booking it made,
        // instead of being refused as a duplicate.
        public string ClientRequestId { get; private set; }

        public void AssignClientRequestId(string clientRequestId) =>
            ClientRequestId = string.IsNullOrWhiteSpace(clientRequestId) ? null : clientRequestId.Trim();


        public long RestaurantId { get; internal set; }

        public long ApplicationUserId { get; private set; }

        // The main table: the first table of HeldTables
        public long TableId { get; internal set; }

        // Standard, large party or family party. Decides the rules (see LocationBookingPolicy.KindFor).
        public ReservationKind Kind { get; private set; }

        public int Guests { get; private set; }

        // Restaurant local time
        public DateTime StartsAt { get; private set; }

        public int DurationMinutes { get; private set; }

        public string SpecialRequests { get; private set; }

        public ReservationStatus Status { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public DateTime EndsAt => StartsAt.AddMinutes(DurationMinutes);

        // Guest details come from the customer account
        public string CustomerName => Customer?.FullName;

        public string CustomerPhone => Customer?.Phone;

        public Country? CustomerCountryCode => Customer?.CountryCode;

        public string CustomerEmail => Customer?.Email;

        public virtual Restaurant Restaurant { get; private set; }

        public virtual ApplicationUser Customer { get; private set; }

        public virtual Table Table { get; private set; }

        // Every table this booking holds. A party can hold several combined tables.
        private readonly List<ReservationTable> _heldTables = [];
        public IReadOnlyCollection<ReservationTable> HeldTables => _heldTables.AsReadOnly();

        public IEnumerable<long> HeldTableIds => _heldTables.Select(h => h.TableId);

        private readonly List<Orders> _foodOrders = [];
        public IReadOnlyCollection<Orders> FoodOrders => _foodOrders.AsReadOnly();

        public void Seat() => MoveFrom(ReservationStatus.Confirmed, ReservationStatus.Seated, "Only confirmed reservations can be seated.");

        public void Complete() => MoveFrom(ReservationStatus.Seated, ReservationStatus.Completed, "Only seated reservations can be completed.");

        // A party is a no-show only once its booking time has passed. nowLocal is the restaurant's local time.
        public void MarkNoShow(DateTime nowLocal)
        {
            DomainValidation<bool>.Ensure(nowLocal >= StartsAt).IsTrue("A booking can be marked as no-show only after its start time.");
            MoveFrom(ReservationStatus.Confirmed, ReservationStatus.NoShow, "Only confirmed reservations can be marked as no-show.");
        }

        public void Cancel() => MoveFrom(ReservationStatus.Confirmed, ReservationStatus.Cancelled, "Only confirmed reservations can be cancelled.");

        // A new booking that needs a deposit waits for it. It holds no table and is not confirmed until the deposit is paid.
        public void AwaitDeposit() => MoveFrom(ReservationStatus.Confirmed, ReservationStatus.PendingPayment, "Only a new booking can wait for its deposit.");

        // A large party's booking waits for the restaurant to confirm it. Its tables are held meanwhile.
        public void AwaitManagerConfirmation() => MoveFrom(ReservationStatus.Confirmed, ReservationStatus.AwaitingManagerConfirmation, "Only a new booking can wait for the restaurant to confirm it.");

        // The manager confirms the party
        public void ConfirmRequest() => MoveFrom(ReservationStatus.AwaitingManagerConfirmation, ReservationStatus.Confirmed, "Only a booking waiting for the restaurant to confirm it can be confirmed.");

        // The manager declines the party, or the customer cancels it. Its tables are released.
        public void CancelRequest() => MoveFrom(ReservationStatus.AwaitingManagerConfirmation, ReservationStatus.Cancelled, "Only a booking waiting for the restaurant to confirm it can be cancelled.");

        public bool IsAwaitingManagerConfirmation => Status == ReservationStatus.AwaitingManagerConfirmation;

        // The deposit is paid and the table is still free
        public void ConfirmDeposit() => MoveFrom(ReservationStatus.PendingPayment, ReservationStatus.Confirmed, "Only a booking waiting for its deposit can be confirmed.");

        // The deposit was never paid, or the table went to someone else. The booking is released without being confirmed.
        public void ReleaseUnpaid() => MoveFrom(ReservationStatus.PendingPayment, ReservationStatus.Cancelled, "Only a booking waiting for its deposit can be released.");

        public bool IsAwaitingDeposit => Status == ReservationStatus.PendingPayment;

        // Customers can change or cancel while the booking is confirmed and before the cutoff
        public DateTime ChangeDeadline => StartsAt - TimeSpan.FromHours(ChangeCutoffHours);

        public bool CanCustomerChange(DateTime nowLocal) =>
            Status == ReservationStatus.Confirmed && nowLocal < ChangeDeadline;

        public void EnsureCustomerCanChange(DateTime nowLocal) =>
            DomainValidation<bool>.Ensure(CanCustomerChange(nowLocal)).IsTrue(CutoffMessage);

        // A booking awaiting its deposit can be cancelled at any time: nothing was confirmed or paid
        public bool CanCustomerCancel(DateTime nowLocal) => IsAwaitingDeposit || IsAwaitingManagerConfirmation || CanCustomerChange(nowLocal);

        public void CancelByCustomer(DateTime nowLocal)
        {
            if (IsAwaitingDeposit)
            {
                ReleaseUnpaid();
                return;
            }

            if (IsAwaitingManagerConfirmation)
            {
                CancelRequest();
                return;
            }

            EnsureCustomerCanChange(nowLocal);
            Cancel();
        }

        // The service passes a table that is free for the slot and seats the new party size. Only standard bookings change party.
        public void ChangeParty(int guests, Table table, decimal minimumFoodOrder, DepositQuote depositQuote, DateTime nowLocal)
        {
            EnsureCustomerCanChange(nowLocal);
            DomainValidation<bool>.Ensure(Kind == ReservationKind.Standard).IsTrue("To change a family party, please call the restaurant.");
            DomainValidation<int>.Ensure(guests).IsGreaterThanOrEqualTo(1, "At least one guest is required.");
            DomainValidation<Table>.Ensure(table, nameof(table)).IsNotNull();
            DomainValidation<bool>.Ensure(table.Capacity >= guests).IsTrue("That table is too small for this party.");

            // The deposit follows the party size. A change that would move it to another amount needs the restaurant,
            // because the money already paid would have to be topped up or refunded.
            DomainValidation<bool>.Ensure(depositQuote.Advance == DepositAmount && depositQuote.CancellationCharge == CancellationCharge)
                .IsTrue("The deposit for this party size is different from your booking's deposit. Please call the restaurant to change your party.");

            Guests = guests;
            HoldTables(new[] { table }, minimumFoodOrder);
        }

        // Replaces the held tables. The first table becomes the main table. Called by Restaurant.AddReservation and ChangeParty.
        internal void HoldTables(IReadOnlyList<Table> tables, decimal minimumFoodOrder)
        {
            DomainValidation<bool>.Ensure(tables.Count > 0).IsTrue("A booking needs at least one table.");
            DomainValidation<decimal>.Ensure(minimumFoodOrder).IsGreaterThanOrEqualTo(0m, "A minimum food order cannot be negative.");

            MinimumFoodOrder = minimumFoodOrder;

            _heldTables.Clear();
            foreach (var table in tables)
                _heldTables.Add(new ReservationTable(table));

            TableId = tables[0].Id;
        }

        public void ChangeSpecialRequests(string specialRequests, DateTime nowLocal)
        {
            EnsureCustomerCanChange(nowLocal);
            DomainValidation<string>.Ensure(specialRequests ?? string.Empty, nameof(specialRequests)).HasMaxLength(200, "Special requests can be at most 200 characters.");
            SpecialRequests = (specialRequests ?? string.Empty).Trim();
        }

        private string CutoffMessage =>
            $"Changes and cancellations close {ChangeCutoffHours} hours before your booking starts. Please call the restaurant for help.";

        // Food can be ordered while the booking is still active (confirmed or seated, before it ends)
        public bool AcceptsFoodOrders(DateTime nowLocal) =>
            (Status == ReservationStatus.Confirmed || Status == ReservationStatus.Seated) && nowLocal < EndsAt;

        // The booking decides whether it still accepts food, so no caller can order against a cancelled or finished booking.
        public void AddFoodOrder(Orders order, DateTime nowLocal)
        {
            DomainValidation<Orders>.Ensure(order, "Order").IsNotNull();
            DomainValidation<bool>.Ensure(AcceptsFoodOrders(nowLocal)).IsTrue("You can order food while your booking is active.");

            order.RestaurantId = RestaurantId;
            order.ReservationId = Id;
            _foodOrders.Add(order);
        }

        private void MoveFrom(ReservationStatus expected, ReservationStatus next, string message)
        {
            DomainValidation<ReservationStatus>.Ensure(Status).IsEqualTo(expected, message);
            Status = next;
        }
    }
}
