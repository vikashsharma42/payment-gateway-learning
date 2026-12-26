using DineBook.Common.DataTables.Core.NameConvention;

namespace DineBook.Common.DataTables.Implementation.NameConvention
{
    public class CamelCaseResponseNameConvention : IDataTablesResponseNameConvention
    {
        public string Draw { get { return "draw"; } }
        public string TotalRecords { get { return "recordsTotal"; } }
        public string TotalRecordsFiltered { get { return "recordsFiltered"; } }
        public string Data { get { return "data"; } }
        public string Error { get { return "error"; } }
    }
}