using DineBook.Common.DataTables.Core;
using System;

namespace DineBook.Common.DataTables.Implementation
{
    public class DataTablesSort : IDataTableSort
    {
        public DataTablesSortDirection Direction { get; }

        public int Order { get; }

        public DataTablesSort(int order, string direction)
        {
            Order = order;
            Direction = string.Equals(direction, DataTablesConfiguration.Options.RequestNameConvention.SortDescending, StringComparison.OrdinalIgnoreCase)
                ? DataTablesSortDirection.Descending
                : DataTablesSortDirection.Ascending;
        }
    }
}