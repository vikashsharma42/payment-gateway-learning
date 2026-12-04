using System.Linq;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;

namespace DineBook.Web.Helpers
{
    // The payment label for one food order: Paid, Pending, Refunded or Unpaid. The same words on every customer page.
    // Needs the order's Payments loaded.
    public static class OrderPaymentStatus
    {
        public static string Label(Orders order)
        {
            if (order.IsPaid)
            {
                return "Paid";
            }

            if (order.Payments.Any(p => p.Status == PaymentStatus.Pending))
            {
                return "Pending";
            }

            if (order.Payments.Any(p => p.Status == PaymentStatus.Refunded))
            {
                return "Refunded";
            }

            return "Unpaid";
        }
    }
}
