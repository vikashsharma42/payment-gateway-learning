using DineBook.Domain.Entities;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services.Interface
{
    public interface IMenuService
    {
        /// <summary>Items a customer can order at one location right now, grouped by category. Each location has its own menu.</summary>
        Task<IReadOnlyList<MenuItem>> GetAvailableItemsAsync(long restaurantId, long locationId, CancellationToken ct = default);
    }
}
