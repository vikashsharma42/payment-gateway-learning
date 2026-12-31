using DineBook.Web.Admin.Models;

namespace DineBook.Web.Admin.Models
{
    // The booking settings fields, named under a prefix such as "Input.Settings" so the form binds them
    public sealed record LocationSettingsFields(string Prefix, LocationSettingsDto Values);
}
