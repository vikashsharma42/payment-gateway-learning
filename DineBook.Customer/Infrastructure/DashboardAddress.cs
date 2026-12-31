using DineBook.Application.Services.Interface;
using System;

namespace DineBook.Web.Admin.Infrastructure
{
    // The address of a staff member's or manager's dashboard: /{restaurant}/{location}/dashboard
    // (/{restaurant}/{location} still opens the same page)
    public static class DashboardAddress
    {
        public static string For(StaffWorkspace workspace) => For(workspace.Restaurant.Slug, workspace.Current.Slug);

        public static string For(string restaurantSlug, string locationSlug) =>
            $"/{Uri.EscapeDataString(restaurantSlug)}/{Uri.EscapeDataString(locationSlug)}/dashboard";
    }
}
