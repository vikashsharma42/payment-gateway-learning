using DineBook.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;

namespace DineBook.Web.Admin.Infrastructure
{
    // A business rule refused a form post (for example "That table is already booked"). The page shows the rule's
    // message as a toast, then redirects to the same page (Post/Redirect/Get), keeping its query string.
    // Only POST requests are handled, so a GET can never loop. Pages that must show the form again with their
    // typed values, or with field errors, still catch DomainException in their own handler.
    public sealed class DomainErrorPageFilter : IPageFilter
    {
        private readonly ILogger<DomainErrorPageFilter> _logger;

        public DomainErrorPageFilter(ILogger<DomainErrorPageFilter> logger)
        {
            _logger = logger;
        }

        public void OnPageHandlerSelected(PageHandlerSelectedContext context)
        {
        }

        public void OnPageHandlerExecuting(PageHandlerExecutingContext context)
        {
        }

        public void OnPageHandlerExecuted(PageHandlerExecutedContext context)
        {
            if (context.ExceptionHandled || context.Exception is not DomainException domain)
                return;

            if (!HttpMethods.IsPost(context.HttpContext.Request.Method))
                return;

            // A popup or script post: answer JSON (icon, title, text) for the page's onFailure callback
            if (context.HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                _logger.LogInformation("Business rule refused an ajax post to {Path}", context.HttpContext.Request.Path.Value);
                context.Result = new JsonResult(new { icon = "error", title = "Could not save", text = domain.Message }) { StatusCode = 400 };
                context.ExceptionHandled = true;
                return;
            }

            if (context.HandlerInstance is not AppPageModel page)
                return;

            page.ReportBusinessRule(domain.Message);
            _logger.LogInformation("Business rule refused a post to {Path}", context.HttpContext.Request.Path.Value);

            context.Result = new LocalRedirectResult(BackUrl(context.HttpContext.Request));
            context.ExceptionHandled = true;
        }

        // The same page, with its query string but without the handler name
        private static string BackUrl(HttpRequest request)
        {
            var pairs = request.Query
                .Where(q => !string.Equals(q.Key, "handler", StringComparison.OrdinalIgnoreCase))
                .SelectMany(q => q.Value.Select(value => Uri.EscapeDataString(q.Key) + "=" + Uri.EscapeDataString(value ?? string.Empty)))
                .ToList();

            var query = pairs.Count == 0 ? string.Empty : "?" + string.Join("&", pairs);
            return (request.PathBase.Value ?? string.Empty) + (request.Path.Value ?? string.Empty) + query;
        }
    }
}
