using DineBook.Common.DataTables.Core;
using DineBook.Common.DataTables.Core.NameConvention;
using DineBook.Common.DataTables.Implementation.NameConvention;
using System;

namespace DineBook.Common.DataTables.Implementation
{
    public class DataTablesOptions : IDataTablesOptions
    {
        public int DefaultPageLength { get; private set; }

        public bool IsDrawValidationEnabled { get; private set; }

        public bool IsRequestAdditionalParametersEnabled { get; private set; }

        public bool IsResponseAdditionalParametersEnabled { get; private set; }

        public IDataTablesRequestNameConvention RequestNameConvention { get; private set; }

        public IDataTablesResponseNameConvention ResponseNameConvention { get; private set; }

        public IDataTablesOptions SetDefaultPageLength(int defaultPageLength)
        {
            return SetOption(() => DefaultPageLength = defaultPageLength);
        }

        public IDataTablesOptions EnableDrawValidation()
        {
            return SetOption(() => IsDrawValidationEnabled = true);
        }

        public IDataTablesOptions DisableDrawValidation()
        {
            return SetOption(() => IsDrawValidationEnabled = false);
        }

        public IDataTablesOptions EnableRequestAdditionalParameters()
        {
            return SetOption(() => IsRequestAdditionalParametersEnabled = true);
        }

        public IDataTablesOptions DisableRequestAdditionalParameters()
        {
            return SetOption(() => IsRequestAdditionalParametersEnabled = false);
        }

        public IDataTablesOptions EnableResponseAdditionalParameters()
        {
            return SetOption(() => IsResponseAdditionalParametersEnabled = true);
        }

        public IDataTablesOptions DisableResponseAdditionalParameters()
        {
            return SetOption(() => IsResponseAdditionalParametersEnabled = false);
        }

        public IDataTablesOptions UseCamelCase()
        {
            return SetOption(() =>
            {
                RequestNameConvention = new CamelCaseRequestNameConvention();
                ResponseNameConvention = new CamelCaseResponseNameConvention();
            });
        }

        public IDataTablesOptions UseHungarianNotation()
        {
            return SetOption(() =>
            {
                RequestNameConvention = new HungarianNotationRequestNameConvention();
                ResponseNameConvention = new HungarianNotationResponseNameConvention();
            });
        }

        private DataTablesOptions SetOption(Action action)
        {
            action();
            return this;
        }

        public DataTablesOptions()
            : this(10, true, false, false, new CamelCaseRequestNameConvention(), new CamelCaseResponseNameConvention())
        { }

        public DataTablesOptions(int defaultPageLength, bool enableDrawValidation, bool enableRequestAdditionalParameters, bool enableResponseAdditionalParameters, IDataTablesRequestNameConvention requestNameConvention, IDataTablesResponseNameConvention responseNameConvention)
        {
            DefaultPageLength = defaultPageLength;
            IsDrawValidationEnabled = enableDrawValidation;
            IsRequestAdditionalParametersEnabled = enableRequestAdditionalParameters;
            IsResponseAdditionalParametersEnabled = enableResponseAdditionalParameters;
            RequestNameConvention = requestNameConvention;
            ResponseNameConvention = responseNameConvention;
        }
    }
}