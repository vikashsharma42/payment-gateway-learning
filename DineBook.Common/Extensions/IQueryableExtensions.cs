using DineBook.Common.DataTables.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;

namespace DineBook.Common.Extensions
{
    public static class IQueryableExtensions
    {
        public static IQueryable<dynamic> ApplyPaging(this IQueryable<dynamic> query, IDataTablesRequest request)
        {
            if (request.Start > 0)
            {
                query = query.Skip(request.Start);
            }

            if (request.Length > 0)
            {
                query = query.Take(request.Length);
            }

            return query;
        }

        public static IQueryable<dynamic> ApplySorting(this IQueryable<dynamic> query, IDataTablesRequest request)
        {
            var sortedColumn = ((List<IDataTablesColumn>)request.Columns).FirstOrDefault(c => c.Sort != null);
            if (sortedColumn != null)
            {
                query = query.SortBy(sortedColumn.Field, sortedColumn.Sort.Direction.ToString());
            }
            return query;
        }

        public static IQueryable<dynamic> ApplySearch(this IQueryable<dynamic> query, IDataTablesRequest request, string searchableProperties)
        {
            ArgumentNullException.ThrowIfNull(request);
            ArgumentNullException.ThrowIfNull(query);

            var search = request.Search.Value;
            if (!string.IsNullOrEmpty(search) && !string.IsNullOrEmpty(searchableProperties))
            {
                var type = query.ElementType;
                var properties = type.GetProperties();
                var searchExpressions = new List<string>();

                var searchablePropsList = searchableProperties.Split(',');

                foreach (var property in properties)
                {
                    if (!searchablePropsList.Contains(property.Name.ToCamelCase()) || property.PropertyType != typeof(string))
                    {
                        continue;
                    }

                    searchExpressions.Add($"({property.Name}.Contains(@0))");
                }

                if (searchExpressions.Count > 0)
                {
                    var searchExpression = string.Join(" OR ", searchExpressions);
                    query = query.Where(searchExpression, search);
                }
            }
            return query;
        }

        public static IQueryable<dynamic> SortBy(this IQueryable<dynamic> source, string propertyName, string sortDirection)
        {
            // The table sends camelCase column names, but a projection may use PascalCase property names.
            // Dynamic LINQ matches names exactly, so find the real property name, ignoring case.
            var property = source.ElementType.GetProperties()
                .FirstOrDefault(p => string.Equals(p.Name, propertyName, StringComparison.OrdinalIgnoreCase));

            var name = property?.Name ?? propertyName.ToCamelCase();
            return source.OrderBy(name + (sortDirection == "Descending" ? " descending" : ""));
        }
    }
}