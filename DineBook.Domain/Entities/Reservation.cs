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
        // Used by EF Core when it loads the row; values are set from the mapped columns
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
            ArgumentNullException.ThrowIfNull(customer);

            DomainValidation<ApplicationUser>.Ensure(customer, nameof(customer)).IsNotNull();
            DomainValidation<bool>.Ensure(customer.IsCustomer).IsTrue("Only customers can book a table.");
            DomainValidation<bool>.Ensure(customer.Status == DineBook.Domain.Enums.Status.Active).IsTrue("This account is inactive.");
            DomainValidation<long>.Ensure(customer.Id, nameof(customer)).IsGreaterThan(0);
            DomainValidation<string>.Ensure(code).HasLength(8);
            DomainValidation<int>.Ensure(guests).IsGreaterThanOrEqualTo(1);
            DomainValidation<int>.Ensure(durationMinutes).IsGreaterThanOrEqualTo(30);
            DomainValidation<string>.Ensure(specialRequests ?? string.Empty, nameof(specialRequests)).HasMaxLength(200);
            DomainValidation<bool>.Ensure(Enum.IsDefined(kind)).IsTrue("Unrecognised booking type.");
            DomainValidation<decimal>.Ensure(depositAmount).IsGreaterThanOrEqualTo(0m);
            DomainValidation<decimal>.Ensure(cancellationCharge).IsGreaterThanOrEqualTo(0m);
            DomainValidation<decimal>.Ensure(cancellationCharge).IsLessThanOrEqualTo(depositAmount);
            DomainValidation<int>.Ensure(changeCutoffHours).IsGreaterThan(0);
            DomainValidation<int>.Ensure(depositWindowMinutes).IsGreaterThan(0);
            DomainValidation<int>.Ensure(maxDepositRetries).IsGreaterThanOrEqualTo(0);

            Code = code;
            Guests = guests;
            StartsAt = startsAt;
            DurationMinutes = durationMinutes;
            SpecialRequests = specialRequests?.Trim();
            Kind = kind;
            DepositAmount = depositAmount;
            CancellationCharge = cancellationCharge;
            ChangeCutoffHours = changeCutoffHours;
            DepositWindowMinutes = depositWindowMinutes;
            MaxDepositRetries = maxDepositRetries;
            Status = ReservationStatus.Confirmed;
        }

        public long RestaurantId { get; private set; }

        public long ApplicationUserId { get; private set; }

        public long TableId { get; private set; }

        public decimal DepositAmount { get; private set; }

        public decimal CancellationCharge { get; private set; }

        public int ChangeCutoffHours { get; private set; }

        public int DepositWindowMinutes { get; private set; }

        public int MaxDepositRetries { get; private set; }

        public bool HasDeposit => DepositAmount > 0m;

        public decimal MinimumFoodOrder { get; private set; }

        public decimal FoodOrderMinimum => Math.Max(MinimumFoodOrder, DepositAmount);

        public string Code { get; private set; }

        public string ClientRequestId { get; private set; }

        public ReservationKind Kind { get; private set; }

        public int Guests { get; private set; }

        public DateTime StartsAt { get; private set; }

        public int DurationMinutes { get; private set; }

        public string SpecialRequests { get; private set; }

        public ReservationStatus Status { get; private set; }

        public DateTime EndsAt => StartsAt.AddMinutes(DurationMinutes);

        public bool IsAwaitingDeposit => Status == ReservationStatus.PendingPayment;

        public DateTime ChangeDeadline => StartsAt - TimeSpan.FromHours(ChangeCutoffHours);

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Restaurant Restaurant { get; private set; }

        public virtual ApplicationUser Customer { get; private set; }

        public virtual Table Table { get; private set; }

        private readonly List<ReservationTable> _reservationTables = [];
        public virtual IReadOnlyCollection<ReservationTable> HeldTables => _reservationTables.AsReadOnly();
        public IEnumerable<long> HeldTableIds => _reservationTables.Select(h => h.TableId);

        private readonly List<Payment> _payments = [];
        public virtual IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();

        private readonly List<Orders> _foodOrders = [];
        public virtual IReadOnlyCollection<Orders> FoodOrders => _foodOrders.AsReadOnly();

        public void AssignClientRequestId(string clientRequestId) =>
            ClientRequestId = string.IsNullOrWhiteSpace(clientRequestId) ? null : clientRequestId.Trim();

        public void ChangeSpecialRequests(string specialRequests)
        {
            ArgumentNullException.ThrowIfNull(specialRequests);
            DomainValidation<string>.Ensure(specialRequests).HasMaxLength(200);
            SpecialRequests = specialRequests.Trim();
        }

        public void Seat()
        {
            DomainValidation<ReservationStatus>.Ensure(Status).IsNotEqualTo(ReservationStatus.Seated);
            Status = ReservationStatus.Seated;
        }

        public void ChangeParty(int guests)
        {
            DomainValidation<int>.Ensure(guests).IsGreaterThanOrEqualTo(1, "At least one guest is required.");
            DomainValidation<ReservationStatus>.Ensure(Status).IsEqualTo(ReservationStatus.Confirmed, "Only confirmed bookings can change party size.");
            Guests = guests;
        }

        public void Complete()
        {
            DomainValidation<ReservationStatus>.Ensure(Status).IsNotEqualTo(ReservationStatus.Completed);
            Status = ReservationStatus.Completed;
        }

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

        // The food order must reach the minimum for this booking (see FoodOrderMinimum)
        public void EnsureFoodOrderMeetsMinimum(decimal foodTotal) =>
            DomainValidation<bool>.Ensure(foodTotal >= FoodOrderMinimum)
                .IsTrue($"The food order must be at least {FoodOrderMinimum:0.00}.");

        public void CancelByCustomer(DateTime nowLocal)
        {
            if (IsAwaitingDeposit)
            {
                ReleaseUnpaid();
                return;
            }

            EnsureCustomerCanChange(nowLocal);
            Cancel();
        }

        // Holds the tables for this booking. Each table gets its own held row, and the table records it too.
        public void HoldTables(IReadOnlyList<Table> tables)
        {
            DomainValidation<bool>.Ensure(tables is not null).IsTrue("A booking needs at least one table.");
            DomainValidation<bool>.Ensure(tables.Count > 0).IsTrue("A booking needs at least one table.");

            _reservationTables.Clear();
            foreach (var table in tables)
            {
                var held = new ReservationTable(table);
                _reservationTables.Add(held);
                table.AddReservationTable(held);
            }
        }

        public void AddPayment(Payment payment)
        {
            DomainValidation<Payment>.Ensure(payment).IsNotNull();
            payment.AttachToReservation();
            _payments.Add(payment);
        }

        public void AddFoodOrder(Orders order)
        {
            DomainValidation<Orders>.Ensure(order, "Order").IsNotNull();
            _foodOrders.Add(order);
        }

        public decimal RemainingFoodAmount(decimal foodAmount) => Math.Max(0m, FoodOrderMinimum - foodAmount);

        public bool CanCustomerChange(DateTime nowLocal) =>
            Status == ReservationStatus.Confirmed && nowLocal < ChangeDeadline;

        public void EnsureCustomerCanChange(DateTime nowLocal) =>
            DomainValidation<bool>.Ensure(CanCustomerChange(nowLocal)).IsTrue(CutoffMessage);

        public bool CanCustomerCancel(DateTime nowLocal) => IsAwaitingDeposit || CanCustomerChange(nowLocal);

        public bool AcceptsFoodOrders(DateTime nowLocal) =>
            (Status == ReservationStatus.Confirmed || Status == ReservationStatus.Seated) && nowLocal < EndsAt;

        private string CutoffMessage =>
            $"Changes and cancellations close {ChangeCutoffHours} hours before your booking starts. Please call the restaurant for help.";

        private void MoveFrom(ReservationStatus expected, ReservationStatus next, string message)
        {
            DomainValidation<ReservationStatus>.Ensure(Status).IsEqualTo(expected, message);
            Status = next;
        }
    }
}
