namespace DineBook.Web.Models
{
    // The dish sections of the menu page: whether the location has any dishes, and the sections as JSON for the page script
    public sealed record MenuGrid(bool HasDishes, string SectionsJson);
}
