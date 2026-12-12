namespace DineBook.Web.Dtos
{
    // Search and sort values of the admin restaurant table, on top of the paging values
    public class RestaurantListQuery : PageQuery
    {
        public string Search { get; set; }

        public string Sort { get; set; } = "name";

        public bool Desc { get; set; }
    }
}
