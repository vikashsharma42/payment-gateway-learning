using Microsoft.AspNetCore.Mvc.ModelBinding;
using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Core.NameConvention;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace DineBook.Common.DataTables.Implementation
{
    public class DataTablesModelBinder : IModelBinder
    {
        public async Task BindModelAsync(ModelBindingContext bindingContext)
        {
            await Task.Yield();
            BindModel(bindingContext, DataTablesConfiguration.Options, ParseAdditionalParameters);
        }

        public virtual void BindModel(ModelBindingContext bindingContext, IDataTablesOptions options, Func<ModelBindingContext, IDictionary<string, object>> parseAdditionalParameters)
        {
            if (!bindingContext.ModelType.Equals(typeof(IDataTablesRequest)))
            {
                return;
            }

            if (options == null || options.RequestNameConvention == null)
            {
                bindingContext.Result = ModelBindingResult.Failed();
                return;
            }

            var values = bindingContext.ValueProvider;

            if (!TryParse(values, options.RequestNameConvention.Draw, out int draw) && options.IsDrawValidationEnabled)
            {
                bindingContext.Result = ModelBindingResult.Failed();
                return;
            }

            TryParse(values, options.RequestNameConvention.Start, out int start);
            TryParse(values, options.RequestNameConvention.Length, out var length, options.DefaultPageLength);
            TryParse(values, options.RequestNameConvention.SearchValue, out string searchValue);
            TryParse(values, options.RequestNameConvention.IsSearchRegex, out bool searchRegex);

            var search = new DataTablesSearch(searchValue, searchRegex);
            var columns = ParseColumns(values, options.RequestNameConvention);
            _ = ParseSorting(columns, values, options.RequestNameConvention);

            var additionalParameters = options.IsRequestAdditionalParametersEnabled && parseAdditionalParameters != null
                ? parseAdditionalParameters(bindingContext)
                : null;

            var model = new DataTablesRequest(draw, start, length, search, columns, additionalParameters);
            bindingContext.Result = ModelBindingResult.Success(model);
        }

        public Func<ModelBindingContext, IDictionary<string, object>> ParseAdditionalParameters { get; set; }

        private static List<IDataTablesColumn> ParseColumns(IValueProvider values, IDataTablesRequestNameConvention names)
        {
            var columns = new List<IDataTablesColumn>();
            var counter = 0;

            while (true)
            {
                if (!TryParse(values, string.Format(CultureInfo.InvariantCulture, names.ColumnField, counter), out string columnField))
                {
                    break;
                }

                TryParse(values, string.Format(CultureInfo.InvariantCulture, names.ColumnName, counter), out string columnName);
                TryParse(values, string.Format(CultureInfo.InvariantCulture, names.IsColumnSortable, counter), out var columnSortable, true);
                TryParse(values, string.Format(CultureInfo.InvariantCulture, names.IsColumnSearchable, counter), out var columnSearchable, true);
                TryParse(values, string.Format(CultureInfo.InvariantCulture, names.ColumnSearchValue, counter), out string columnSearchValue);
                TryParse(values, string.Format(CultureInfo.InvariantCulture, names.IsColumnSearchRegex, counter), out bool columnSearchRegex);

                var search = new DataTablesSearch(columnSearchValue, columnSearchRegex);
                var column = new DataTablesColumn(columnName, columnField, columnSearchable, columnSortable, search);
                columns.Add(column);

                counter++;
            }

            return columns;
        }

        private static List<IDataTableSort> ParseSorting(IEnumerable<IDataTablesColumn> columns, IValueProvider values, IDataTablesRequestNameConvention names)
        {
            var columnsList = columns.ToList();
            var sorting = new List<IDataTableSort>();

            for (var i = 0; i < columnsList.Count; i++)
            {
                if (!TryParse(values, string.Format(CultureInfo.InvariantCulture, names.SortField, i), out int sortField))
                {
                    break;
                }

                var column = columnsList[sortField];
                TryParse(values, string.Format(CultureInfo.InvariantCulture, names.SortDirection, i), out string sortDirection);

                if (column.SetSort(i, sortDirection))
                {
                    sorting.Add(column.Sort);
                }
            }

            return sorting;
        }

        private static bool TryParse<T>(IValueProvider values, string key, out T result, T defaultValue = default)
        {
            result = defaultValue;
            var value = values.GetValue(key);

            if (value == ValueProviderResult.None || string.IsNullOrWhiteSpace(value.FirstValue))
            {
                return false;
            }

            try
            {
                result = (T)Convert.ChangeType(value.FirstValue, typeof(T), CultureInfo.InvariantCulture);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}