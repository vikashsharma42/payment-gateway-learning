using DineBook.Application.Services.Interface;
using System;

namespace DineBook.Web.Infrastructure
{
    // The address of a staff member's or manager's dashboard: /{restaurant}/{location}/dashboard
    public static class DashboardAddress
    {
        public static string For(StaffWorkspace workspace) =>
            $"/{Uri.EscapeDataString(workspace.Restaurant.Slug)}/{Uri.EscapeDataString(workspace.Current.Slug)}/dashboard";
    }
}
