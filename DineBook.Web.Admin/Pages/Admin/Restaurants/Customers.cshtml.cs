using DineBook.Application.Services.Interface;
using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Extensions;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using DineBook.Web.Admin.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin.Restaurants
{
    // Customer accounts registered with one restaurant. The table loads by AJAX (CustomersData); on/off is a POST by AJAX (SetActive).
    public class CustomersModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly IRegistrationService _registration;

        public CustomersModel(ApplicationDbContext db, IRegistrationService registration)
        {
            _db = db;
            _registration = registration;
        }

        public RestaurantHeader Restaurant { get; private set; }

        // The tab strip reads the restaurant id and the active tab from here.
        public RestaurantTabsModel Tabs => new(Restaurant.Id, "customers");

        public record RestaurantHeader(long Id, string Name);

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken ct)
        {
            Restaurant = await _db.Restaurants.AsNoTracking()
                .Where(r => r.Id == id)
                .Select(r => new RestaurantHeader(r.Id, r.Name))
                .FirstOrDefaultAsync(ct);

            if (Restaurant is null)
                return NotFound();

            return Page();
        }

        // Customer rows for the table (AJAX, DataTables server side), for this restaurant only
        public async Task<IActionResult> OnPostCustomersDataAsync(long id, IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
                return BadRequest();

            IQueryable<dynamic> query = _db.ApplicationUsers.AsNoTracking()
                .Where(u => u.RestaurantId == id && u.Roles.Any(r => r.Role == UserRole.Customer))
                .Select(u => new
                {
                    id = u.Id,
                    firstName = u.FirstName,
                    lastName = u.LastName,
                    email = u.Email,
                    phone = u.Phone,
                    isActive = u.Status == Status.Active
                });

            var totalRecords = await query.CountAsync(ct);
            query = query.ApplySorting(request).ApplySearch(request, "firstName,lastName,email,phone");
            var totalRecordsFiltered = await query.CountAsync(ct);
            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            var rows = pageRecords.Select(r => (object)new
            {
                r.id,
                name = ((string)r.firstName + " " + (string)r.lastName).Trim(),
                r.email,
                phone = string.IsNullOrWhiteSpace((string)r.phone) ? "—" : (string)r.phone,
                r.isActive
            }).ToList();

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, rows), true);
        }

        // Turns a customer on or off. The account must belong to this restaurant, so an admin cannot reach another restaurant's customers through this page.
        // Returns JSON for a toastr message; the table reloads on success.
        public async Task<IActionResult> OnPostSetActiveAsync(long id, long userId, bool active, CancellationToken ct)
        {
            var belongs = await _db.ApplicationUsers.AnyAsync(u =>
                u.Id == userId && u.RestaurantId == id && u.Roles.Any(r => r.Role == UserRole.Customer), ct);

            if (!belongs)
                return new JsonResult(new { ok = false, type = "error", message = "That customer account was not found for this restaurant." }) { StatusCode = 404 };

            await _registration.SetUserActiveAsync(userId, active, ct);

            var message = active
                ? "The customer account is on again."
                : "The customer account is off. Its open sessions end at their next request.";
            return new JsonResult(new { ok = true, type = "success", message });
        }
    }
}
