using DineBook.Common.DataTables.Core;

namespace DineBook.Common.DataTables.Implementation
{
    public class DataTablesSearch : IDataTablesSearch
    {
        public bool IsRegex { get; }

        public string Value { get; }

        public DataTablesSearch() : this(string.Empty, false) { }

        public DataTablesSearch(string value, bool isRegex)
        {
            Value = value;
            IsRegex = isRegex;
        }
    }
}