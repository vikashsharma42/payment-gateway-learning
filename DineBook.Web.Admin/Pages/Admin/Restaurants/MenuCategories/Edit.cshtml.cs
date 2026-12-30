using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuCategories
{
    // Edit category popup: name and active status of one category. The form posts with AJAX and gets OK back.
    public class EditModel(IRestaurantAdminService admin) : AppPageModel
    {
        private readonly IRestaurantAdminService _admin = admin;

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long CategoryId { get; private set; }

        public string Name { get; private set; } = string.Empty;

        public bool IsActive { get; private set; }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long categoryId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            CategoryId = categoryId;

            IReadOnlyList<MenuCategory> categories = await _admin.GetMenuCategoriesAsync(id, locationId, ct);
            MenuCategory category = categories.FirstOrDefault(c => c.Id == categoryId);
            if (category is null)
                return NotFound();

            Name = category.Name;
            IsActive = category.Status == Status.Active;
            return Page();
        }

        // Saves name and status. The service looks categories up by id, so the category must be on this location's menu first.
        public async Task<IActionResult> OnPostAsync(long id, long locationId, long categoryId, string name, bool isActive, CancellationToken ct)
        {
            IReadOnlyList<MenuCategory> categories = await _admin.GetMenuCategoriesAsync(id, locationId, ct);
            if (!categories.Any(c => c.Id == categoryId))
                throw new DomainException("This category is not on this location's menu.");

            await _admin.RenameMenuCategoryAsync(id, categoryId, (name ?? string.Empty).Trim(), ct);
            await _admin.SetMenuCategoryStatusAsync(id, categoryId, isActive ? Status.Active : Status.Inactive, ct);
            return Ok();
        }
    }
}
