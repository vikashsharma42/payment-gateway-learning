using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    public class ApplicationUser : Entity, IAuditableEntity
    {
        // One login per restaurant. Admins have no restaurant (null).
        public ApplicationUser(
            string email,
            string passwordHash,
            string firstName,
            string lastName,
            Country countryCode,
            string phone)
        {
            DomainValidation<string>.Ensure(email).IsNotNullOrWhiteSpace().HasMaxLength(254).IsEmail("A valid email is required.");
            DomainValidation<string>.Ensure(passwordHash).IsNotNullOrWhiteSpace();
            DomainValidation<string>.Ensure(firstName).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<string>.Ensure(lastName).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<bool>.Ensure(Enum.IsDefined(countryCode)).IsTrue("Choose your country.");

            var normalizedPhone = NormalizePhone(phone);
            DomainValidation<string>.Ensure(normalizedPhone, nameof(phone)).HasMaxLength(15);

            Email = email.Trim().ToLowerInvariant();
            PasswordHash = passwordHash.Trim();
            FirstName = firstName.Trim();
            LastName = lastName.Trim();
            CountryCode = countryCode;
            Phone = normalizedPhone.Length == 0 ? null : normalizedPhone;
            Status = Status.Active;
        }

        // The restaurant this login belongs to. Set by Restaurant.AddUser; null for admins.
        public long? RestaurantId { get; private set; }

        public string Email { get; private set; }

        public string FirstName { get; private set; }

        public string LastName { get; private set; }

        public string PasswordHash { get; private set; }

        public Country CountryCode { get; private set; }

        public string Phone { get; private set; }

        public Status Status { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Restaurant Restaurant { get; private set; }

        private readonly List<ApplicationUserRole> _roles = [];
        public virtual IReadOnlyCollection<ApplicationUserRole> Roles => _roles.AsReadOnly();

        private readonly List<Reservation> _reservations = [];
        public virtual IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();

        public void Update(string firstName, string lastName, Country countryCode, string phone)
        {
            DomainValidation<string>.Ensure(firstName).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<string>.Ensure(lastName).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<bool>.Ensure(Enum.IsDefined(countryCode)).IsTrue("Choose your country.");

            var normalizedPhone = NormalizePhone(phone);
            DomainValidation<bool>.Ensure(normalizedPhone.Length > 0 || !IsCustomer)
                .IsTrue("A phone number is required for customers.");

            FirstName = firstName.Trim();
            LastName = lastName.Trim();
            CountryCode = countryCode;
            Phone = normalizedPhone.Length == 0 ? null : normalizedPhone;
        }

        // Set by Restaurant.AddUser. Foreign keys come from the parent, never from the constructor.
        internal void AssignRestaurant(long restaurantId)
        {
            DomainValidation<long>.Ensure(restaurantId).IsGreaterThan(0, "A user needs a restaurant.");
            DomainValidation<bool>.Ensure(RestaurantId is null).IsTrue("This login already belongs to a restaurant.");

            RestaurantId = restaurantId;
        }

        // A login has one role. An admin has no restaurant; every other role has one.
        public void AddRole(ApplicationUserRole role)
        {
            DomainValidation<ApplicationUserRole>.Ensure(role).IsNotNull();
            DomainValidation<bool>.Ensure(_roles.Count == 0).IsTrue("This login already has a role.");
            DomainValidation<bool>.Ensure((role.Role == UserRole.Admin) == (RestaurantId is null))
                .IsTrue("An admin has no restaurant; every other role needs one.");

            role.AttachTo(this);
            _roles.Add(role);
        }

        // Turns the login on or off. A login that is off cannot sign in.
        public void SetStatus(Status status)
        {
            DomainValidation<bool>.Ensure(Enum.IsDefined(status)).IsTrue("Choose a valid status.");
            Status = status;
        }

        public bool IsCustomer => _roles.Any(r => r.Role == UserRole.Customer);

        public void AddReservation(Reservation reservation)
        {
            DomainValidation<Reservation>.Ensure(reservation).IsNotNull();
            _reservations.Add(reservation);
        }

        public static string NormalizePhone(string phone) =>
            new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
    }
}
