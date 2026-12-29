using Ganss.Xss;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DineBook.Common.Filters
{
    public class ValidateXssFilter : IAsyncPageFilter
    {
        private readonly HtmlSanitizer _htmlSanitizer;

        public ValidateXssFilter()
        {
            var options = new HtmlSanitizerOptions();
            options.AllowedTags.Clear();
            options.AllowedCssProperties.Clear();
            options.AllowedAttributes.Clear();
            options.AllowedAtRules.Clear();
            options.AllowedSchemes.Clear();

            _htmlSanitizer = new HtmlSanitizer(options);
        }

        public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
        {
            if (context.HttpContext.Request.Method == HttpMethods.Get)
            {
                var result = SanitizeQueryStrings(context.HttpContext.Request.Query);
                if (!result)
                {
                    throw new InvalidOperationException("Invalid input data!");
                }
            }

            if (context.HttpContext.Request.Method == HttpMethods.Post)
            {
                var result = SanitizeQueryStrings(context.HttpContext.Request.Query);
                if (!result)
                {
                    throw new InvalidOperationException("Invalid input data!");
                }

                if (context.HttpContext.Request.HasFormContentType)
                {
                    object model = null;
                    if (context.HandlerArguments.Count > 0)
                    {
                        model = context.HandlerArguments.FirstOrDefault().Value;
                    }

                    var fieldsToSanitize = GetFieldsToSanitize(model);
                    result = SanitizeFormData(context.HttpContext.Request.Form, fieldsToSanitize);
                    if (!result)
                    {
                        throw new InvalidOperationException("Invalid input data!");
                    }
                }
            }

            await next.Invoke();
        }

        public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context)
        {
            return Task.CompletedTask;
        }

        private bool SanitizeFormData(IFormCollection formCollection, HashSet<string> fieldsToSanitize)
        {
            foreach ((var key, var values) in formCollection)
            {
                if (!fieldsToSanitize.Contains(key))
                {
                    // Skip sanitization for fields not in the fieldsToSanitize set
                    continue;
                }

                foreach (var value in values)
                {
                    if (!IsFileUploadField(key, formCollection.Files))
                    {
                        var sanitizedValue = _htmlSanitizer.Sanitize(value);
                        if (sanitizedValue != value)
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        private static HashSet<string> GetFieldsToSanitize(object model)
        {
            var fieldsToSanitize = new HashSet<string>();

            if (model != null)
            {
                var properties = model.GetType().GetProperties();

                foreach (var prop in properties)
                {
                    if (!Attribute.IsDefined(prop, typeof(AllowHtmlAttribute)))
                    {
                        fieldsToSanitize.Add(prop.Name);
                    }
                }
            }

            return fieldsToSanitize;
        }

        private bool SanitizeQueryStrings(IQueryCollection queryCollection)
        {
            foreach ((var key, var value) in queryCollection)
            {
                var sanitizedValue = _htmlSanitizer.Sanitize(value);
                if (sanitizedValue != value)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsFileUploadField(string fieldName, IFormFileCollection fileCollection)
        {
            var formFile = fileCollection[fieldName];
            return formFile != null && formFile.Length > 0;
        }
    }
}