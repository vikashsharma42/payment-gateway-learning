using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using PhoneNumbers;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Pages.Staff
{
    // Restaurant and assigned location details, shared by managers and staff. Read only.
    // Only the essentials are shown: no charges, no payment account (keys), no staff or customer data.
    [Authorize(Roles = $"{nameof(UserRole.Staff)},{nameof(UserRole.Manager)}")]
    public class DetailsModel : AppPageModel
    {
        private readonly ApplicationDbContext _applicationDbContext;


        public DetailsModel(ApplicationDbContext applicationDbContext)
        {
            _applicationDbContext = applicationDbContext;
        }

        // The restaurant and the assigned location. Null when not assigned.
        public StaffWorkspace Workspace { get; private set; }

        // The restaurant's and the location's phone, formatted by the phone number library for display
        public string RestaurantPhone => FormatForDisplay(Workspace?.Restaurant.Phone);

        public string LocationPhone => FormatForDisplay(Workspace?.Current.Phone);

        private static string FormatForDisplay(string stored)
        {
            if (string.IsNullOrWhiteSpace(stored))
                return string.Empty;

            var phoneNumberUtil = PhoneNumberUtil.GetInstance();
            return phoneNumberUtil.Format(phoneNumberUtil.Parse(stored, "IN"), PhoneNumberFormat.INTERNATIONAL);
        }

        public async Task OnGetAsync(CancellationToken ct)
        {
            Workspace = await FindWorkspaceAsync(_applicationDbContext, ct);
        }
    }
}
