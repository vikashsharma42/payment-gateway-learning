using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using DineBook.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Domain.Entities
{
    // A day and time window in which a dish can be ordered
    public class MenuItemAvailability : Entity, IAuditableEntity
    {
        // Used by EF Core when it loads the row; values are set from the mapped columns
        private MenuItemAvailability()
        {
        }

        public MenuItemAvailability(DayOfWeek day, TimeOnly startTime, TimeOnly endTime)
        {
            DomainValidation<bool>.Ensure(startTime < endTime).IsTrue("The start time must be before the end time.");

            Day = day;
            StartTime = startTime;
            EndTime = endTime;
        }

        public long MenuItemId { get; private set; }

        public DayOfWeek Day { get; private set; }

        public TimeOnly StartTime { get; private set; }

        public TimeOnly EndTime { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual MenuItem MenuItem { get; private set; }

        public void Update(DayOfWeek day, TimeOnly startTime, TimeOnly endTime)
        {
            DomainValidation<bool>.Ensure(startTime < endTime).IsTrue("The start time must be before the end time.");

            Day = day;
            StartTime = startTime;
            EndTime = endTime;
        }

        public bool Covers(DayOfWeek day, TimeOnly time) => Day == day && time >= StartTime && time < EndTime;
    }
}
