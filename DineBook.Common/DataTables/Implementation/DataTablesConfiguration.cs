using Microsoft.AspNetCore.Mvc.ModelBinding;
using DineBook.Common.DataTables.Core;
using System;
using System.Collections.Generic;

namespace DineBook.Common.DataTables.Implementation
{
    public static class DataTablesConfiguration
    {
        public static IDataTablesOptions Options { get; private set; }

        static DataTablesConfiguration()
        {
            Options = new DataTablesOptions();
        }

        public static void Configure(IDataTablesOptions options)
        {
            Options = options ?? throw new ArgumentNullException(nameof(options), "Options cannot be null.");
        }

        public static void Configure(IDataTablesOptions options, DataTablesModelBinder requestModelBinder)
        {
            Configure(options);
            if (requestModelBinder == null)
            {
                throw new ArgumentNullException(nameof(requestModelBinder), "Request model binder cannot be null.");
            }
        }

        public static void Configure(IDataTablesOptions options, DataTablesModelBinder requestModelBinder, Func<ModelBindingContext, IDictionary<string, object>> parseRequestAdditionalParameters, bool enableResponseAdditionalParameters)
        {
            Configure(options, requestModelBinder);

            if (parseRequestAdditionalParameters != null)
            {
                Options.EnableRequestAdditionalParameters();
                requestModelBinder.ParseAdditionalParameters = parseRequestAdditionalParameters;
            }

            if (enableResponseAdditionalParameters)
            {
                Options.EnableResponseAdditionalParameters();
            }
        }

        internal sealed class ModelBinderProvider : IModelBinderProvider
        {
            public IModelBinder ModelBinder { get; private set; }

            public ModelBinderProvider() { }

            public ModelBinderProvider(IModelBinder modelBinder) { ModelBinder = modelBinder; }

            public IModelBinder GetBinder(ModelBinderProviderContext context)
            {
                if (IsBindable(context.Metadata.ModelType))
                {
                    ModelBinder ??= new DataTablesModelBinder();
                    return ModelBinder;
                }
                return null;
            }

            private static bool IsBindable(Type type)
            {
                return type.Equals(typeof(IDataTablesRequest));
            }
        }
    }
}