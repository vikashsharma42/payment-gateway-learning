using DineBook.Common.DataTables.Core;
using System.Collections.Generic;

namespace DineBook.Common.DataTables.Implementation
{
    internal sealed class DataTablesRequest : IDataTablesRequest
    {
        public IDictionary<string, object> AdditionalParameters { get; private set; }

        public IEnumerable<IDataTablesColumn> Columns { get; private set; }

        public int Draw { get; private set; }

        public int Length { get; private set; }

        public IDataTablesSearch Search { get; private set; }

        public int Start { get; private set; }

        public DataTablesRequest(int draw, int start, int length, IDataTablesSearch search, IEnumerable<IDataTablesColumn> columns)
            : this(draw, start, length, search, columns, null)
        { }

        public DataTablesRequest(int draw, int start, int length, IDataTablesSearch search, IEnumerable<IDataTablesColumn> columns, IDictionary<string, object> additionalParameters)
        {
            Draw = draw;
            Start = start;
            Length = length;
            Search = search;
            Columns = columns;
            AdditionalParameters = additionalParameters;
        }
    }
}