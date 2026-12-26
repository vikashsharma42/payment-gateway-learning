using Microsoft.AspNetCore.Mvc;
using DineBook.Common.DataTables.Core;
using System;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;

namespace DineBook.Common.DataTables.Implementation
{
    public class DataTablesJsonResult : IActionResult
    {
        private const string DefaultContentType = "application/json; charset={0}";
        private static readonly Encoding DefaultContentEncoding = Encoding.UTF8;
        private const bool AllowJsonThroughHttpGet = false;

        private readonly string _contentType;
        private readonly Encoding _contentEncoding;
        private readonly bool _allowGet;
        private readonly object _data;

        public DataTablesJsonResult(IDataTablesResponse response)
            : this(response, DefaultContentType, DefaultContentEncoding, AllowJsonThroughHttpGet) { }

        public DataTablesJsonResult(IDataTablesResponse response, bool allowJsonThroughHttpGet)
            : this(response, DefaultContentType, DefaultContentEncoding, allowJsonThroughHttpGet) { }

        public DataTablesJsonResult(IDataTablesResponse response, string contentType, Encoding contentEncoding, bool allowJsonThroughHttpGet)
        {
            _data = response ?? throw new ArgumentNullException(nameof(response));
            _contentEncoding = contentEncoding ?? DefaultContentEncoding;
            _contentType = string.Format(CultureInfo.InvariantCulture, contentType ?? DefaultContentType, _contentEncoding.WebName);
            _allowGet = allowJsonThroughHttpGet;
        }

        public async Task ExecuteResultAsync(ActionContext context)
        {
            if (!_allowGet && context.HttpContext.Request.Method.Equals("GET", StringComparison.OrdinalIgnoreCase))
            {
                throw new NotSupportedException("This request has been blocked because sensitive information could be disclosed to third party web sites when this is used in a GET request. To allow GET requests, set JsonRequestBehavior to AllowGet.");
            }

            var response = context.HttpContext.Response;
            response.ContentType = _contentType;

            if (_data != null)
            {
                var content = _data.ToString();
                var contentBytes = _contentEncoding.GetBytes(content);
                await response.Body.WriteAsync(contentBytes);
            }
        }
    }
}