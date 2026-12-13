using DineBook.Application.Paging;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Web.Dtos;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin.Restaurants
{
    // Every restaurant, open or closed, in a table with search, sorting and paging
    public class IndexModel : AppPageModel
    {
        private readonly IRestaurantAdminService _admin;

        public IndexModel(IRestaurantAdminService admin)
        {
            _admin = admin;
        }

        public PagedResult<Restaurant> Restaurants { get; private set; }

        public RestaurantListQuery Query { get; private set; }

        public async Task OnGetAsync([FromQuery] RestaurantListQuery query, CancellationToken ct)
        {
            Query = query;
            Restaurants = await _admin.SearchRestaurantsAsync(query.Search, query.Sort, query.Desc, query.Page, query.PageSize, ct);
        }
    }
}
