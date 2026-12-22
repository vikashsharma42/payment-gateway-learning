using DineBook.Application.Paging;
using DineBook.Domain.Entities;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Pages.Admin
{
    // Every booking across the platform, newest visit first. Filter by status with ?status=Confirmed (or any status name).
    public class ReservationsModel : AppPageModel
    {
        private readonly ApplicationDbContext _db;

        public ReservationsModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public PagedResult<Reservation> Bookings { get; private set; }

        [BindProperty(SupportsGet = true, Name = "Page")]
        public int PageNumber { get; set; } = 1;

        public ReservationStatus? Filter { get; private set; }

        public async Task OnGetAsync([FromQuery] string status, CancellationToken ct)
        {
            var query = _db.Reservations.AsNoTracking()
                .Include(r => r.Restaurant)
                .Include(r => r.Customer)
                .AsQueryable();

            if (Enum.TryParse<ReservationStatus>(status, true, out var parsed))
            {
                Filter = parsed;
                query = query.Where(r => r.Status == parsed);
            }

            Bookings = await query.OrderByDescending(r => r.StartsAt).ThenBy(r => r.Id)
                .ToPagedAsync(PageNumber, PagingExtensions.DefaultPageSize, ct);
        }
    }
}
