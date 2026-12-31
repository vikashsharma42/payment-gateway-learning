using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Extensions;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Admin
{
    // Staff, manager and admin logins on the platform. Customers are not listed here.
    // Designation, Active Projects and the lockout flag are placeholders where the domain has no data yet.
    // The table loads by AJAX (IndexData, server side), the same way as the other DataTables pages.
    public class UsersModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;

        public UsersModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public void OnGet()
        {
        }

        // Server-side DataTables: the query is built here from the DbContext.
        public async Task<IActionResult> OnPostIndexDataAsync(IDataTablesRequest request, CancellationToken ct)
        {
            if (request == null)
                BadRequest();

            IQueryable<dynamic> query = _db.ApplicationUsers.AsNoTracking()
                .Where(u => u.Roles.Any(r => r.Role != UserRole.Customer))
                .Select(u => new
                {
                    id = u.Id,
                    firstName = u.FirstName,
                    lastName = u.LastName,
                    initialName = u.FirstName.Substring(0, 1),
                    email = u.Email,
                    phoneNumber = u.Phone,
                    // Real data: the restaurant the login belongs to, and the role it holds
                    department = u.RestaurantId == null ? "Platform" : u.Restaurant.Name,
                    role = u.Roles.Any(r => r.Role == UserRole.Admin) ? "Admin"
                         : u.Roles.Any(r => r.Role == UserRole.Manager) ? "Manager"
                         : "Staff",
                    designation = u.Roles.Any(r => r.Role == UserRole.Admin) ? "Administrator"
                         : u.Roles.Any(r => r.Role == UserRole.Manager) ? "Restaurant manager"
                         : "Staff member",
                    status = u.Status == Status.Active ? "Active" : "Inactive",
                    // Placeholders: the domain has no project or lockout data yet
                    activeProjects = 0,
                    projectManager = "-",
                    salesManager = "-",
                    isLockedOut = false
                });

            var totalRecords = await query.CountAsync(ct);
            query = query.ApplySorting(request).ApplySearch(request, "firstName,lastName,email,role");
            var totalRecordsFiltered = await query.CountAsync(ct);
            var pageRecords = await query.ApplyPaging(request).ToListAsync(ct);

            return new DataTablesJsonResult(new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, pageRecords), true);
        }
    }
}
