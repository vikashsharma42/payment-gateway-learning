using DineBook.Domain.Abstractions;
using DineBook.Domain.Enums;
using System;

namespace DineBook.Domain.Entities
{
    // One status change of an order. Rows are only added, never changed.
    public class OrderStatusHistory : Entity, IAuditableEntity
    {
        // Used by EF Core when it loads the row; values are set from the mapped columns
        private OrderStatusHistory()
        {
        }

        internal OrderStatusHistory(OrderStatus status)
        {
            Status = status;
        }

        public long OrderId { get; private set; }

        public OrderStatus Status { get; private set; }

        public DateTimeOffset CreatedDateTime { get; set; }

        public string CreatedBy { get; set; }

        public DateTimeOffset UpdatedDateTime { get; set; }

        public string UpdatedBy { get; set; }

        public virtual Orders Order { get; private set; }
    }
}
