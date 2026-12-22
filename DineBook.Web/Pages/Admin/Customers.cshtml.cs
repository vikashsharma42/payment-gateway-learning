using DineBook.Application.Paging;
using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin
{
    // Customer accounts (guests who book and order), newest first
    public class CustomersModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;
        private readonly IRegistrationService _registration;

        public CustomersModel(ApplicationDbContext db, IRegistrationService registration)
        {
            _db = db;
            _registration = registration;
        }

        public PagedResult<CustomerRow> Customers { get; private set; }

        [BindProperty(SupportsGet = true, Name = "Page")]
        public int PageNumber { get; set; } = 1;

        public int Total { get; private set; }

        public int Active { get; private set; }

        public int Inactive { get; private set; }

        // Only the members the page shows. The password and other account fields are not read.
        public record CustomerRow(long Id, string FirstName, string LastName, string Email, string Phone, bool IsActive);

        public async Task OnGetAsync(CancellationToken ct)
        {
            var customers = _db.ApplicationUsers
                .AsNoTracking()
                .Where(u => u.Roles.Any(r => r.Role == UserRole.Customer));

            Total = await customers.CountAsync(ct);
            Active = await customers.CountAsync(u => u.Status == Status.Active, ct);
            Inactive = Total - Active;
            Customers = await customers
                .OrderByDescending(u => u.CreatedDateTime).ThenBy(u => u.Id)
                .Select(u => new CustomerRow(u.Id, u.FirstName, u.LastName, u.Email, u.Phone, u.Status == Status.Active))
                .ToPagedAsync(PageNumber, PagingExtensions.DefaultPageSize, ct);
        }

        // Turns a customer account on or off. Open sessions of a switched-off account end at their next request.
        public async Task<IActionResult> OnPostSetActiveAsync(long userId, bool active, CancellationToken ct)
        {
            await _registration.SetUserActiveAsync(userId, active, ct);

            ToastSuccess(active ? "The customer account is on again." : "The customer account is off. Its open sessions end at their next request.");
            return RedirectToPage();
        }
    }
}
