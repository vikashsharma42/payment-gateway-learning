using DineBook.Domain.Enums;

namespace DineBook.Web.Infrastructure
{
    // Role groups for the admin app, in one place. Policies, page attributes and page models use these
    // instead of repeating role names. The constant strings work in attributes; the array works in page lists.
    public static class AppRoles
    {
        public const string AdminRole = nameof(UserRole.Admin);

        public const string StaffRole = nameof(UserRole.Staff);

        public const string ManagerRole = nameof(UserRole.Manager);

        // Staff area: staff and managers. Comma-separated, for [Authorize(Roles = ...)].
        public const string StaffAreaRoles = StaffRole + "," + ManagerRole;

        // The same group as an array, for AllowedRoles on a page.
        public static readonly UserRole[] StaffAreaUserRoles = [UserRole.Staff, UserRole.Manager];
    }
}
