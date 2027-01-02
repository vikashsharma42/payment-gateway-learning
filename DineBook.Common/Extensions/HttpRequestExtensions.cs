using Microsoft.AspNetCore.Http;

namespace DineBook.Common.Extensions
{
    public static class HttpRequestExtensions
    {
        // True when the request was sent by script (jQuery and unobtrusive AJAX set this header), not by a normal form post.
        public static bool IsAjaxRequest(this HttpRequest request)
        {
            return request.Headers["X-Requested-With"] == "XMLHttpRequest";
        }
    }
}
