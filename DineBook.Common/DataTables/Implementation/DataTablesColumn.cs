using DineBook.Common.DataTables.Core;

namespace DineBook.Common.DataTables.Implementation
{
    public class DataTablesColumn : IDataTablesColumn
    {
        public string Field { get; }

        public string Name { get; }

        public IDataTablesSearch Search { get; }

        public bool IsSearchable { get; }

        public IDataTableSort Sort { get; private set; }

        public bool IsSortable { get; }

        public DataTablesColumn(string name, string field, bool searchable, bool sortable, IDataTablesSearch search)
        {
            Name = name;
            Field = field;
            IsSortable = sortable;
            IsSearchable = searchable;
            Search = IsSearchable ? search ?? new DataTablesSearch() : null;
        }

        public bool SetSort(int order, string direction)
        {
            if (!IsSortable)
            {
                return false;
            }

            Sort = new DataTablesSort(order, direction);
            return true;
        }
    }
}