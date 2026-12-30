namespace DineBook.Web.Models
{
    // The tab bar of the admin restaurant pages: the restaurant it links to and the tab that is open
    public sealed record RestaurantTabs(long RestaurantId, string ActiveTab)
    {
        public string ClassFor(string key) => ActiveTab == key ? "nav-link active" : "nav-link";

        public string CurrentFor(string key) => ActiveTab == key ? "page" : null;
    }
}
