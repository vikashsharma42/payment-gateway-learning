using DineBook.Domain.Entities;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services.Interface
{
    public interface IFoodOrderService
    {
        /// <summary>
        /// Places one order with many items for an active booking. The signed-in account must own the booking.
        /// </summary>
        Task<Orders> PlaceOrderAsync(
            long customerId,
            string reservationCode,
            IReadOnlyList<OrderItemRequest> items,
            CancellationToken ct = default);

        /// <summary>The food orders of a booking owned by the signed-in account.</summary>
        Task<IReadOnlyList<Orders>> GetOrdersAsync(long customerId, string reservationCode, CancellationToken ct = default);

        /// <summary>Staff: the order has been delivered to the table.</summary>
        Task MarkServedAsync(long restaurantId, long orderId, CancellationToken ct = default);

        /// <summary>Staff: cancels a placed, unpaid order.</summary>
        Task CancelOrderAsync(long restaurantId, long orderId, CancellationToken ct = default);
    }

    public sealed record OrderItemRequest(long MenuItemId, int Quantity);
}
