namespace DineBook.Common.DataTables.Core
{
    public interface IDataTableSort
    {
        /// <summary>
        /// Indicates the sort order for composed (multi) sorting.
        /// </summary>
        int Order { get; }

        /// <summary>
        /// Ordering direction for this column.
        /// It will be 'Ascending' or 'Descending' to indicate ordering direction.
        /// </summary>
        DataTablesSortDirection Direction { get; }
    }
}