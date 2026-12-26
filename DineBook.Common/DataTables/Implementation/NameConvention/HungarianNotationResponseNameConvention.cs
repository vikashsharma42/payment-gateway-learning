using DineBook.Common.DataTables.Core.NameConvention;

namespace DineBook.Common.DataTables.Implementation.NameConvention
{
    public class HungarianNotationResponseNameConvention : IDataTablesResponseNameConvention
    {
        public string Draw { get { return "sEcho"; } }
        public string TotalRecords { get { return "iTotalRecords"; } }
        public string TotalRecordsFiltered { get { return "iTotalDisplayRecords"; } }
        public string Data { get { return "aaData"; } }
        public string Error { get { return string.Empty; } }
    }
}