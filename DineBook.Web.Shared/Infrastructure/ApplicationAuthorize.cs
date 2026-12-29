using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System;
using System.Linq;

namespace DineBook.Application.Identity
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
    public sealed class ApplicationAuthorizeAttribute : AuthorizeAttribute, IAuthorizationFilter
    {
        public string Claims { get; set; }

        public ApplicationAuthorizeAttribute(string roles = null, string claims = null)
        {
            Roles = roles;
            Claims = claims;
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;

            if (!user.Identity.IsAuthenticated)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            var isAuthorized = false;

            // Check for roles
            if (!string.IsNullOrEmpty(Roles))
            {
                var roles = Roles.Split(',');
                isAuthorized = roles.Any(role => user.IsInRole(role));
            }

            // Check for claims
            if (!isAuthorized && !string.IsNullOrEmpty(Claims))
            {
                var claims = Claims.Split(',');
                isAuthorized = claims.Any(claim => user.Claims.Any(c => c.Type == claim));
            }

            // If neither roles nor claims authorized the user
            if (!isAuthorized)
            {
                context.Result = new ForbidResult();
            }
        }
    }
}