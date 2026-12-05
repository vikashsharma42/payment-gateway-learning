using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;

namespace DineBook.Domain.Entities
{
    // One booking setting of one location, stored in the LocationSetting table. Saved through Location.ApplyBookingPolicy.
    // Each limit is one row. Table sizes are one row per size (name TableSize).
    public class LocationSetting : Entity
    {
        private LocationSetting()
        {
            // EF Core constructor
        }

        internal LocationSetting(string name, int settingValue)
        {
            DomainValidation<string>.Ensure(name).IsNotNullOrWhiteSpace().HasMaxLength(50);
            EnsureValue(settingValue);

            Name = name;
            SettingValue = settingValue;
        }

        public long LocationId { get; internal set; }

        public string Name { get; private set; }

        public int SettingValue { get; private set; }

        public virtual Location Location { get; private set; }

        internal void ChangeValue(int settingValue)
        {
            EnsureValue(settingValue);
            SettingValue = settingValue;
        }

        private static void EnsureValue(int settingValue) =>
            DomainValidation<int>.Ensure(settingValue).IsGreaterThan(0, "A booking setting must be at least 1.");
    }

    // Names of the booking settings stored in LocationSetting
    public static class LocationSettingNames
    {
        public const string MaxGuestsPerBooking = "MaxGuestsPerBooking";
        public const string FamilyPartyMinGuests = "FamilyPartyMinGuests";
        public const string MaxPartyGuests = "MaxPartyGuests";
        public const string PrivateDiningMinSeats = "PrivateDiningMinSeats";
        public const string PrivateDiningMaxSeats = "PrivateDiningMaxSeats";
        public const string MaxCombinedTables = "MaxCombinedTables";
        public const string TableSize = "TableSize";
    }
}
