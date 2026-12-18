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
        // Used by EF Core when it loads the row; values are set from the mapped columns
        private ApplicationUser()
        {
        }

        public ApplicationUser(
            string email,
            string passwordHash,
            string firstName,
            string lastName,
            UserRole role,
            Country countryCode,
            string phone,
            long? restaurantId)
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

            if (role == UserRole.Admin)
            {
                DomainValidation<bool>.Ensure(restaurantId is null).IsTrue("Admins are not tied to a restaurant.");
            }
            else
            {
                DomainValidation<bool>.Ensure(restaurantId is not null && restaurantId > 0).IsTrue("Choose the restaurant for this user.");
            }

            Email = email.Trim().ToLowerInvariant();
            PasswordHash = passwordHash.Trim();
            FirstName = firstName.Trim();
            LastName = lastName.Trim();
            Role = role;
            CountryCode = countryCode;
            Phone = normalizedPhone.Length == 0 ? null : normalizedPhone;
            RestaurantId = role == UserRole.Admin ? null : restaurantId;
            IsActive = true;
        }

        public long? RestaurantId { get; private set; }

        // The one location a staff member or manager works at. Null for admins and customers.
        public long? LocationId { get; private set; }

        public string Email { get; private set; }

        public string FirstName { get; private set; }

        public string LastName { get; private set; }

        public UserRole Role { get; private set; }

        public string PasswordHash { get; private set; }

        public Country CountryCode { get; private set; }

        public string Phone { get; private set; }

        public bool IsActive { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        private readonly List<Reservation> _reservations = [];
        public virtual IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();

        public void UpdateProfile(string firstName, string lastName, Country countryCode, string phone)
        {
            DomainValidation<string>.Ensure(firstName).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<string>.Ensure(lastName).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<bool>.Ensure(Enum.IsDefined(countryCode)).IsTrue("Choose your country.");

            var normalizedPhone = NormalizePhone(phone);
            if (Role == UserRole.Customer)
            {
                DomainValidation<string>.Ensure(normalizedPhone, nameof(phone)).IsNotNullOrWhiteSpace("A phone number is required for customers.").HasMaxLength(15);
                PhoneNumbers.EnsureStored(countryCode, normalizedPhone);
            }
            else
            {
                DomainValidation<string>.Ensure(normalizedPhone, nameof(phone)).HasMaxLength(15);
            }

            FirstName = firstName.Trim();
            LastName = lastName.Trim();
            CountryCode = countryCode;
            Phone = normalizedPhone.Length == 0 ? null : normalizedPhone;
        }

        public void Activate() => IsActive = true;

        public void AssignLocation(Location location)
        {
            DomainValidation<Location>.Ensure(location).IsNotNull();
            DomainValidation<bool>.Ensure(Role == UserRole.Staff || Role == UserRole.Manager)
                .IsTrue("Only staff and managers work at a location.");
            DomainValidation<bool>.Ensure(location.RestaurantId == RestaurantId)
                .IsTrue("That location belongs to another restaurant.");

            LocationId = location.Id;
        }

        public void Deactivate() => IsActive = false;

        public void AddReservation(Reservation reservation)
        {
            DomainValidation<Reservation>.Ensure(reservation).IsNotNull();
            _reservations.Add(reservation);
        }

        public static string NormalizePhone(string phone) =>
            new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
    }
}
