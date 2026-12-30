namespace DineBook.Web.Models
{
    // The location picker outside the header: the restaurant header, the number of locations, and the location rows as JSON
    public sealed record LocationPicker(RestaurantHeader Header, int Count, string RowsJson);
}
