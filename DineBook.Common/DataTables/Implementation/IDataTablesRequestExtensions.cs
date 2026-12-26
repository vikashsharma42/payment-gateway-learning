using DineBook.Common.DataTables.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DineBook.Common.DataTables.Implementation
{
    public static class IDataTablesRequestExtensions
    {
        public static IDataTablesResponse CreateResponse(this IDataTablesRequest request, string errorMessage)
        {
            return request.CreateResponse(errorMessage, null);
        }

        public static IDataTablesResponse CreateResponse(this IDataTablesRequest request, string errorMessage, IDictionary<string, object> additionalParameters)
        {
            return DataTablesResponse.Create(request, errorMessage, additionalParameters);
        }

        public static IDataTablesResponse CreateResponse(this IDataTablesRequest request, int totalRecords, int totalRecordsFiltered, object data)
        {
            return request.CreateResponse(totalRecords, totalRecordsFiltered, data, null);
        }

        public static IDataTablesResponse CreateResponse(this IDataTablesRequest request, int totalRecords, int totalRecordsFiltered, object data, IDictionary<string, object> additionalParameters)
        {
            return DataTablesResponse.Create(request, totalRecords, totalRecordsFiltered, data, additionalParameters);
        }

        public static IDataTablesColumn GetSortedColumn(this IDataTablesRequest request)
        {
            ArgumentNullException.ThrowIfNull(request, nameof(request));
            return request.Columns.FirstOrDefault(c => c.Sort != null);
        }

        public static string GetColumnSearchValue(this IDataTablesRequest request, string columnName)
        {
            ArgumentNullException.ThrowIfNull(request, nameof(request));
            return request.Columns.First(x => x.Field == columnName).Search.Value;
        }

        public static T ParseColumnSearchValue<T>(this IDataTablesRequest request, string columnName) where T : IParsable<T>
        {
            ArgumentNullException.ThrowIfNull(request, nameof(request));
            var column = request.Columns.FirstOrDefault(x => x.Field == columnName);
            return column?.Search.Value is null ? default : T.Parse(column.Search.Value, null);
        }

        public static string ParseAdditionalParameterForString(this IDataTablesRequest request, string columnName)
        {
            ArgumentNullException.ThrowIfNull(request, nameof(request));
            return request.Columns.First(x => x.Field == columnName).Search.Value;
        }

        public static T? ParseColumnSearchEnumValue<T>(this IDataTablesRequest request, string columnName) where T : struct, Enum
        {
            ArgumentNullException.ThrowIfNull(request, nameof(request));
            var column = request.Columns.FirstOrDefault(x => x.Field == columnName);
            return column?.Search.Value is null ? null : Enum.Parse<T>(column.Search.Value);
        }

        public static IList<T> ParseColumnSearchValues<T>(this IDataTablesRequest request, string columnName) where T : IParsable<T>
        {
            ArgumentNullException.ThrowIfNull(request, nameof(request));
            var column = request.Columns.FirstOrDefault(x => x.Field == columnName);
            if (column?.Search.Value is null)
            {
                return default;
            }

            return column.Search.Value.Split('|').Select(value => T.Parse(value, null)).ToList();
        }

        public static T ParseAdditionalParameter<T>(this IDataTablesRequest request, string parameterName, T defaultValue) where T : IParsable<T>
        {
            ArgumentNullException.ThrowIfNull(request, nameof(request));
            if (request.AdditionalParameters.TryGetValue(parameterName, out var parameterValue) && !string.IsNullOrWhiteSpace(parameterValue?.ToString()))
            {
                return T.Parse(parameterValue.ToString(), null);
            }
            return defaultValue;
        }

        public static T ParseAdditionalParameterForString<T>(this IDataTablesRequest request, string parameterName, T defaultValue)
        {
            ArgumentNullException.ThrowIfNull(request, nameof(request));
            if (request.AdditionalParameters.TryGetValue(parameterName, out var parameterValue) && parameterValue != null)
            {
                var stringValue = parameterValue.ToString();
                if (typeof(T).IsAssignableFrom(typeof(string)))
                {
                    return (T)(object)stringValue;
                }
            }
            return defaultValue;
        }

        public static TEnum? ParseAdditionalParameterForEnum<TEnum>(this IDataTablesRequest request, string parameterName) where TEnum : struct, Enum
        {
            ArgumentNullException.ThrowIfNull(request, nameof(request));
            if (request.AdditionalParameters.TryGetValue(parameterName, out var parameterValue) && parameterValue != null)
            {
                if (Enum.TryParse(parameterValue.ToString(), out TEnum enumValue))
                {
                    return enumValue;
                }
            }
            return null;
        }
    }
}