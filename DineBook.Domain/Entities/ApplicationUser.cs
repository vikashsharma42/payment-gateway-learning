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
        public ApplicationUser(
            string email,
            string passwordHash,
            string firstName,
            string lastName,
            UserRole role,
            Country countryCode,
            string phone)
        {
            DomainValidation<string>.Ensure(email).IsNotNullOrWhiteSpace().HasMaxLength(254).IsEmail("A valid email is required.");
            DomainValidation<string>.Ensure(passwordHash).IsNotNullOrWhiteSpace();
            DomainValidation<string>.Ensure(firstName).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<string>.Ensure(lastName).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<UserRole>.Ensure(role).IsDefinedEnum();
            DomainValidation<bool>.Ensure(Enum.IsDefined(countryCode)).IsTrue("Choose your country.");

            var normalizedPhone = NormalizePhone(phone);
            if (role == UserRole.Customer)
            {
                DomainValidation<string>.Ensure(normalizedPhone, nameof(phone)).IsNotNullOrWhiteSpace("A phone number is required for customers.").HasMaxLength(15);
                PhoneNumbers.EnsureStored(countryCode, normalizedPhone);
            }
            else
            {
                DomainValidation<string>.Ensure(normalizedPhone, nameof(phone)).HasMaxLength(15);
            }

            Email = email.Trim().ToLowerInvariant();
            PasswordHash = passwordHash.Trim();
            FirstName = firstName.Trim();
            LastName = lastName.Trim();
            CountryCode = countryCode;
            Phone = normalizedPhone.Length == 0 ? null : normalizedPhone;
            Status = Status.Active;
        }

        public long? RestaurantId { get; private set; }

        // The one location a staff member or manager works at. Null for admins and customers.
        public long? LocationId { get; private set; }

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

        public virtual Location Location { get; private set; }

        private readonly List<Reservation> _reservations = [];
        public virtual IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();

        public void Update(string firstName, string lastName, Country countryCode, string phone)
        {
            DomainValidation<string>.Ensure(firstName).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<string>.Ensure(lastName).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<bool>.Ensure(Enum.IsDefined(countryCode)).IsTrue("Choose your country.");

            var normalizedPhone = NormalizePhone(phone);

            FirstName = firstName.Trim();
            LastName = lastName.Trim();
            CountryCode = countryCode;
            Phone = normalizedPhone.Length == 0 ? null : normalizedPhone;
        }

        public void AddReservation(Reservation reservation)
        {
            DomainValidation<Reservation>.Ensure(reservation).IsNotNull();
            _reservations.Add(reservation);
        }

        public static string NormalizePhone(string phone) =>
            new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
    }
}
