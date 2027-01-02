using DineBook.Common.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System;
using System.Linq;

namespace DineBook.Common.Filters
{
    // A form posted by script (the popups) that fails validation is answered here, for every page, in one place:
    // JSON with icon, title and text, for the page's onFailure callback. Pages do not check ModelState themselves.
    // Requests that are not AJAX are left alone, so a normal form still shows its own page.
    public sealed class AjaxModelValidationFilter : IPageFilter
    {
        public void OnPageHandlerSelected(PageHandlerSelectedContext context)
        {
        }

        public void OnPageHandlerExecuting(PageHandlerExecutingContext context)
        {
            if (context == null || context.ModelState.IsValid || !HttpMethods.IsPost(context.HttpContext.Request.Method))
                return;

            // A handler marked [SkipValidation] (a remote check) posts one field only, so the other fields' errors do not apply to it
            var handlerMethod = context.HandlerMethod?.MethodInfo;
            var skipAttributes = handlerMethod?.GetCustomAttributes(typeof(SkipValidationAttribute), inherit: true);
            if (skipAttributes != null && skipAttributes.Length > 0)
                return;

            if (!context.HttpContext.Request.IsAjaxRequest())
                return;

            var text = context.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault()
                ?? "Check the form and try again.";

            context.Result = new JsonResult(new { icon = "error", title = "Check the form", text }) { StatusCode = 400 };
        }

        public void OnPageHandlerExecuted(PageHandlerExecutedContext context)
        {
        }
    }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class SkipValidationAttribute : Attribute
    {
    }
}