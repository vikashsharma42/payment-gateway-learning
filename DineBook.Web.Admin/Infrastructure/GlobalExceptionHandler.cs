using DineBook.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Infrastructure
{
    // The last stop for an exception that no page or service handled. It logs every such exception once, with
    // the request path (never the query string or the body), and then:
    //   - JSON requests (Accept: application/json) get a ProblemDetails answer with a trace id;
    //   - other requests return false, so UseExceptionHandler("/Error/500") shows the error page as before.
    // Stack traces and internal messages never reach the browser. Only a DomainException's message is shown,
    // because those messages are written for the user.
    public sealed class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly IProblemDetailsService _problems;
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(IProblemDetailsService problems, ILogger<GlobalExceptionHandler> logger)
        {
            _problems = problems;
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            // The visitor left the page. There is nobody to answer.
            if (exception is OperationCanceledException)
                return false;

            var request = httpContext.Request;
            var (status, title, detail) = Describe(exception);

            if (exception is DomainException)
            {
                _logger.LogInformation("Request refused by a business rule: {Method} {Path}, status {StatusCode}",
                    request.Method, request.Path.Value, status);
            }
            else
            {
                _logger.LogError(exception, "Unhandled {ExceptionType} on {Method} {Path}, status {StatusCode}, trace {TraceId}",
                    exception.GetType().Name, request.Method, request.Path.Value, status, httpContext.TraceIdentifier);
            }

            if (!WantsJson(httpContext))
                return false;

            var problem = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Type = $"https://httpstatuses.com/{status}"
            };
            problem.Extensions["traceId"] = httpContext.TraceIdentifier;

            return await _problems.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problem,
                Exception = exception
            });
        }

        private static (int Status, string Title, string Detail) Describe(Exception exception) => exception switch
        {
            DomainException domain => (StatusCodes.Status422UnprocessableEntity, "The request was refused",
                domain.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "The data was changed by someone else",
                "The record changed while you were working on it. Reload the page and try again."),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred",
                "Something went wrong on our side. Please try again. If it keeps happening, quote the trace id to the restaurant or to DineBook support.")
        };

        // A JSON request asks for JSON and not for a page
        private static bool WantsJson(HttpContext httpContext)
        {
            var accept = httpContext.Request.Headers.Accept.ToString();
            return accept.Contains("application/json", StringComparison.OrdinalIgnoreCase)
                   && !accept.Contains("text/html", StringComparison.OrdinalIgnoreCase);
        }
    }
}
