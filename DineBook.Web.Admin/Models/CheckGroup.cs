using System.Collections.Generic;

namespace DineBook.Web.Admin.Models
{
    // A group of tick boxes bound to a list property (for example Input.Cuisines). Selected holds the values already chosen.
    public sealed record CheckGroup(
        string Legend,
        string Name,
        string Help,
        IReadOnlyList<string> Options,
        IReadOnlyList<string> Selected);
}
