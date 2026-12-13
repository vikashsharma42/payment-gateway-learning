using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    public class Reservation : Entity, IAuditableEntity
    {
        private Reservation()
        {
        }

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

            DomainValidation<decimal>.Ensure(depositAmount).IsGreaterThanOrEqualTo(0m, "The booking deposit cannot be negative.");
            DomainValidation<decimal>.Ensure(cancellationCharge).IsGreaterThanOrEqualTo(0m, "The cancellation charge cannot be negative.");
            DomainValidation<decimal>.Ensure(cancellationCharge).IsLessThanOrEqualTo(depositAmount, "The cancellation charge cannot be more than the booking deposit.");
            DomainValidation<int>.Ensure(changeCutoffHours).IsGreaterThan(0, "The change cutoff must be at least 1 hour.");
            DomainValidation<int>.Ensure(depositWindowMinutes).IsGreaterThan(0, "The deposit window must be at least 1 minute.");
            DomainValidation<int>.Ensure(maxDepositRetries).IsGreaterThanOrEqualTo(0, "Deposit retries cannot be negative.");

            Code = code;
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

        public decimal DepositAmount { get; private set; }

        public decimal CancellationCharge { get; private set; }

        public int ChangeCutoffHours { get; private set; }

        public int DepositWindowMinutes { get; private set; }

        public int MaxDepositRetries { get; private set; }

        public bool HasDeposit => DepositAmount > 0m;

        public decimal MinimumFoodOrder { get; private set; }

        public decimal FoodOrderMinimum => System.Math.Max(MinimumFoodOrder, DepositAmount);

        public string Code { get; private set; }

        public string ClientRequestId { get; private set; }

        public long RestaurantId { get; private set; }

        public long ApplicationUserId { get; private set; }

        public long TableId { get; private set; }

        public ReservationKind Kind { get; private set; }

        public int Guests { get; private set; }

        public DateTime StartsAt { get; private set; }

        public int DurationMinutes { get; private set; }

        public string SpecialRequests { get; private set; }

        public ReservationStatus Status { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public DateTime EndsAt => StartsAt.AddMinutes(DurationMinutes);

        public string CustomerName => Customer?.FullName;

        public string CustomerPhone => Customer?.Phone;

        public Country? CustomerCountryCode => Customer?.CountryCode;

        public string CustomerEmail => Customer?.Email;

        public bool IsAwaitingManagerConfirmation => Status == ReservationStatus.AwaitingManagerConfirmation;

        public bool IsAwaitingDeposit => Status == ReservationStatus.PendingPayment;

        public DateTime ChangeDeadline => StartsAt - TimeSpan.FromHours(ChangeCutoffHours);

        public virtual Restaurant Restaurant { get; private set; }

        public virtual ApplicationUser Customer { get; private set; }

        public virtual Table Table { get; private set; }

        private readonly List<ReservationTable> _heldTables = [];
        public IReadOnlyCollection<ReservationTable> HeldTables => _heldTables.AsReadOnly();

        public IEnumerable<long> HeldTableIds => _heldTables.Select(h => h.TableId);

        private readonly List<Payment> _payments = [];
        public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();

        private readonly List<Orders> _foodOrders = [];
        public IReadOnlyCollection<Orders> FoodOrders => _foodOrders.AsReadOnly();

        public void EnsureFoodOrderMeetsMinimum(decimal foodAmount) =>
            DomainValidation<decimal>.Ensure(foodAmount, nameof(foodAmount)).IsGreaterThanOrEqualTo(
                FoodOrderMinimum,
                $"Food orders at this table must total at least ₹{FoodOrderMinimum:0.##}. This order is ₹{foodAmount:0.##}, so add ₹{RemainingFoodAmount(foodAmount):0.##} more.");

        public decimal RemainingFoodAmount(decimal foodAmount) => System.Math.Max(0m, FoodOrderMinimum - foodAmount);

        public void AssignClientRequestId(string clientRequestId) =>
            ClientRequestId = string.IsNullOrWhiteSpace(clientRequestId) ? null : clientRequestId.Trim();

        public void Seat() => MoveFrom(ReservationStatus.Confirmed, ReservationStatus.Seated, "Only confirmed reservations can be seated.");

        public void Complete() => MoveFrom(ReservationStatus.Seated, ReservationStatus.Completed, "Only seated reservations can be completed.");

        public void MarkNoShow(DateTime nowLocal)
        {
            DomainValidation<bool>.Ensure(nowLocal >= StartsAt).IsTrue("A booking can be marked as no-show only after its start time.");

            MoveFrom(ReservationStatus.Confirmed, ReservationStatus.NoShow, "Only confirmed reservations can be marked as no-show.");
        }

        public void Cancel() => MoveFrom(ReservationStatus.Confirmed, ReservationStatus.Cancelled, "Only confirmed reservations can be cancelled.");

        public void AwaitDeposit() => MoveFrom(ReservationStatus.Confirmed, ReservationStatus.PendingPayment, "Only a new booking can wait for its deposit.");

        public void AwaitManagerConfirmation() => MoveFrom(ReservationStatus.Confirmed, ReservationStatus.AwaitingManagerConfirmation, "Only a new booking can wait for the restaurant to confirm it.");

        public void ConfirmRequest() => MoveFrom(ReservationStatus.AwaitingManagerConfirmation, ReservationStatus.Confirmed, "Only a booking waiting for the restaurant to confirm it can be confirmed.");

        public void CancelRequest() => MoveFrom(ReservationStatus.AwaitingManagerConfirmation, ReservationStatus.Cancelled, "Only a booking waiting for the restaurant to confirm it can be cancelled.");

        public void ConfirmDeposit() => MoveFrom(ReservationStatus.PendingPayment, ReservationStatus.Confirmed, "Only a booking waiting for its deposit can be confirmed.");

        public void ReleaseUnpaid() => MoveFrom(ReservationStatus.PendingPayment, ReservationStatus.Cancelled, "Only a booking waiting for its deposit can be released.");

        public bool CanCustomerChange(DateTime nowLocal) =>
            Status == ReservationStatus.Confirmed && nowLocal < ChangeDeadline;

        public void EnsureCustomerCanChange(DateTime nowLocal) =>
            DomainValidation<bool>.Ensure(CanCustomerChange(nowLocal)).IsTrue(CutoffMessage);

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

        public void ChangeParty(int guests, Table table, decimal minimumFoodOrder, DepositQuote depositQuote, DateTime nowLocal)
        {
            EnsureCustomerCanChange(nowLocal);
            DomainValidation<bool>.Ensure(Kind == ReservationKind.Standard).IsTrue("To change a family party, please call the restaurant.");
            DomainValidation<int>.Ensure(guests).IsGreaterThanOrEqualTo(1, "At least one guest is required.");
            DomainValidation<Table>.Ensure(table, nameof(table)).IsNotNull();
            DomainValidation<bool>.Ensure(table.Capacity >= guests).IsTrue("That table is too small for this party.");

            DomainValidation<bool>.Ensure(depositQuote.Advance == DepositAmount && depositQuote.CancellationCharge == CancellationCharge)
                .IsTrue("The deposit for this party size is different from your booking's deposit. Please call the restaurant to change your party.");

            Guests = guests;
            HoldTables(new[] { table }, minimumFoodOrder);
        }

        internal void HoldTables(IReadOnlyList<Table> tables, decimal minimumFoodOrder)
        {
            DomainValidation<bool>.Ensure(tables.Count > 0).IsTrue("A booking needs at least one table.");
            DomainValidation<decimal>.Ensure(minimumFoodOrder).IsGreaterThanOrEqualTo(0m, "A minimum food order cannot be negative.");

            MinimumFoodOrder = minimumFoodOrder;

            _heldTables.Clear();
            foreach (var table in tables)
            {
                var reservationTable = new ReservationTable(table);
                _heldTables.Add(reservationTable);
                table.AddReservationTable(reservationTable);
            }

            tables[0].AddReservation(this);
        }

        public void ChangeSpecialRequests(string specialRequests, DateTime nowLocal)
        {
            EnsureCustomerCanChange(nowLocal);
            DomainValidation<string>.Ensure(specialRequests ?? string.Empty, nameof(specialRequests)).HasMaxLength(200, "Special requests can be at most 200 characters.");

            SpecialRequests = (specialRequests ?? string.Empty).Trim();
        }

        public bool AcceptsFoodOrders(DateTime nowLocal) =>
            (Status == ReservationStatus.Confirmed || Status == ReservationStatus.Seated) && nowLocal < EndsAt;

        public void AddPayment(Payment payment)
        {
            DomainValidation<Payment>.Ensure(payment).IsNotNull();

            _payments.Add(payment);
        }

        public void AddFoodOrder(Orders order, DateTime nowLocal)
        {
            DomainValidation<Orders>.Ensure(order, "Order").IsNotNull();
            DomainValidation<bool>.Ensure(AcceptsFoodOrders(nowLocal)).IsTrue("You can order food while your booking is active.");

            _foodOrders.Add(order);
        }

        private string CutoffMessage =>
            $"Changes and cancellations close {ChangeCutoffHours} hours before your booking starts. Please call the restaurant for help.";

        private void MoveFrom(ReservationStatus expected, ReservationStatus next, string message)
        {
            DomainValidation<ReservationStatus>.Ensure(Status).IsEqualTo(expected, message);

            Status = next;
        }
    }
}
