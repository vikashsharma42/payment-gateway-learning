using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using DineBook.Common.DataTables.Core;
using System;
using System.Collections.Generic;

namespace DineBook.Common.DataTables.Implementation
{
    public static class IServiceCollectionExtensions
    {
        public static void AddDataTables(this IServiceCollection services)
        {
            services.AddDataTables(new DataTablesOptions());
        }

        public static void AddDataTables(this IServiceCollection services, IDataTablesOptions options)
        {
            services.AddDataTables(options, new DataTablesModelBinder());
        }

        public static void AddDataTables(this IServiceCollection services, DataTablesModelBinder requestModelBinder)
        {
            services.AddDataTables(new DataTablesOptions(), requestModelBinder);
        }

        public static void AddDataTables(this IServiceCollection services, Func<ModelBindingContext, IDictionary<string, object>> parseRequestAdditionalParameters, bool parseResponseAdditionalParameters)
        {
            services.AddDataTables(new DataTablesOptions(), new DataTablesModelBinder(), parseRequestAdditionalParameters, parseResponseAdditionalParameters);
        }

        public static void AddDataTables(this IServiceCollection services, IDataTablesOptions options, DataTablesModelBinder requestModelBinder)
        {
            services.AddDataTables(options, requestModelBinder, null, false);
        }

        public static void AddDataTables(this IServiceCollection services, IDataTablesOptions options, DataTablesModelBinder requestModelBinder, Func<ModelBindingContext, IDictionary<string, object>> parseRequestAdditionalParameters, bool enableResponseAdditionalParameters)
        {
            DataTablesConfiguration.Configure(options, requestModelBinder, parseRequestAdditionalParameters, enableResponseAdditionalParameters);

            services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(_options =>
            {
                _options.ModelBinderProviders.Insert(0, new DataTablesConfiguration.ModelBinderProvider(requestModelBinder));
            });
        }
    }
}