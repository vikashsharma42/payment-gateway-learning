using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    public class Restaurant : Entity, IAuditableEntity
    {
        public const decimal DefaultTaxPercent = 18.00m;

        public const decimal DefaultSystemAccessFee = 10.00m;

        public const decimal MaxTaxPercent = 28.00m;

        public const decimal MaxSystemAccessFee = 500.00m;

        // Used by EF Core when it loads the row; values are set from the mapped columns
        private Restaurant()
        {
        }

        public Restaurant(
            string name,
            TimeOnly opensAt,
            TimeOnly closesAt,
            string ownerName,
            string phone,
            string description,
            string email,
            string taxType,
            decimal taxPercent,
            decimal systemAccessFee,
            IList<Cuisine> cuisines,
            IList<Amenity> amenities,
            bool isOpen,
            string sandboxEnvironment,
            string sandboxAppId,
            string sandboxSecretKeyEncrypted,
            string productionEnvironment,
            string productionAppId,
            string productionSecretKeyEncrypted)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace().HasMaxLength(100);
            UseSlug(RestaurantSlug.FromName(name.Trim()));
            Update(name, opensAt, closesAt, ownerName, phone, description, email, taxType, taxPercent, systemAccessFee,
                cuisines, amenities, isOpen, sandboxEnvironment, sandboxAppId, sandboxSecretKeyEncrypted,
                productionEnvironment, productionAppId, productionSecretKeyEncrypted);
        }

        public string Name { get; private set; }

        public string Slug { get; private set; }

        public TimeOnly OpensAt { get; private set; }

        public TimeOnly ClosesAt { get; private set; }

        public RestaurantStatus Status { get; private set; }

        public string Phone { get; private set; }

        public string Email { get; private set; }

        public string Description { get; private set; }

        public string OwnerName { get; private set; }

        public decimal TaxPercent { get; private set; }

        public decimal SystemAccessFee { get; private set; }

        public string TaxType { get; private set; }

        public IList<Cuisine> Cuisine { get; private set; }

        public IList<Amenity> Amenity { get; private set; }

        public string SandboxEnvironment { get; private set; }

        public string SandboxAppId { get; private set; }

        public string SandboxSecretKeyEncrypted { get; private set; }

        public string ProductionEnvironment { get; private set; }

        public string ProductionAppId { get; private set; }

        public string ProductionSecretKeyEncrypted { get; private set; }

        public bool IsActive => Status == RestaurantStatus.Active;

        public bool IsOvernight => ClosesAt < OpensAt;

        public TimeSpan ServiceEnd => IsOvernight ? ClosesAt.ToTimeSpan() + TimeSpan.FromDays(1) : ClosesAt.ToTimeSpan();

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        private readonly List<Location> _locations = [];
        public virtual IReadOnlyCollection<Location> Locations => _locations.AsReadOnly();

        private readonly List<Table> _tables = [];
        public virtual IReadOnlyCollection<Table> Tables => _tables.AsReadOnly();

        private readonly List<Orders> _orders = [];
        public virtual IReadOnlyCollection<Orders> Orders => _orders.AsReadOnly();

        private readonly List<Reservation> _reservations = [];
        public virtual IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();

        /// <summary>
        /// Sets every editable detail of the restaurant. The constructor and the edit page both use this, with the same
        /// arguments and the same rules. The URL (Slug) is not changed here. A blank secret key keeps the stored one.
        /// </summary>
        public void Update(
            string name,
            TimeOnly opensAt,
            TimeOnly closesAt,
            string ownerName,
            string phone,
            string description,
            string email,
            string taxType,
            decimal taxPercent,
            decimal systemAccessFee,
            IList<Cuisine> cuisines,
            IList<Amenity> amenities,
            bool isOpen,
            string sandboxEnvironment,
            string sandboxAppId,
            string sandboxSecretKeyEncrypted,
            string productionEnvironment,
            string productionAppId,
            string productionSecretKeyEncrypted)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<bool>.Ensure(closesAt != opensAt).IsTrue("Opening and closing times cannot be the same.");
            DomainValidation<string>.Ensure(nameof(ownerName)).IsNotNullOrWhiteSpace().HasMaxLength(150);
            DomainValidation<string>.Ensure(nameof(phone)).HasMaxLength(15);
            DomainValidation<string>.Ensure(nameof(description)).HasMaxLength(500);
            DomainValidation<string>.Ensure(nameof(email)).HasMaxLength(254);
            DomainValidation<decimal>.Ensure(taxPercent).IsBetween(0m, MaxTaxPercent);
            DomainValidation<decimal>.Ensure(systemAccessFee).IsBetween(0m, MaxSystemAccessFee);
            DomainValidation<IList<Cuisine>>.Ensure(cuisines, nameof(cuisines)).IsNotNull();
            DomainValidation<IList<Amenity>>.Ensure(amenities, nameof(amenities)).IsNotNull();
            DomainValidation<string>.Ensure(sandboxEnvironment).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<string>.Ensure(sandboxAppId).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<string>.Ensure(sandboxSecretKeyEncrypted).IsNotNullOrWhiteSpace().HasMaxLength(500);
            DomainValidation<string>.Ensure(productionEnvironment).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<string>.Ensure(productionAppId).IsNotNullOrWhiteSpace().HasMaxLength(100);
            DomainValidation<string>.Ensure(productionSecretKeyEncrypted).IsNotNullOrWhiteSpace().HasMaxLength(500);

            Name = name.Trim();
            OpensAt = opensAt;
            ClosesAt = closesAt;
            Status = isOpen ? RestaurantStatus.Active : RestaurantStatus.Inactive;
            TaxType = taxType.Trim();
            OwnerName = ownerName.Trim();
            Phone = phone.Trim();
            Description = description.Trim();
            Email = email.Trim();
            TaxPercent = decimal.Round(taxPercent, 2, MidpointRounding.AwayFromZero);
            SystemAccessFee = decimal.Round(systemAccessFee, 2, MidpointRounding.AwayFromZero);
            Cuisine = cuisines;
            Amenity = amenities;
            SandboxEnvironment = sandboxEnvironment.Trim();
            SandboxAppId = sandboxAppId.Trim();
            SandboxSecretKeyEncrypted = sandboxSecretKeyEncrypted.Trim();
            ProductionEnvironment = productionEnvironment.Trim();
            ProductionAppId = productionAppId.Trim();
            ProductionSecretKeyEncrypted = productionSecretKeyEncrypted.Trim();
        }

        public void ChangeHours(TimeOnly opensAt, TimeOnly closesAt)
        {
            DomainValidation<bool>.Ensure(closesAt != opensAt).IsTrue("Opening and closing times cannot be the same.");

            OpensAt = opensAt;
            ClosesAt = closesAt;
        }

        private void UseSlug(string slug)
        {
            DomainValidation<bool>.Ensure(RestaurantSlug.IsValid(slug)).IsTrue("The restaurant URL is not valid.");

            Slug = slug;
        }

        public bool IsOpenFor(DateTime startsAt, int durationMinutes)
        {
            var start = startsAt.TimeOfDay;

            if (IsOvernight && start < OpensAt.ToTimeSpan())
            {
                start += TimeSpan.FromDays(1);
            }

            var end = start + TimeSpan.FromMinutes(durationMinutes);

            return start >= OpensAt.ToTimeSpan() && end <= ServiceEnd;
        }

        public void Activate() => Status = RestaurantStatus.Active;

        public void Deactivate() => Status = RestaurantStatus.Inactive;

        public void MakeActive() => Activate();

        public void MakeInactive() => Deactivate();

        // The location customers see by default: the one marked as default, if any
        public Location DefaultLocation => _locations.FirstOrDefault(l => l.IsDefault);

        public void AddLocation(Location location)
        {
            DomainValidation<Location>.Ensure(location).IsNotNull();
            _locations.Add(location);
        }

        public void AddTable(Location location, Table table)
        {
            DomainValidation<Location>.Ensure(location).IsNotNull();
            DomainValidation<Table>.Ensure(table).IsNotNull();

            location.AddTable(table);
            _tables.Add(table);
        }

        public void AddOrder(Orders order)
        {
            DomainValidation<Orders>.Ensure(order).IsNotNull();
            _orders.Add(order);
        }

        public void AddReservation(Reservation reservation)
        {
            DomainValidation<Reservation>.Ensure(reservation).IsNotNull();
            _reservations.Add(reservation);
        }
    }
}
