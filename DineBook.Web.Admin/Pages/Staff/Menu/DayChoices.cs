using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Globalization;
using System.Linq;

namespace DineBook.Web.Admin.Pages.Staff.Menu
{
    // The seven days as dropdown items (value = the DayOfWeek number). A new array per request, so no shared state.
    public static class DayChoices
    {
        public static SelectListItem[] Create() =>
            Enum.GetValues<DayOfWeek>()
                .Select(d => new SelectListItem(d.ToString(), ((int)d).ToString(CultureInfo.InvariantCulture)))
                .ToArray();
    }
}
