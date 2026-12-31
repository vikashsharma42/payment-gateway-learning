namespace DineBook.Web.Admin.Models
{
    // The tab strip at the top of a restaurant's admin pages. ActiveTab is one of: details, locations, tables, customers, staff, menu.
    public sealed record RestaurantTabsModel(long RestaurantId, string ActiveTab)
    {
        public string TabClass(string key) => ActiveTab == key ? "nav-link active" : "nav-link";

        public string TabCurrent(string key) => ActiveTab == key ? "page" : null;
    }
}
