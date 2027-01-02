using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Domain.Exceptions;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Common.Filters;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants.MenuManagement.Configuration.Categories
{
    // Edit category popup: name and active status of one category. The form posts with AJAX and gets OK back.
    public class EditModel : AppPageModel
    {
        private readonly IRestaurantAdminService _admin;

        public EditModel(IRestaurantAdminService admin)
        {
            _admin = admin;
        }

        public long RestaurantId { get; private set; }

        public long LocationId { get; private set; }

        public long CategoryId { get; private set; }

        [BindProperty]
        public InputModal Input { get; set; } = new();

        public class InputModal
        {
            [Required(ErrorMessage = "Enter a category name.")]
            [StringLength(50, ErrorMessage = "The name can be at most 50 characters.")]
            [PageRemote(PageHandler = "IsCategoryNameAvailable", HttpMethod = "POST", ErrorMessage = "This location already has a category with this name.")]
            public string Name { get; set; } = string.Empty;

            public bool IsActive { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(long id, long locationId, long categoryId, CancellationToken ct)
        {
            RestaurantId = id;
            LocationId = locationId;
            CategoryId = categoryId;

            var categories = await _admin.GetMenuCategoriesAsync(id, locationId, ct);
            var category = categories.FirstOrDefault(c => c.Id == categoryId);
            if (category is null)
                return NotFound();

            Input = new InputModal
            {
                Name = category.Name,
                IsActive = category.Status == Status.Active
            };
            return Page();
        }

        // Saves name and status. The service looks categories up by id, so the category must be on this location's menu first.
        public async Task<IActionResult> OnPostAsync(long id, long locationId, long categoryId, CancellationToken ct)
        {
            var categories = await _admin.GetMenuCategoriesAsync(id, locationId, ct);
            if (!categories.Any(c => c.Id == categoryId))
                throw new DomainException("This category is not on this location's menu.");

            await _admin.RenameMenuCategoryAsync(id, categoryId, (Input.Name ?? string.Empty).Trim(), ct);
            await _admin.SetMenuCategoryStatusAsync(id, categoryId, Input.IsActive ? Status.Active : Status.Inactive, ct);
            return Ok();
        }

        // Remote check for the Name field (PageRemote). The category itself is excluded from the check.
        [SkipValidation]
        public async Task<JsonResult> OnPostIsCategoryNameAvailableAsync(long id, long locationId, long categoryId, CancellationToken ct)
        {
            var available = await _admin.IsMenuCategoryNameAvailableAsync(id, locationId, (Input.Name ?? string.Empty).Trim(), categoryId, ct);
            return new JsonResult(available);
        }
    }
}
