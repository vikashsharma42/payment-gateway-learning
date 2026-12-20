using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Infrastructure;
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
        private const int Rows = 100;

        private readonly ApplicationDbContext _db;

        public CustomersModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public IReadOnlyList<ApplicationUser> Items { get; private set; } = Array.Empty<ApplicationUser>();

        public int Total { get; private set; }

        public int Active { get; private set; }

        public int Inactive { get; private set; }

        public async Task OnGetAsync(CancellationToken ct)
        {
            var customers = _db.ApplicationUsers.AsNoTracking().Where(u => u.Roles.Any(r => r.Role == UserRole.Customer));

            Total = await customers.CountAsync(ct);
            Active = await customers.CountAsync(u => u.Status == DineBook.Domain.Enums.Status.Active, ct);
            Inactive = Total - Active;
            Items = await customers.OrderByDescending(u => u.CreatedDateTime).Take(Rows).ToListAsync(ct);
        }
    }
}
